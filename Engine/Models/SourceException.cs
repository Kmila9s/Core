namespace Interpreter.Engine.Models;

/// <summary>
/// An error of the design with its position in the source (v3.3.3 N1): a front-end's analysis error (VHDL's
/// <c>Parser.Models.ParserException</c>) or a run-time error of the simulated design (<see cref="SimulationRuntimeException"/>).
/// The engine reports it as the design's <c>(error)</c>, never as Kmila's own <c>(internal error)</c> (<see cref="RunMessage"/>,
/// G145); a new front-end derives its errors from it. <see cref="Exception.Message"/> carries the position for a log;
/// <see cref="Reason"/> is the text without it, what a diagnostic formats with the position as GHDL writes it.
/// </summary>
public abstract class SourceException : Exception, ISourcePosition
{
    /// <summary>
    /// The error with <paramref name="message"/> (its position, when known, already in it) and <paramref name="reason"/>, the
    /// same text without the position; caused by <paramref name="inner"/> when there is one (rule 25).
    /// </summary>
    protected SourceException(string message, string reason, int line = 0, int column = 0, string? context = null, string? file = null,
        Exception? inner = null) : base(message, inner)
    {
        Reason = reason;
        Line = line;
        Column = column;
        Context = context;
        File = file;
    }

    /// <summary>1-based line, or 0 when unknown.</summary>
    public int Line { get; }

    /// <summary>1-based column, or 0 when unknown.</summary>
    public int Column { get; }

    /// <summary>The offending text (a token or name) when known (<see cref="ISourcePosition.Context"/>).</summary>
    public string? Context { get; }

    /// <summary>The source file of the position when it is not the parsed text itself; null otherwise.</summary>
    public string? File { get; }

    /// <summary>The message without its position.</summary>
    public string Reason { get; }
}
