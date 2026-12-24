# RPF.PropertySystem.Benchmarks

This measures writing one dependency property value: changed, unchanged, bound, inherited, cleared and coerced (limited to an allowed range).

## Run it

```sh
dotnet run --project benchmarks/RPF.PropertySystem.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <workload> <operations>`. The workloads are `set`, `callback`, `binding`, `inherited`, `clear`, `current`, `coerced` and `unchanged`.

## What to look for

A regression is more time per write, or new allocated bytes. A plain write of a boxed value should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
