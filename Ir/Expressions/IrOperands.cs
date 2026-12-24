using System.Diagnostics.CodeAnalysis;
using Interpreter.Ir.Values;

namespace Interpreter.Ir.Expressions;

/// <summary>A literal or a constant: the same value and form every time (v3.3.3 N2).</summary>
/// <param name="value">The value, packed.</param>
/// <param name="form">Its form, as the language's kernels read it.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrConstant(IrValue value, IrForm form) : IIrOperand
{
    /// <summary>The value.</summary>
    public IrValue Value { get; } = value;

    /// <summary>Its form.</summary>
    public IrForm Form { get; } = form ?? throw new ArgumentNullException(nameof(form));

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = Form;
        return Value;
    }
}

/// <summary>An object of the design (a port, a signal, a process variable) read now (v3.3.3 N2).</summary>
/// <param name="signal">The object.</param>
/// <param name="form">Its form, as the language's kernels read it.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrObjectRead(IrSignal signal, IrForm form) : IIrOperand, IIrReadsSignals
{
    /// <summary>The object read.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    /// <summary>Its form.</summary>
    public IrForm Form { get; } = form ?? throw new ArgumentNullException(nameof(form));

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = Form;
        return ctx.ReadObject(Signal);
    }

    IEnumerable<IrSignal> IIrReadsSignals.Signals => [Signal];
}

/// <summary>
/// A rising (or falling) edge of a signal now, as a boolean (v3.3.3 N2): the language's <c>rising_edge</c>, by the design's
/// logic system (<see cref="EvalContext.IsEdge"/>).
/// </summary>
/// <param name="signal">The signal.</param>
/// <param name="rising">True for a rising edge, false for a falling one.</param>
/// <param name="form">The form of the boolean result, as the language's kernels read it.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrEdgeRead(IrSignal signal, bool rising, IrForm form) : IIrOperand, IIrReadsSignals
{
    /// <summary>The signal.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    /// <summary>True for a rising edge.</summary>
    public bool Rising { get; } = rising;

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = Form;
        return IrValue.Boolean(ctx.IsEdge(Signal, Rising));
    }

    /// <summary>The form of the boolean result.</summary>
    public IrForm Form { get; } = form ?? throw new ArgumentNullException(nameof(form));

    IEnumerable<IrSignal> IIrReadsSignals.Signals => [Signal];
}

/// <summary>A signal's event now (it changed in this instant), as a boolean (v3.3.3 N2, <see cref="EvalContext.HasEvent"/>).</summary>
/// <param name="signal">The signal.</param>
/// <param name="form">The form of the boolean result.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrEventRead(IrSignal signal, IrForm form) : IIrOperand, IIrReadsSignals
{
    /// <summary>The signal.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = Form;
        return IrValue.Boolean(ctx.HasEvent(Signal));
    }

    /// <summary>The form of the boolean result.</summary>
    public IrForm Form { get; } = form ?? throw new ArgumentNullException(nameof(form));

    IEnumerable<IrSignal> IIrReadsSignals.Signals => [Signal];
}

/// <summary>
/// A call to the function <paramref name="routine"/> built from the core's parts (v3.3.3 N2): the arguments are evaluated,
/// then the body runs on its own cells to its <c>return</c>, whose value this operand reads.
/// </summary>
/// <param name="routine">The function.</param>
/// <param name="args">Its arguments, one per formal, in order.</param>
/// <param name="form">The form of its result, as the language's kernels read it.</param>
/// <param name="sourceLine">The line of the call.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrRoutineCall : IIrOperand, IIrReadsSignals
{
    private readonly IrEval[] _args;
    private readonly int _line;

    /// <exception cref="ArgumentException"><paramref name="routine"/> is a procedure, or the count of arguments is not its formals'.</exception>
    public IrRoutineCall(IrRoutine routine, IReadOnlyList<IrEval> args, IrForm form, int sourceLine)
    {
        Routine = routine ?? throw new ArgumentNullException(nameof(routine));
        ArgumentNullException.ThrowIfNull(args);
        if (!routine.IsFunction)
            throw new ArgumentException($"the call at line {sourceLine} reads the procedure \"{routine.Name}\" as a function: a procedure is called by IrCall.Of", nameof(routine));
        routine.CheckCount(args.Count, sourceLine);
        (_args, Form, _line) = ([.. args], form ?? throw new ArgumentNullException(nameof(form)), sourceLine);
    }

    /// <summary>The function called.</summary>
    public IrRoutine Routine { get; }

    /// <summary>The form of its result.</summary>
    public IrForm Form { get; }

    // The signals its arguments read (a wait until on the call waits on them).
    IEnumerable<IrSignal> IIrReadsSignals.Signals => _args.SelectMany(IrEvalExpr.SignalsOf);

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        var values = new IrValue?[_args.Length];
        for (int i = 0; i < values.Length; i++) values[i] = _args[i].Eval(ctx, out _);
        form = Form;
        return Engine.Execution.Executor.RunFunction(ctx, new NeutralActivation(Routine, values, []), _line) is IrValue result ? result
            : throw new Engine.Models.SimulationRuntimeException($"the function \"{Routine.Name}\" (line {Routine.SourceLine}) ended without a return", _line);
    }
}

/// <summary>An operand that reads signals of the design (v3.3.3 N2): what a <c>wait until</c> on it waits on.</summary>
internal interface IIrReadsSignals
{
    /// <summary>The signals it reads.</summary>
    IEnumerable<IrSignal> Signals { get; }
}
