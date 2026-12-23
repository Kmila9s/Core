using System.Runtime.CompilerServices;

// The VHDL front-end (Interpreter) builds and runs IR statements through members that stay internal until the public
// construction API of v3.3.3 N2 (preliminary until the SystemVerilog front-end validates it in v3.3.4).
[assembly: InternalsVisibleTo("Interpreter")]
// The engine suites (Tests/Unit/Kmila.Engine.Tests) check internal engine and IR types.
[assembly: InternalsVisibleTo("Kmila.Engine.Tests")]
