<p align="right"><a href="README.es.md">Español</a></p>

# Core — Kmila's language-neutral IR and simulation engine

<p><a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-3c82f6" alt="License: MIT"></a> <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10-475569" alt=".NET 10"></a></p>

## What it is

The assembly `Interpreter.Core`: the intermediate representation every HDL front-end lowers its design to
(`Interpreter.Ir.*`: `IrDesign`, `IrSignal`, `IrProcess`, statements, expressions and values) and the delta-cycle engine that
runs it (`Interpreter.Engine.*`: `SimulationRunner`, `DeltaCycleEngine`, the executor, signal history and VCD output).

It references no front-end: no parser, no library compiler, no VHDL analyzer. The VHDL front-end lives in
[Interpreter](https://github.com/Kmila9s/Interpreter) (`Interpreter.Vhdl.*`, with synthesis); SystemVerilog comes in v3.3.4.
Errors share one contract defined here (`ISourcePosition`, `IRelocatable<T>`, `SourceException`): a front-end's errors derive
from `SourceException` and the engine reports them as errors of the design, as GHDL does.

The code moved here from Interpreter in v3.3.3 (N1) with its history; the namespaces did not change. Since v3.3.3 (N2) another
language can build IR and run it with the public API only (`IrBasicRuntime`, `IrExpr.Compile`, `IrAssign.Simple`, `IrWait`,
`IrLoop.For`, `IrCase.Of`, `IrRoutine`; see [docs/reference.md](docs/reference.md#building-ir-from-another-language-preliminary)).
That API is preliminary (`[Experimental("KMILA_IR_PRELIMINARY")]`) until the SystemVerilog front-end validates it in v3.3.4.
The VHDL front-end keeps its own implementations of the internal views (`InternalsVisibleTo("Interpreter")`).

## Build

Core has no dependencies of its own:

```bash
dotnet build Interpreter.Core.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0
```

The other repositories reference it as a sibling (`../Core/Interpreter.Core.csproj`): Parser, Interpreter and, through them,
the app. `Kmila/build.sh` clones every repository side by side.

## Reference

[docs/reference.md](docs/reference.md): namespaces, the rules the tests keep, the error contract and the consumers.

## License

MIT, see [LICENSE](LICENSE).
