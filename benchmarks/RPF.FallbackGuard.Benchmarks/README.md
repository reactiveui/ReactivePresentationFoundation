# RPF.FallbackGuard.Benchmarks

This measures the checks that decide whether XAML code may fall back to reflection. It reads the registry switches, reads XAML schema members and parses a small object graph.

## Run it

```sh
dotnet run --project benchmarks/RPF.FallbackGuard.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time in `RegistryGates`, or any allocated bytes in it.

See [measure performance](../../docs/contribute/measure-performance.md).
