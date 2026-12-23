<p align="right"><a href="README.md">English</a></p>

# Core — IR y motor de simulación de Kmila, neutrales al lenguaje

<p><a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-3c82f6" alt="Licencia: MIT"></a> <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10-475569" alt=".NET 10"></a></p>

## Qué es

El ensamblado `Interpreter.Core`: la representación intermedia a la que cada front-end de HDL baja su diseño
(`Interpreter.Ir.*`: `IrDesign`, `IrSignal`, `IrProcess`, sentencias, expresiones y valores) y el motor por ciclos delta que la
ejecuta (`Interpreter.Engine.*`: `SimulationRunner`, `DeltaCycleEngine`, el ejecutor, la historia de señales y la salida VCD).

No referencia ningún front-end: ni parser, ni compilador de bibliotecas, ni analizador de VHDL. El front-end de VHDL vive en
[Interpreter](https://github.com/Kmila9s/Interpreter) (`Interpreter.Vhdl.*`, con la síntesis); SystemVerilog llega en v3.3.4.
Los errores comparten un contrato definido aquí (`ISourcePosition`, `IRelocatable<T>`, `SourceException`): los errores de un
front-end heredan de `SourceException` y el motor los informa como errores del diseño, como GHDL.

El código pasó aquí desde Interpreter en v3.3.3 (N1), con su historia; los namespaces no cambiaron. Hasta que exista la API
pública de construcción (v3.3.3 N2, preliminar hasta que el front-end de SystemVerilog la valide), el front-end de VHDL usa
miembros internos (`InternalsVisibleTo("Interpreter")`).

## Compilar

Core no tiene dependencias propias:

```bash
dotnet build Interpreter.Core.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0
```

Los demás repositorios lo referencian como hermano (`../Core/Interpreter.Core.csproj`): Parser, Interpreter y, a través de
ellos, la app. `Kmila/build.sh` clona todos los repositorios lado a lado.

## Referencia

[docs/reference.md](docs/reference.md) (en inglés): namespaces, las reglas que guardan las pruebas, el contrato de errores y quién lo usa.

## Licencia

MIT, ver [LICENSE](LICENSE).
