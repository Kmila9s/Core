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
