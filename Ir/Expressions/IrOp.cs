namespace Interpreter.Ir.Expressions;

/// <summary>The operators of an expression, language-neutral (v3.2.4 D).</summary>
public enum IrOp
{
    /// <summary><c>and</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    And,
    /// <summary><c>or</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    Or,
    /// <summary><c>nand</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    Nand,
    /// <summary><c>nor</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    Nor,
    /// <summary><c>xor</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    Xor,
    /// <summary><c>xnor</c> (on an <see cref="IrUnary"/>: the reduction).</summary>
    Xnor,
    /// <summary><c>not</c>.</summary>
    Not,
    /// <summary><c>abs</c>.</summary>
    Abs,
    /// <summary><c>??</c> (condition operator).</summary>
    Condition,
    /// <summary>Unary minus (<c>-x</c>).</summary>
    Negate,
    /// <summary>Unary plus (<c>+x</c>).</summary>
    Identity,
    /// <summary><c>+</c>.</summary>
    Add,
    /// <summary><c>-</c>.</summary>
    Sub,
    /// <summary><c>*</c>.</summary>
    Mul,
    /// <summary><c>/</c>.</summary>
    Div,
    /// <summary><c>mod</c>.</summary>
    Mod,
    /// <summary><c>rem</c>.</summary>
    Rem,
    /// <summary><c>**</c>.</summary>
    Pow,
    /// <summary><c>=</c>.</summary>
    Eq,
    /// <summary><c>/=</c>.</summary>
    Ne,
    /// <summary><c>&lt;</c>.</summary>
    Lt,
    /// <summary><c>&lt;=</c> (relational).</summary>
    Le,
    /// <summary><c>&gt;</c>.</summary>
    Gt,
    /// <summary><c>&gt;=</c>.</summary>
    Ge,
    /// <summary><c>?=</c>.</summary>
    MatchEq,
    /// <summary><c>?/=</c>.</summary>
    MatchNe,
    /// <summary><c>sll</c>.</summary>
    Sll,
    /// <summary><c>srl</c>.</summary>
    Srl,
    /// <summary><c>sla</c>.</summary>
    Sla,
    /// <summary><c>sra</c>.</summary>
    Sra,
    /// <summary><c>rol</c>.</summary>
    Rol,
    /// <summary><c>ror</c>.</summary>
    Ror,
    /// <summary><c>&amp;</c> (concatenation).</summary>
    Concat,
    /// <summary>Matching <c>?&lt;</c> (VHDL-2008; described, not evaluated, v3.3.1 C).</summary>
    MatchLt,
    /// <summary>Matching <c>?&lt;=</c> (VHDL-2008; described, not evaluated).</summary>
    MatchLe,
    /// <summary>Matching <c>?&gt;</c> (VHDL-2008; described, not evaluated).</summary>
    MatchGt,
    /// <summary>Matching <c>?&gt;=</c> (VHDL-2008; described, not evaluated).</summary>
    MatchGe,
}

/// <summary>
/// What the IR knows of its operators: which compare (their spelling is the front-end's:
/// <c>Interpreter.Vhdl.Lowering.VhdlOperators</c>, v3.3.1 C; their result widths and integer arithmetic are the
/// language's: <see cref="IIrOperatorRules"/>, v3.3.3 N4).
/// </summary>
public static class IrOps
{
    /// <summary>True for the relational operators: their result is one boolean.</summary>
    public static bool IsComparison(IrOp op) => op is IrOp.Eq or IrOp.Ne or IrOp.Lt or IrOp.Le or IrOp.Gt or IrOp.Ge;

    /// <summary>True for the matching comparisons (<c>?=</c>, <c>?/=</c>, <c>?&lt;</c>, …): their result is one logic value.</summary>
    public static bool IsMatching(IrOp op) => op is IrOp.MatchEq or IrOp.MatchNe or IrOp.MatchLt or IrOp.MatchLe or IrOp.MatchGt or IrOp.MatchGe;
}
