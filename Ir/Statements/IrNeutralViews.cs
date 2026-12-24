using Interpreter.Engine;
using Interpreter.Engine.Models;
using Interpreter.Ir.Expressions;
using Interpreter.Ir.Values;

namespace Interpreter.Ir.Statements;

/// <summary>
/// The core's own reading of a plain assignment built from its parts (v3.3.3 N2, <see cref="IrAssign.Simple"/>): one
/// branch that writes the value to the target, at once or after a fixed delay. VHDL reads its assignments its own way.
/// </summary>
internal sealed class NeutralAssignView : IIrAssignView
{
    private readonly IrTarget _target;
    private readonly IrExpr _value;
    private readonly string _name;

    public NeutralAssignView(IrTarget target, IrExpr value, bool variable, int line, long afterFs, DelayMechanism mechanism)
    {
        _target = target;
        _value = value;
        _name = target is IIrNamedTarget named ? named.Name : target.GetType().Name;
        IsVariable = variable;
        IIrWaveform? waveform = variable || (afterFs == 0 && mechanism == DelayMechanism.Inertial) ? null : new FixedWaveform(mechanism, afterFs);
        Branches = [new IrAssignBranch(new IrWrite(target, value, _name, waveform, [], variable, notWritable: null, line), null, null, false, [value])];
        Text = $"{_name} {(variable ? ":=" : "<=")} {(mechanism == DelayMechanism.Transport && !variable ? "transport " : "")}{value.Text}" +
               (afterFs > 0 && !variable ? $" after {IrTime.Readable((ulong)afterFs)}" : "");
    }

    public IReadOnlyList<IrAssignBranch> Branches { get; }
    public int Pick(EvalContext ctx) => 0;
    public IrAssignKind Kind => IrAssignKind.Simple;
    public bool IsVariable { get; }
    public string TargetText => _name;
    public IrTarget? Destination => _target;
    public IrAssignTarget Target(IrScope scope) => _target.Describe(scope);
    public string? SelectorText => null;
    public IrNode? Selector(IrScope scope) => null;
    public IReadOnlyList<IrAssignAlternative> Alternatives(IrScope scope) => [new IrAssignAlternative(_value.RootIn(scope), null, [], false)];
    public string Text { get; }
    public IEnumerable<object> ReadItems => [_value];

    // One element after a fixed delay, with its mechanism; the reject limit is the delay (LRM 10.5.2.1 without "reject").
    private sealed class FixedWaveform(DelayMechanism mechanism, long afterFs) : IIrWaveform
    {
        public DelayMechanism Mechanism => mechanism;
        public bool IsPlain => false;
        public int Count => 1;
        public long ElementDelayFs(EvalContext ctx, int index, int line) => afterFs;
        public long RejectFs(EvalContext ctx, int line) => -1;
    }
}

/// <summary>
/// The objects a wait built from the core's parts resumes on (v3.3.3 N2): a fixed list of the design's signals, the same
/// in every run (no subprogram formal stands for an actual).
/// </summary>
internal sealed class NeutralSensitivity(IrSignal[] on) : IIrWaitSensitivity
{
    public static readonly NeutralSensitivity None = new([]);

    public IReadOnlyList<IrSignal> On(IrScope scope) => on;
    public string? OnText(bool hasCondition) => hasCondition || on.Length == 0 ? null : string.Join(", ", on.Select(s => s.Name));
    public WaitKeys Resolve(EvalContext ctx) => new(on, on, []);
}

/// <summary>
/// The range of a for loop built from the core's parts (v3.3.3 N2, <see cref="IrLoop.For"/>): bounds evaluated once on entry
/// as integers, the parameter an integer object of the design written at each iteration.
/// </summary>
internal sealed class NeutralForRange(IrSignal parameter, IrExpr first, IrExpr last, bool ascending, int line) : IIrForRange
{
    public (int Start, int End) Bounds(EvalContext ctx) => (Bound(ctx, first, "first"), Bound(ctx, last, "last"));

    private int Bound(EvalContext ctx, IrExpr bound, string which)
    {
        var value = bound.Value(ctx, null, out _);
        if (value.Kind != IrValueKind.Integer || value.Int64 is < int.MinValue or > int.MaxValue)
            throw new SimulationRuntimeException(
                $"the {which} bound of \"{Text}\" is {value} ({value.Kind}): a for loop built from the core's parts counts over integers of 32 bits", line);
        return (int)value.Int64;
    }

    public bool AscendingNow(EvalContext ctx) => ascending;

    /// <summary>The loop's parameter.</summary>
    public IrSignal Object => parameter;

    public void SetParameter(EvalContext ctx, long value) =>
        (ctx.CellOfObject(parameter) ?? throw new SimulationRuntimeException(
            $"the loop parameter \"{parameter.Name}\" has no cell in this run (IrBasicRuntime.Seal numbers the parameters of the processes' loops, a routine's call those of its body)", line))
        .Write(IrValue.Integer(value));

    public void Declare(IrScope scope) { } // the front-end built the parameter; Seal numbers it

    public IrSignal? Parameter(IrScope scope) => parameter;

    public IrNode First(IrScope scope) => first.RootIn(scope);

    public IrNode Last(IrScope scope) => last.RootIn(scope);

    public bool Ascending => ascending;

    public IrRange? StaticRange => null;

    public string Text => $"for {parameter.Name} in {first.Text} {(ascending ? "to" : "downto")} {last.Text}";

    public IEnumerable<IrExpr> Expressions => [first, last];
}

/// <summary>
/// The choices of a case built from the core's parts (v3.3.3 N2, <see cref="IrCase.Of"/>): the first arm with a choice equal
/// to the selector's value (<see cref="IrValue.Equals(IrValue)"/>), else the arm of the other values, else none.
/// </summary>
internal sealed class NeutralCaseSelection(IrExpr selector, IReadOnlyList<IrCaseArm> arms, int line) : IIrCaseSelection
{
    public int Pick(EvalContext ctx)
    {
        var value = selector.Value(ctx, null, out _);
        int others = -1;
        for (int i = 0; i < arms.Count; i++)
        {
            if (arms[i].IsOthers) { others = i; continue; }
            foreach (var choice in arms[i].Choices)
                if (choice.Equals(value)) return i;
        }
        return others;
    }

    public int BranchLine(int index) => arms[index].Line;

    public IrNode Selector(IrScope scope) => selector.RootIn(scope);

    public string? SelectorText => selector.Text;

    public bool Matching => false;

    public IReadOnlyList<(IReadOnlyList<IrChoice> Choices, bool IsOthers, int Line, string Text)> Alternatives(IrScope scope) =>
        [.. arms.Select(a => ((IReadOnlyList<IrChoice>)(a.IsOthers ? [IrChoiceOthers.Instance] : [.. a.Choices.Select(c => (IrChoice)new IrChoiceValue(c.ToString()))]),
            a.IsOthers, a.Line, a.IsOthers ? "others" : string.Join(" | ", a.Choices)))];

    public string Text => $"case {selector.Text}";

    public IEnumerable<object> ReadItems => [selector];

    public int Line => line;
}

/// <summary>The value a <c>return</c> built from the core's parts gives (v3.3.3 N2, <see cref="IrReturn.Of"/>): the packed value, boxed.</summary>
internal sealed class NeutralReturn(IrExpr value) : IIrReturnResult
{
    public object Evaluate(EvalContext ctx) => value.Value(ctx, null, out _);
}

/// <summary>A call to a procedure built from the core's parts (v3.3.3 N2, <see cref="IrCall.Of"/>).</summary>
internal sealed class NeutralProcedureCall(IrRoutine routine, IReadOnlyList<IrArg> args) : IIrProcedureCall
{
    public IrRoutine Routine => routine;

    public string Name => routine.Name;

    public IrSubprogram? Callee(IrScope scope) => null; // described with the second language (v3.3.4)

    public IReadOnlyList<IrArgument> Arguments(IrScope scope) => throw new NotSupportedException(
        $"the call to \"{routine.Name}\" was built with IrCall.Of: describing the core's routines (flow, synthesis) comes with the second language in v3.3.4");

    public bool MayWait(IrCall statement) => IrWalk.Descendants(routine.Body).OfType<IrWait>().Any();

    public string Text => $"{routine.Name}({args.Count} argument(s))";

    public IEnumerable<object> ReadItems => args.OfType<IrIn>().Select(a => (object)a.Value);

    public void Enter(Engine.Execution.Executor x, int line) =>
        x.PushCall(new NeutralActivation(routine, NeutralActivation.InValues(x.Context, routine, args, line), args), line);
}
