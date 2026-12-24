# Core — reference

The assembly `Interpreter.Core` (repository Core, since v3.3.3 N1): the language-neutral intermediate representation (IR) and the
delta-cycle engine that runs it. Its history before v3.3.3 is the Interpreter's (`docs/reference.md` there, §10); the code moved
here with its commits and the namespaces did not change.

## Namespaces (folder = namespace)

```
Interpreter.Engine           Engine/            the neutral engine: SimulationRunner, DeltaCycleEngine, TimeQueue,
                                                SignalScheduler, SignalHistory, SignalAttributeHandler, SimulationContext
                                                (one run), ReportBus, ProgressReporter, RunSeed, VcdFormat, VcdWriter,
                                                SourceOrder
Interpreter.Engine.Execution Engine/Execution/  the one statement executor (Executor, frames, Flow, ProcessState) and the
                                                frame contract a front-end implements (IIrFrame)
Interpreter.Engine.Models    Engine/Models/     SimTime, SimulationConfig, SimulationEnd, RunMessage, LogicVector, and the
                                                platform's error contract (ISourcePosition, IRelocatable<T>, SourceException,
                                                SimulationRuntimeException, InternalRunException)
Interpreter.Ir.*             Ir/                the language-neutral design (IrDesign, IrExpr, IrStatement, IrValue, IrType
                                                with RecordLeaves, IrLogicSystem, IrTime, IrCodec, IrNames) and the contracts
                                                a front-end implements: IrRuntime (one per load: StartRun, DeclareDrivers,
                                                Elaboration, Names, Operators), IIrOperatorRules, IrCells (a design's objects), IrScope (opaque), IIrLineMap and
                                                the statement views (IIrAssignView, IIrWaveform, IIrWaitSensitivity,
                                                IIrProcedureCall, …)
```

## Rules the tests keep (repository Tests, `Unit/Kmila.Engine.Tests/Interpreter`)

- `CoreAssemblyTests`: `Interpreter.Core` references only the .NET runtime — no parser, library compiler, VHDL analyzer or app.
  A front-end references Core, never the other way round.
- `IrNeutralityTests`: no IR or engine type names a type of `Interpreter.Vhdl.*` or `Parser.*` (signatures, locals and every
  token of their method bodies); the list of exceptions is empty.
- `NamespaceLayoutTests`: Core holds only `Interpreter.Ir.*` and `Interpreter.Engine.*`, and Interpreter holds none of them (one
  implementation); the sources of `Engine/` and `Ir/` name no VHDL type either (`AllowedVhdlSourceLines` is empty).
- `IdentifierComparisonTests`: names are compared only through `IrNames` (case-sensitive or not, by language); the few literal
  comparisons left in `Ir/` are listed with their count.

## Language rules

What depends on the language reaches the readers outside its front-end (synthesis, the waveform writer, the app) through the
load or the design, never as a fixed rule in Core: how identifiers compare (`IrRuntime.Names`, an `IrNames`), how drivers
resolve and what an edge is (`IrDesign.Logic`, an `IrLogicSystem`), and since v3.3.3 N4 what operators do
(`IrRuntime.Operators`, an `IIrOperatorRules`: the width of a result as the operator alone determines it, and the integer
arithmetic constants fold with). `IrOps` keeps only what the IR itself knows (`IsComparison`). Integer constants are the IR's:
`IrConst.Integer(n)` builds one (32 bits), `IrCodec.TryInteger` reads the integer a value holds.

Logic states (v3.3.3 N5): `IrLogic.States` (`UX01ZWLH-`) is the canonical numbering every value packs, the same in every
language. Which of them a language uses (`IrLogicSystem.States`, with `IsState`/`IsVector` over them) and how its VCD spells them
(`IrLogicSystem.VcdChar`; by default `IrLogic.VcdChar`, each state as it is, upper case, like GHDL) are the language's: the VCD
writer reads them from `SignalHistory.Logic` (the engine sets it from `IrDesign.Logic`; a history filled by hand has none and
uses the canonical form) and synthesis from `SynthesisContext.Logic`.

## Errors

A front-end's errors of the design derive from `SourceException` (line, column, context, file and the reason without the
position); the engine reports them as `(error)` in GHDL's format (`RunMessage.Describe`), never as `(internal error)`.
`InternalRunException` is a failure of Kmila, not of the design. `IRelocatable<T>` lets an elaborated design place an error back
in the child's file.

## Consumers

Parser (the error contract) and Interpreter (the VHDL front-end and synthesis) reference `../Core/Interpreter.Core.csproj`;
the app, the bench, the practice validator and the tests reach it through them. Until the public construction API (v3.3.3 N2,
preliminary until the SystemVerilog front-end validates it in v3.3.4) the VHDL front-end and the engine tests use internal
members (`InternalsVisibleTo`).
