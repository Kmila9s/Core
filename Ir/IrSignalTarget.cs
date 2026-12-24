using System.Diagnostics.CodeAnalysis;
using Interpreter.Engine;
using Interpreter.Engine.Models;
using Interpreter.Ir.Expressions;
using Interpreter.Ir.Statements;
using Interpreter.Ir.Values;

namespace Interpreter.Ir;

/// <summary>
/// A whole object of the running design as the target of an assignment built from the core's parts (v3.3.3 N2): a
/// signal through its process's driver, a variable (or a write without a scheduler) at once. Parts come with v3.3.4.
/// </summary>
/// <param name="signal">The object written: a port, a body signal or a process variable of the design.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrSignalTarget(IrSignal signal) : IrTarget, IIrNamedTarget
{
    /// <summary>The object written.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    string IIrNamedTarget.Name => Signal.Name;

    /// <inheritdoc />
    public override void Assign(EvalContext ctx, IrValue value, int sourceLine)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        (ctx.Store?.CellOf(Signal) ?? throw new SimulationRuntimeException(
            $"\"{Signal.Name}\" ({Signal.Kind}) has no cell in this run: only an object of the running design can be assigned", sourceLine))
            .Write(value);
    }

    /// <inheritdoc />
    public override void Schedule(EvalContext ctx, SignalScheduler scheduler, IReadOnlyList<WaveformElement> elements, int sourceLine,
        DelayMechanism mechanism, long rejectFs)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(elements);
        var assigned = new AssignedElement[elements.Count];
        for (int i = 0; i < assigned.Length; i++) assigned[i] = new AssignedElement(elements[i].Value, elements[i].AfterFs);
        scheduler.ScheduleWaveform(Signal, assigned, sourceLine, span: null, covers: null, mechanism, rejectFs);
    }

    internal override IrAssignTarget Describe(IrScope scope) =>
        new IrObjectTarget(Signal, Signal.Name, new IrRef(Signal, Signal.Name, Signal.Type, Signal.Width));
}

/// <summary>A target that names what it writes (the text of an assignment built from the core's parts).</summary>
internal interface IIrNamedTarget
{
    /// <summary>The object written, as the language names it.</summary>
    string Name { get; }
}
