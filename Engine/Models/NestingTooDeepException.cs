using System.Runtime.CompilerServices;

namespace Interpreter.Engine.Models;

/// <summary>
/// The design nests statements, expressions or generates deeper than the stack of the thread that reads or runs it holds: the load
/// (or the run) stops with this error at the line where the stack ran out, instead of the whole process ending in a stack overflow
/// (which .NET cannot catch). No fixed limit on how VHDL is written (rule 26): only the stack the host gives decides.
/// </summary>
public sealed class NestingTooDeepException : SourceException, IRelocatable<NestingTooDeepException>
{
    private NestingTooDeepException(string reason, int line, string? file, Exception? inner = null)
        : base(reason, reason, line, file: file, inner: inner) { } // the position travels in Line/File: a diagnostic prints it

    /// <summary>
    /// Throws when the current thread has too little stack left to read one level deeper at 1-based <paramref name="line"/>; a
    /// cheap check, made where a reader recurses (statements, expressions, blocks and generates inside each other).
    /// </summary>
    public static void ThrowIfTooDeep(int line)
    {
        if (RuntimeHelpers.TryEnsureSufficientExecutionStack()) return;
        throw new NestingTooDeepException(
            "statements, expressions or generates nested too deeply here: the stack this host gives a design is used up at this depth; " +
            "move part of the nesting into a subprogram, a separate process or a signal", line, null);
    }

    /// <summary>This error located at <paramref name="line"/> of <paramref name="file"/>.</summary>
    public NestingTooDeepException Relocated(string file, int line) => new(Reason, line, file, this);
}
