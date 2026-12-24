using Interpreter.Ir.Expressions;
using Interpreter.Engine.Execution;

namespace Interpreter.Ir.Statements;

/// <summary><c>return [expression]</c>: ends the innermost subprogram call.</summary>
public sealed class IrReturn : IrStatement
{
    /// <summary>A function's result expression; null in a procedure.</summary>
    public IrExpr? Value { get; init; }

    /// <inheritdoc />
    public override string Text => Value is null ? "return" : $"return {Value.Text}";

    /// <inheritdoc />
    public override T Accept<T>(IIrStatementVisitor<T> visitor) => visitor.Visit(this);

    internal override IEnumerable<IrExpr> OwnExpressions => Value is null ? [] : [Value];

    internal override IEnumerable<IrNode> Nodes() => OwnExpressions.Select(e => e.RootIn(BoundScope));

    /// <summary>
    /// What a function's return hands its caller (v3.3.1 F): the front-end evaluates the value and attaches what fixes
    /// its range when the return type leaves it open; null in a procedure.
    /// </summary>
    internal IIrReturnResult? Result { get; init; }

    /// <summary><c>return</c> (or <c>return value</c> in a function), built from the core's parts (v3.3.3 N2).</summary>
    [System.Diagnostics.CodeAnalysis.Experimental(IrPreliminary.Diagnostic)]
    public static IrReturn Of(IrExpr? value, int sourceLine) =>
        new() { Value = value, SourceLine = sourceLine, Result = value is null ? null : new NeutralReturn(value) };

    internal override Flow Execute(Executor x) => Flow.Return(Result?.Evaluate(x.Context));
}

/// <summary>What a function's <c>return</c> hands its caller, as the front-end evaluates it (v3.3.1 F).</summary>
internal interface IIrReturnResult
{
    /// <summary>The returned value now (with what fixes its range, when the language needs it).</summary>
    object Evaluate(Values.EvalContext ctx);
}
