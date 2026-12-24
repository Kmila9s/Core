using System.Diagnostics.CodeAnalysis;
using Interpreter.Engine;
using Interpreter.Engine.Models;
using Interpreter.Ir.Expressions;
using Interpreter.Ir.Statements;
using Interpreter.Ir.Values;

namespace Interpreter.Ir;

/// <summary>
/// The runtime of a front-end that builds its IR with the core's public parts (v3.3.3 N2): the expressions it writes as
/// <see cref="IrEval"/> trees (<see cref="IrExpr.Compile"/>), the statements it composes from the core's factories
/// (<see cref="IrAssign.Simple"/>, <see cref="IrWait.ForTime"/>, …). It starts a run over the design's objects, each at its
/// declared value (<see cref="DeclaredValue"/>), and declares a process's drivers from the signals its assignments write.
/// A language gives its identifier rule (<see cref="IrNames"/>) and its operator rules; it may derive to say how its
/// objects start. Preliminary: SvFrontend validates it in v3.3.4.
/// </summary>
/// <param name="names">How the language compares its identifiers.</param>
/// <param name="operators">The language's operator rules (result widths, integer folding).</param>
[Experimental(IrPreliminary.Diagnostic)]
public class IrBasicRuntime(IrNames names, IIrOperatorRules operators) : IrRuntime
{
    /// <summary>Nothing compiles here: the front-end hands over expressions it built (the compile-once guard reads 0).</summary>
    public override long CompileCount => 0;

    /// <inheritdoc />
    public override IrNames Names { get; } = names ?? throw new ArgumentNullException(nameof(names));

    /// <inheritdoc />
    public override IIrOperatorRules Operators { get; } = operators ?? throw new ArgumentNullException(nameof(operators));

    private SimulationContext? _elaboration;

    /// <inheritdoc />
    internal override SimulationContext Elaboration => LazyInitializer.EnsureInitialized(ref _elaboration);

    /// <summary>
    /// The value <paramref name="signal"/> holds before anything writes it: its <see cref="IrSignal.InitialValue"/> when it
    /// has one, else the language's unknown state for a logic object (<c>U</c>, else <c>X</c>, else the first of
    /// <paramref name="logic"/>'s states), 0 for a number, false, an enumeration's first literal.
    /// </summary>
    /// <exception cref="InvalidOperationException">The initial value does not read as a value of the object's type.</exception>
    protected internal virtual IrValue DeclaredValue(IrSignal signal, IrLogicSystem logic)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(logic);
        if (signal.InitialValue is { } text)
        {
            if (signal.Type == IrTypeKind.Boolean && bool.TryParse(text, out bool b)) return IrValue.Boolean(b);
            var value = IrValues.Of(text, signal.Type, signal.EnumLiterals);
            // A real keeps a text that is not the double's own ("1.0"); a string or a character is text.
            return value.Kind != IrValueKind.Text || signal.Type is IrTypeKind.Real or IrTypeKind.String or IrTypeKind.Character ? value
                : throw new InvalidOperationException(
                    $"the initial value \"{text}\" of \"{signal.Name}\" does not read as a {signal.Type} (width {signal.Width}): " +
                    "write it as the core packs that type (a state per bit, a decimal integer, an enumeration literal, true/false)");
        }
        char unknown = logic.IsState('U') ? 'U' : logic.IsState('X') ? 'X' : logic.States[0];
        return signal.Type switch
        {
            IrTypeKind.Logic or IrTypeKind.Bit => IrValue.Logic(signal.Type == IrTypeKind.Bit ? '0' : unknown),
            IrTypeKind.LogicVector => IrValues.Of(new string(unknown, Math.Max(signal.Width, 1)), signal.Type),
            IrTypeKind.Integer => IrValue.Integer(signal.ValueRange?.Low ?? 0),
            IrTypeKind.Boolean => IrValue.Boolean(false),
            IrTypeKind.Real => IrValue.Real(0),
            IrTypeKind.Time => IrValue.Time(0),
            IrTypeKind.Enum when signal.EnumLiterals is { Count: > 0 } literals => IrValue.Enum(0, literals),
            _ => IrValue.None,
        };
    }

    /// <summary>
    /// Makes <paramref name="design"/> runnable: numbers its objects (ports, body objects, process variables and the
    /// parameters of its <c>for</c> loops), each with its declared value, and binds its processes' statements. Done once;
    /// a run of a design not sealed yet seals it first.
    /// </summary>
    /// <exception cref="ArgumentException">The design belongs to another runtime.</exception>
    public IrDesign Seal(IrDesign design)
    {
        ArgumentNullException.ThrowIfNull(design);
        if (!ReferenceEquals(design.Runtime, this))
            throw new ArgumentException(
                $"the IR design \"{design.Name}\" belongs to another runtime ({design.Runtime.GetType().Name}): seal it with its own", nameof(design));
        lock (design)
        {
            if (design.Cells is not null) return design;
            var scope = new BasicScope();
            foreach (var process in design.Processes) IrBind.Body(process.Body, scope);
            // The parameters of the processes' for loops are objects of the run like the variables (v3.2.7 C3b).
            var loopParameters = design.Processes.SelectMany(p => IrWalk.Descendants(p.Body)).OfType<IrLoop>()
                .Select(l => l.Range?.Parameter(scope)).OfType<IrSignal>().Distinct().ToList();
            var numbered = design.Objects.Concat(design.Processes.SelectMany(p => p.Variables)).Concat(loopParameters).Distinct().ToList();
            design.LoopParameters = loopParameters;
            design.Scope = scope;
            design.Cells = new BasicCells(this, design.Logic, numbered, [.. design.Objects]);
        }
        return design;
    }

    /// <inheritdoc />
    internal override EvalContext StartRun(IrDesign design, RunSeed seed, SimulationContext simulation, bool strict)
    {
        Seal(design);
        var objects = design.Objects.Concat(design.Processes.SelectMany(p => p.Variables)).ToList();
        var store = SignalStore.Start(design.Cells, objects.Concat(design.LoopParameters));
        var ctx = new EvalContext(this, simulation, store, strict);
        if (seed.Policy == InitialValuePolicy.Didactic)
        {
            var driven = seed.Driven.ToHashSet();
            foreach (var signal in objects)
                if (!driven.Contains(signal) && signal.Kind != IrObjectKind.Constant && (signal.PortMode is not null || !signal.HasInitializer)
                    && DidacticValue(signal) is { } zero)
                    store.CellOf(signal)!.Write(zero);
        }
        foreach (var (signal, value, part) in seed.Initials) store.Write(ctx, signal, value, part, scheduler: null);
        return ctx;
    }

    // The didactic start (InitialValuePolicy.Didactic): 0 for a logic object, a vector or a number, false; nothing else.
    private static IrValue? DidacticValue(IrSignal signal) => signal.Type switch
    {
        IrTypeKind.Logic or IrTypeKind.Bit => IrValue.Logic('0'),
        IrTypeKind.LogicVector => IrValues.Of(new string('0', Math.Max(signal.Width, 1)), signal.Type),
        IrTypeKind.Integer => IrValue.Integer(0),
        IrTypeKind.Boolean => IrValue.Boolean(false),
        _ => null,
    };

    /// <inheritdoc />
    /// <remarks>
    /// One driver per signal a body assigns (whole objects: the core's targets write no parts yet), and per signal an
    /// <c>out</c> formal of a called routine drives.
    /// </remarks>
    internal override void DeclareDrivers(object owner, IReadOnlyList<IrStatement> body, EvalContext ctx, SignalScheduler scheduler)
    {
        var visited = new HashSet<IrRoutine>(ReferenceEqualityComparer.Instance);
        Declare(body);

        void Declare(IReadOnlyList<IrStatement> statements)
        {
            foreach (var statement in IrWalk.Descendants(statements))
                if (statement is IrAssign { IsVariable: false, Destination: IrSignalTarget target } assign)
                    scheduler.DeclareDriver(target.Signal, owner, covers: null, assign.SourceLine);
                else if (statement is IrCall { Procedure: NeutralProcedureCall call } && visited.Add(call.Routine))
                    Declare(call.Routine.Body); // the signals a called procedure assigns are driven by this process
        }
    }

    /// <summary>None: a design built with the core's parts elaborates no instance of another unit (no hierarchy yet).</summary>
    internal override IrDesign? UnitInterface(string unit) => null;

    /// <summary>The numbered objects of a sealed design: each holds its declared value; values are the packed ones (no other boxing).</summary>
    private sealed class BasicCells : IrCells
    {
        private readonly IrBasicRuntime _runtime;
        private readonly IrLogicSystem _logic;
        private readonly IrSignal[] _signals;
        private readonly IrValue[] _declared;

        public BasicCells(IrBasicRuntime runtime, IrLogicSystem logic, IReadOnlyList<IrSignal> numbered, IReadOnlyList<IrSignal> objects)
        {
            _runtime = runtime;
            _logic = logic;
            _signals = [.. numbered];
            _declared = new IrValue[_signals.Length];
            for (int i = 0; i < _signals.Length; i++)
            {
                if (_signals[i].Index >= 0 && _signals[i].Index != i)
                    throw new InvalidOperationException(
                        $"\"{_signals[i].Name}\" is already an object of another design (numbered {_signals[i].Index} there): an IrSignal belongs to one design");
                _signals[i].Index = i;
                _declared[i] = runtime.DeclaredValue(_signals[i], logic);
            }
            Objects = objects;
        }

        public override int Count => _signals.Length;

        public override IReadOnlyList<IrSignal> Objects { get; }

        public override IrSignal SignalAt(int index) => _signals[index];

        public override IrValue Declared(IrSignal signal) =>
            (uint)signal.Index < (uint)_signals.Length && ReferenceEquals(_signals[signal.Index], signal)
                ? _declared[signal.Index]
                : _runtime.DeclaredValue(signal, _logic);

        public override object Box(IrValue packed) => packed;

        public override StoreCell NewCell(IrSignal signal) => new(Declared(signal), signal.Type, signal.EnumLiterals, 0);

        public override void WriteWhole(EvalContext ctx, IrSignal signal, IrValue packed) =>
            (ctx.Store?.CellOf(signal) ?? throw new InvalidOperationException(
                $"\"{signal.Name}\" ({signal.Kind}) has no cell in this run: only the objects of the running design can be written from outside"))
            .Write(packed);
    }

    /// <summary>The scope of a sealed design: opaque, as every scope is to the IR.</summary>
    private sealed class BasicScope : IrScope;
}

/// <summary>The diagnostic id of the core's preliminary API (v3.3.3 N2): it may change until SvFrontend validates it in v3.3.4.</summary>
public static class IrPreliminary
{
    /// <summary>The id a user of the preliminary API suppresses (<c>#pragma warning disable KMILA_IR_PRELIMINARY</c>).</summary>
    public const string Diagnostic = "KMILA_IR_PRELIMINARY";
}
