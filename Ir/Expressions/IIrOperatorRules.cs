namespace Interpreter.Ir.Expressions;

/// <summary>
/// What a language's operators do that readers outside its front-end apply (v3.3.3 N4): the width of an operator's result
/// and the integer arithmetic constants fold with. Given by the load's runtime (<see cref="IrRuntime.Operators"/>); VHDL's
/// are numeric_std's (<c>*</c> the sum of the widths, <c>/</c> the left, <c>mod</c>/<c>rem</c> the right), SystemVerilog's
/// will differ (<c>*</c> the wider operand). A width that depends on where the result goes (SystemVerilog's
/// context-determined widths) is the front-end's lowering, not this contract: it writes the resize into the IR, and readers
/// take the widths the IR states. Preliminary until a second front-end uses it (signedness and the folded value's width
/// are not part of it yet).
/// </summary>
public interface IIrOperatorRules
{
    /// <summary>
    /// The width of <paramref name="op"/>'s result over operands <paramref name="leftWidth"/> and
    /// <paramref name="rightWidth"/> bits wide (0 = unknown) of kinds <paramref name="leftType"/> and
    /// <paramref name="rightType"/>, as the operator alone determines it.
    /// </summary>
    int ResultWidth(IrOp op, int leftWidth, IrTypeKind leftType, int rightWidth, IrTypeKind rightType);

    /// <summary>
    /// <paramref name="left"/> <paramref name="op"/> <paramref name="right"/> by the language's integer arithmetic, or null
    /// when it is not folded: an operator that is not integer arithmetic, a zero divisor (the simulator's run-time error,
    /// left to the design), or a result the language does not fold (beyond 64 bits).
    /// </summary>
    long? FoldInteger(IrOp op, long left, long right);
}
