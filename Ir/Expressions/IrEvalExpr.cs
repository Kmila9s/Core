using Interpreter.Engine.Models;
using Interpreter.Ir.Values;

namespace Interpreter.Ir.Expressions;

/// <summary>
/// An expression a front-end built as an <see cref="IrEval"/> tree over its own kernels and operands (v3.3.3 N2,
/// <see cref="IrExpr.Compile"/>): the engine evaluates the tree; a condition reads its truth by the front-end's rule.
/// It is not described yet (synthesis and flow diagrams read VHDL's expressions only until v3.3.4).
/// </summary>
internal sealed class IrEvalExpr : IrExpr
{
    private readonly Func<IrValue, bool>? _truth;

    public IrEvalExpr(string text, int sourceLine, Func<IrExpr, IrEval> build, Func<IrValue, bool>? truth) : base(text, sourceLine)
    {
        _truth = truth;
        Tree = build(this) ?? throw new ArgumentException(
            $"the builder of the expression \"{text}\" (line {sourceLine}) returned no tree", nameof(build));
        ReadsState = Leaves(Tree).Any(l => l is not IrConstant);
    }

    internal override IrEval Tree { get; }

    internal override bool ReadsState { get; }

    /// <summary>
    /// The operands at the leaves of <paramref name="node"/>, left to right (null for a node of another kind, which counts as
    /// reading state).
    /// </summary>
    internal static IEnumerable<IIrOperand?> Leaves(IrEval node) => node switch
    {
        IrEvalOperand o => [o.Operand],
        IrEvalUnary u => Leaves(u.Operand),
        IrEvalBinary b => Leaves(b.Left).Concat(Leaves(b.Right)),
        IrEvalMalformed m => m.Before.SelectMany(Leaves),
        _ => [null],
    };

    /// <summary>The signals the tree <paramref name="node"/> reads (objects, edges, events, a call's arguments), without repeats.</summary>
    internal static IEnumerable<IrSignal> SignalsOf(IrEval node) =>
        Leaves(node).OfType<IIrReadsSignals>().SelectMany(l => l.Signals).Distinct();

    internal override object Evaluate(EvalContext ctx, string? target) => Tree.Eval(ctx, out _);

    internal override IrValue Value(EvalContext ctx, string? target, out IrForm form) => Tree.Eval(ctx, out form);

    internal override bool Holds(EvalContext ctx)
    {
        var value = Tree.Eval(ctx, out _);
        if (_truth is not null) return _truth(value);
        return value.Kind switch
        {
            IrValueKind.Boolean => value.Bool,
            IrValueKind.Logic => IrLogic.Norm(value.LogicChar) == '1',
            IrValueKind.Integer => value.Int64 != 0,
            _ => throw new SimulationRuntimeException(
                $"the condition \"{Text}\" is a {value.Kind} ({value}), not a truth value: give IrExpr.Compile the language's truth rule", SourceLine),
        };
    }

    private protected override IrNode Describe(IrScope scope) =>
        throw new NotSupportedException(
            $"the expression \"{Text}\" (line {SourceLine}) was built with IrExpr.Compile: describing it (synthesis, resources, flow diagrams) " +
            "comes with the second language in v3.3.4");
}
