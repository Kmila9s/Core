using System.Diagnostics.CodeAnalysis;
using Interpreter.Engine.Execution;
using Interpreter.Engine.Models;
using Interpreter.Ir.Statements;
using Interpreter.Ir.Values;

namespace Interpreter.Ir;

/// <summary>A formal of a routine built from the core's parts (v3.3.3 N2): an object of the routine and its mode.</summary>
/// <param name="Object">The formal, read and written in the body like any object (<see cref="Expressions.IrObjectRead"/>, <see cref="IrSignalTarget"/>).</param>
/// <param name="Mode">In, out or inout (a function's formals are all in).</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed record IrFormal(IrSignal Object, IrPortMode Mode);

/// <summary>A local of a routine built from the core's parts (v3.3.3 N2): its declared value, or its initial expression evaluated at each call.</summary>
/// <param name="Object">The local.</param>
/// <param name="Initial">Its initial value, evaluated on entry after the formals are bound; null for its declared value.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed record IrLocal(IrSignal Object, IrExpr? Initial = null);

/// <summary>
/// A function or procedure built from the core's parts (v3.3.3 N2). Each call gets its own cells for the formals, the
/// locals and the parameters of the body's loops (a recursive call does not see its caller's); the body reads and
/// writes them with the same operands and targets as the design's objects. Called by <see cref="Expressions.IrRoutineCall"/>
/// (a function) or <see cref="IrCall.Of"/> (a procedure).
/// </summary>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrRoutine
{
    private IReadOnlyList<IrStatement> _body = [];

    /// <summary>A routine with its formals and locals; its body may be given later (<see cref="Body"/>), for a recursive one.</summary>
    /// <exception cref="ArgumentException">A function with a formal that is not in, or an object that is two of its formals or locals.</exception>
    public IrRoutine(string name, bool isFunction, IReadOnlyList<IrFormal> formals, IReadOnlyList<IrLocal> locals, int sourceLine)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(formals);
        ArgumentNullException.ThrowIfNull(locals);
        if (isFunction && formals.FirstOrDefault(f => f.Mode != IrPortMode.In) is { } notIn)
            throw new ArgumentException($"the function \"{name}\" (line {sourceLine}) has the formal \"{notIn.Object.Name}\" of mode {notIn.Mode}: a function's formals are in", nameof(formals));
        var all = formals.Select(f => f.Object).Concat(locals.Select(l => l.Object)).ToList();
        if (all.GroupBy(o => o, ReferenceEqualityComparer.Instance).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw new ArgumentException($"\"{((IrSignal)twice.Key!).Name}\" is two of the formals and locals of \"{name}\" (line {sourceLine})", nameof(locals));
        (Name, IsFunction, Formals, Locals, SourceLine) = (name, isFunction, formals, locals, sourceLine);
    }

    /// <summary>Its name (for messages).</summary>
    public string Name { get; }

    /// <summary>True for a function (it returns a value and does not wait).</summary>
    public bool IsFunction { get; }

    /// <summary>Its formals, in order.</summary>
    public IReadOnlyList<IrFormal> Formals { get; }

    /// <summary>Its locals.</summary>
    public IReadOnlyList<IrLocal> Locals { get; }

    /// <summary>Where it is declared.</summary>
    public int SourceLine { get; }

    /// <summary>Its statements (settable, so a recursive routine can call itself).</summary>
    public IReadOnlyList<IrStatement> Body
    {
        get => _body;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _body = value;
            _slots = null;
            _declared = null;
        }
    }

    private Dictionary<IrSignal, int>? _slots;

    /// <summary>Formals, then locals, then the parameters of the body's loops: the cells of one call, by object.</summary>
    internal Dictionary<IrSignal, int> Slots => _slots ??= BuildSlots();

    private Dictionary<IrSignal, int> BuildSlots()
    {
        var slots = new Dictionary<IrSignal, int>(ReferenceEqualityComparer.Instance);
        foreach (var o in Formals.Select(f => f.Object).Concat(Locals.Select(l => l.Object)).Concat(IrLoop.ParametersIn(_body, IrBasicRuntime.Scope)))
            slots.TryAdd(o, slots.Count);
        return slots;
    }

    private (IrCells Owner, IrValue[] Values)? _declared;

    /// <summary>The declared value of each slot by the running design's cells (worked out once per design, not per call).</summary>
    internal IrValue[] DeclaredIn(IrCells cells)
    {
        if (_declared is { } d && ReferenceEquals(d.Owner, cells)) return d.Values;
        var values = new IrValue[Slots.Count];
        foreach (var (o, at) in Slots) values[at] = cells.Declared(o);
        _declared = (cells, values);
        return values;
    }

    /// <summary>The cells of the run <paramref name="ctx"/> belongs to; a routine runs only inside one.</summary>
    internal IrCells CellsOf(EvalContext ctx) =>
        ctx.Store?.Cells ?? throw new InvalidOperationException($"\"{Name}\" was called outside a run (an elaboration has no store)");

    /// <summary>
    /// The statements of <paramref name="body"/> and of the routines it calls, nested ones included, each routine once (a
    /// recursive one too): what a process may run.
    /// </summary>
    internal static IEnumerable<IrStatement> Reachable(IReadOnlyList<IrStatement> body)
    {
        var visited = new HashSet<IrRoutine>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<IReadOnlyList<IrStatement>>([body]);
        while (pending.TryPop(out var statements))
            foreach (var statement in IrWalk.Descendants(statements))
            {
                yield return statement;
                if (statement is IrCall { Procedure: NeutralProcedureCall call } && visited.Add(call.Routine)) pending.Push(call.Routine.Body);
            }
    }

    /// <summary>Checks the count of arguments of a call at <paramref name="line"/>.</summary>
    /// <exception cref="ArgumentException">It is not the count of formals.</exception>
    internal void CheckCount(int count, int line)
    {
        if (count != Formals.Count)
            throw new ArgumentException($"the call to \"{Name}\" at line {line} has {count} argument(s); \"{Name}\" (line {SourceLine}) has {Formals.Count} formal(s)", "args");
    }

    /// <summary>The variable an out or inout argument is copied to; null for an in argument.</summary>
    internal static IrSignal? CopiedTo(IrArg arg) => arg switch { IrOut o => o.Variable, IrInOut io => io.Variable, _ => null };

    /// <summary>
    /// Checks <paramref name="args"/> against the formals (count and mode) for a call at <paramref name="line"/>.
    /// </summary>
    /// <exception cref="ArgumentException">A wrong count, an argument whose kind does not match its formal's mode, or an out/inout actual that is a signal or a port.</exception>
    internal void Check(IReadOnlyList<IrArg> args, int line)
    {
        CheckCount(args.Count, line);
        for (int i = 0; i < args.Count; i++)
        {
            var formal = Formals[i];
            IrPortMode given = args[i] switch { IrIn => IrPortMode.In, IrOut => IrPortMode.Out, _ => IrPortMode.InOut };
            if (given != formal.Mode)
                throw new ArgumentException($"argument {i + 1} of the call to \"{Name}\" at line {line} is {given}; the formal \"{formal.Object.Name}\" is {formal.Mode}", nameof(args));
            if (CopiedTo(args[i]) is { Kind: IrObjectKind.Signal or IrObjectKind.Port } v)
                throw new ArgumentException(
                    $"argument {i + 1} of the call to \"{Name}\" at line {line} gives the {(v.Kind == IrObjectKind.Port ? "port" : "signal")} \"{v.Name}\" to the {formal.Mode} formal " +
                    $"\"{formal.Object.Name}\": the core's routines copy out to variables only; signal actuals come with v3.3.4", nameof(args));
        }
    }
}

/// <summary>An argument of a call to an <see cref="IrRoutine"/> (v3.3.3 N2).</summary>
[Experimental(IrPreliminary.Diagnostic)]
public abstract record IrArg;

/// <summary>An in argument: its value, evaluated before the call enters.</summary>
[Experimental(IrPreliminary.Diagnostic)]
public sealed record IrIn(IrExpr Value) : IrArg;

/// <summary>An out argument: the variable (of the caller's process or routine) the formal is copied to when the call ends.</summary>
[Experimental(IrPreliminary.Diagnostic)]
public sealed record IrOut(IrSignal Variable) : IrArg;

/// <summary>An inout argument: the variable the formal starts from and is copied back to when the call ends.</summary>
[Experimental(IrPreliminary.Diagnostic)]
public sealed record IrInOut(IrSignal Variable) : IrArg;

/// <summary>
/// One call of an <see cref="IrRoutine"/> (v3.3.3 N2): its own cells, by the routine's slots. Enter makes it the innermost
/// frame (the body's reads and writes find its cells first, <see cref="EvalContext.CellOfObject"/>); Leave gives the caller's
/// frame back, then copies the out and inout formals to their variables, resolved in the caller.
/// </summary>
internal sealed class NeutralActivation(IrRoutine routine, IrValue?[] inValues, IReadOnlyList<IrArg> args) : IIrFrame
{
    private StoreCell[] _cells = [];
    private IIrFrame? _outer;

    public IReadOnlyList<IrStatement> Statements => routine.Body;

    public string Name => routine.Name;

    public string? SourceFile => null;

    /// <summary>This call's cell of <paramref name="o"/>, or null when <paramref name="o"/> is not the routine's.</summary>
    public StoreCell? CellOf(IrSignal o) => routine.Slots.TryGetValue(o, out int at) ? _cells[at] : null;

    public void Enter(EvalContext ctx)
    {
        var slots = routine.Slots;
        var declared = routine.DeclaredIn(routine.CellsOf(ctx));
        _cells = new StoreCell[slots.Count];
        // In and inout formals start from their argument, every other cell from its declared value.
        foreach (var (o, at) in slots)
            _cells[at] = new StoreCell(at < inValues.Length && inValues[at] is { } given ? given : declared[at], o.Type, o.EnumLiterals, 0);
        _outer = ctx.Frame;
        ctx.Frame = this;
        foreach (var local in routine.Locals)
            if (local.Initial is { } initial) _cells[slots[local.Object]].Write(initial.Value(ctx, null, out _));
    }

    public void Reinstate(EvalContext ctx) => ctx.Frame = this;

    public void Leave(EvalContext ctx, int line)
    {
        Unbind(ctx);
        for (int i = 0; i < args.Count; i++)
            if (IrRoutine.CopiedTo(args[i]) is { } v)
                (ctx.CellOfObject(v) ?? throw new SimulationRuntimeException(
                    $"the {routine.Formals[i].Mode} formal \"{routine.Formals[i].Object.Name}\" of \"{routine.Name}\" is copied to \"{v.Name}\", which has no cell where the call is made", line))
                .Write(_cells[i].Packed);
    }

    public void Unbind(EvalContext ctx) => ctx.Frame = _outer;

    /// <summary>The values of the in and inout arguments of <paramref name="args"/>, read in the caller (before the call enters); null for an out formal.</summary>
    public static IrValue?[] InValues(EvalContext ctx, IrRoutine routine, IReadOnlyList<IrArg> args, int line)
    {
        var values = new IrValue?[args.Count];
        for (int i = 0; i < values.Length; i++)
            values[i] = args[i] switch
            {
                IrIn a => a.Value.Value(ctx, null, out _),
                IrInOut { Variable: var v } => (ctx.CellOfObject(v) ?? throw new SimulationRuntimeException(
                    $"the inout argument \"{v.Name}\" of the call to \"{routine.Name}\" has no cell where the call is made", line)).Packed,
                _ => null,
            };
        return values;
    }
}
