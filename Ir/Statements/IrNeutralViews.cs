using Interpreter.Engine;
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
