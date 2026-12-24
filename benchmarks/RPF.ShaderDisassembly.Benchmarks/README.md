# RPF.ShaderDisassembly.Benchmarks

This measures turning a compiled pixel shader into readable text with the internal shader disassembler in `RPF.PresentationCore`.

## Run it

```sh
dotnet run --project benchmarks/RPF.ShaderDisassembly.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Pass `--trace-shader` to run a profiler loop.

## What to look for

A regression is more time or allocated bytes per shader.

See [measure performance](../../docs/contribute/measure-performance.md).
