using Interpreter.Ir.Expressions;
using Interpreter.Engine.Execution;

namespace Interpreter.Ir.Statements;

/// <summary>One alternative of an <see cref="IrCase"/>: its choices (empty for <c>others</c>), its line and statements.</summary>
/// <param name="Text">The choices as written, joined by <c> | </c> (<c>others</c> for the catch-all).</param>
public sealed record IrCaseAlternative(IReadOnlyList<IrChoice> Choices, bool IsOthers, int Line, IReadOnlyList<IrStatement> Body, string Text);

/// <summary>
/// How a <c>case</c> picks its branch and how it reads (v3.3.1 F): the front-end evaluates the selector and matches its
/// choices (by value or as text, matching or not) and describes them; the branches are the IR's.
/// </summary>
/// <summary>
/// An arm of a case built from the core's parts (v3.3.3 N2, <see cref="IrCase.Of"/>): its values, or the other values.
/// </summary>
/// <param name="Choices">The values that pick the arm (empty for the arm of the other values).</param>
/// <param name="IsOthers">True for the arm of the other values.</param>
/// <param name="Line">Its source line.</param>
/// <param name="Body">What it runs.</param>
[System.Diagnostics.CodeAnalysis.Experimental(IrPreliminary.Diagnostic)]
public sealed record IrCaseArm(IReadOnlyList<IrValue> Choices, bool IsOthers, int Line, IReadOnlyList<IrStatement> Body);

internal interface IIrCaseSelection
{
    /// <summary>The branch the selector picks now (-1: none, or no selector).</summary>
    int Pick(Values.EvalContext ctx);
    /// <summary>The source line of branch <paramref name="index"/> (where a taken condition is shown).</summary>
    int BranchLine(int index);
    /// <summary>The selector, described.</summary>
    IrNode Selector(IrScope scope);
    /// <summary>The selector as written, or null when it cannot be read back.</summary>
    string? SelectorText { get; }
    /// <summary>True for a matching <c>case?</c>.</summary>
    bool Matching { get; }
    /// <summary>Each branch's choices (described), whether it is <c>others</c>, its line and its choices as written.</summary>
    IReadOnlyList<(IReadOnlyList<IrChoice> Choices, bool IsOthers, int Line, string Text)> Alternatives(IrScope scope);
    /// <summary>The statement's head as written (<c>case sel</c>).</summary>
    string Text { get; }
    /// <summary>What the selection reads.</summary>
    IEnumerable<object> ReadItems { get; }
}

/// <summary><c>case</c>: runs the branch whose choices hold the selector's value.</summary>
public sealed class IrCase : IrStatement
{
    /// <summary>The selection: selector and choices, as the front-end matches and describes them.</summary>
    internal IIrCaseSelection Selection { get; init; } = null!;

    /// <summary>Each branch's statements, aligned with the selection's branches.</summary>
    internal IReadOnlyList<IReadOnlyList<IrStatement>> BranchBodies { get; init; } = [];

    /// <summary>The selector: an object, its slice, or an expression.</summary>
    public IrNode Selector => Selection.Selector(BoundScope);

    /// <summary>The selector as written: an object with its slice (<c>op(3 downto 0)</c>) or an expression; null when it cannot be read back.</summary>
    public string? SelectorText => Selection.SelectorText;

    /// <summary>True for <c>case?</c> (matching: <c>-</c> in a choice matches anything).</summary>
    public bool Matching => Selection.Matching;

    /// <summary>The alternatives, in order.</summary>
    public IReadOnlyList<IrCaseAlternative> Alternatives =>
        [.. Selection.Alternatives(BoundScope).Select((a, i) => new IrCaseAlternative(a.Choices, a.IsOthers, a.Line, BranchBodies[i], a.Text))];

    /// <inheritdoc />
    public override string Text => Selection.Text;

    /// <inheritdoc />
    public override T Accept<T>(IIrStatementVisitor<T> visitor) => visitor.Visit(this);

    internal override IEnumerable<IReadOnlyList<IrStatement>> Blocks => BranchBodies;

    internal override IEnumerable<IrNode> Nodes() => [Selector];

    /// <summary>What the statement reads: its selector (v3.2.5 D6).</summary>
    internal override IEnumerable<object> ReadItems => Selection.ReadItems;

    /// <summary>
    /// <c>case selector is arms</c>, built from the core's parts (v3.3.3 N2): runs the first arm with a choice equal to the
    /// selector's value, else the arm of the other values (at most one), else nothing.
    /// </summary>
    /// <exception cref="ArgumentException">No arm, more than one arm of the other values, or an arm with no choice.</exception>
    [System.Diagnostics.CodeAnalysis.Experimental(IrPreliminary.Diagnostic)]
    public static IrCase Of(IrExpr selector, IReadOnlyList<IrCaseArm> arms, int sourceLine)
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(arms);
        if (arms.Count == 0) throw new ArgumentException($"the case at line {sourceLine} (case {selector.Text}) has no arm", nameof(arms));
        if (arms.Count(a => a.IsOthers) > 1)
            throw new ArgumentException($"the case at line {sourceLine} (case {selector.Text}) has more than one arm of the other values", nameof(arms));
        if (arms.FirstOrDefault(a => !a.IsOthers && a.Choices.Count == 0) is { } empty)
            throw new ArgumentException($"the arm at line {empty.Line} of the case at line {sourceLine} has no choice (and is not the arm of the other values)", nameof(arms));
        return new IrCase
        {
            SourceLine = sourceLine,
            Selection = new NeutralCaseSelection(selector, arms, sourceLine),
            BranchBodies = [.. arms.Select(a => a.Body)],
        };
    }

    internal override Flow Execute(Executor x)
    {
        int picked = Selection.Pick(x.Context);
        if (picked < 0) return Flow.Next;
        x.ConditionTaken(Selection.BranchLine(picked));
        x.PushBlock(BranchBodies[picked]);
        return Flow.Next;
    }
}
