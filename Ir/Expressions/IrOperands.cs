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
public sealed class IrObjectRead(IrSignal signal, IrForm form) : IIrOperand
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
}

/// <summary>
/// A rising (or falling) edge of a signal now, as a boolean (v3.3.3 N2): the language's <c>rising_edge</c>, by the design's
/// logic system (<see cref="EvalContext.IsEdge"/>).
/// </summary>
/// <param name="signal">The signal.</param>
/// <param name="rising">True for a rising edge, false for a falling one.</param>
/// <param name="form">The form of the boolean result, as the language's kernels read it.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrEdgeRead(IrSignal signal, bool rising, IrForm form) : IIrOperand
{
    /// <summary>The signal.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    /// <summary>True for a rising edge.</summary>
    public bool Rising { get; } = rising;

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = _form;
        return IrValue.Boolean(ctx.IsEdge(Signal, Rising));
    }

    private readonly IrForm _form = form ?? throw new ArgumentNullException(nameof(form));
}

/// <summary>A signal's event now (it changed in this instant), as a boolean (v3.3.3 N2, <see cref="EvalContext.HasEvent"/>).</summary>
/// <param name="signal">The signal.</param>
/// <param name="form">The form of the boolean result.</param>
[Experimental(IrPreliminary.Diagnostic)]
public sealed class IrEventRead(IrSignal signal, IrForm form) : IIrOperand
{
    /// <summary>The signal.</summary>
    public IrSignal Signal { get; } = signal ?? throw new ArgumentNullException(nameof(signal));

    /// <inheritdoc />
    public IrValue Read(EvalContext ctx, out IrForm form)
    {
        form = _form;
        return IrValue.Boolean(ctx.HasEvent(Signal));
    }

    private readonly IrForm _form = form ?? throw new ArgumentNullException(nameof(form));
}
