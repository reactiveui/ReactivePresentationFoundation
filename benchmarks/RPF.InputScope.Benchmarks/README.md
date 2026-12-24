# RPF.InputScope.Benchmarks

This measures finding the type converter and attributes for `InputScope` and `InputScopeName`, which describe what kind of text a box expects.

## Run it

```sh
dotnet run --project benchmarks/RPF.InputScope.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Pass `--trace <mode>` to run a profiler loop (see `InputScopeTrace.cs`).

## What to look for

A regression is more time or allocated bytes per lookup.

See [measure performance](../../docs/contribute/measure-performance.md).
