namespace Interpreter.Ir;

/// <summary>
/// How a language's logic behaves over the <see cref="IrLogic"/> states (v3.3.1 C): the front-end declares it in
/// <see cref="IrDesign.Logic"/> and the engine resolves drivers and detects edges with it, never with one language's
/// tables. It also declares which of the canonical states the language uses (<see cref="States"/>, v3.3.3 N5) and how a VCD
/// writes them (<see cref="VcdChar"/>). VHDL's is IEEE 1164 (<c>Interpreter.Vhdl.Semantics.Std1164</c>).
/// </summary>
public abstract class IrLogicSystem
{
    /// <summary>The system's name, for messages (<c>IEEE 1164</c>).</summary>
    public abstract string Name { get; }

    /// <summary>
    /// The states the language uses: a subset of <see cref="IrLogic.States"/> in the language's own order, upper case (IEEE 1164
    /// all nine; a 4-state language <c>01XZ</c>). The numbering stays the canonical one: this only says which states are valid.
    /// </summary>
    public abstract string States { get; }

    /// <summary>
    /// How a VCD writes state <paramref name="c"/> (any case), and, for a character that is no state, how it writes an unknown
    /// value. By default the canonical form, <see cref="IrLogic.VcdChar"/>: the state as it is, upper case, as GHDL does; a
    /// language whose dumps spell states otherwise (Verilog's <c>x</c>/<c>z</c>) overrides it.
    /// </summary>
    public virtual char VcdChar(char c) => IrLogic.VcdChar(c);

    /// <summary>True when <paramref name="c"/> is one of <see cref="States"/> (any case).</summary>
    public bool IsState(char c) => States.IndexOf(IrLogic.Norm(c)) >= 0;

    /// <summary>True when every character of <paramref name="s"/> is one of <see cref="States"/> (any case) and there is at least one.</summary>
    public bool IsVector(string s)
    {
        foreach (char c in s) if (!IsState(c)) return false;
        return s.Length > 0;
    }

    /// <summary>The value of one element driven by <paramref name="a"/> and <paramref name="b"/>; folding it over every driver resolves N of them.</summary>
    public abstract char Resolve(char a, char b);

    /// <summary>True when an element going from <paramref name="from"/> to <paramref name="to"/> is a rising edge.</summary>
    public abstract bool IsRising(char from, char to);

    /// <summary>True when an element going from <paramref name="from"/> to <paramref name="to"/> is a falling edge.</summary>
    public abstract bool IsFalling(char from, char to);
}
