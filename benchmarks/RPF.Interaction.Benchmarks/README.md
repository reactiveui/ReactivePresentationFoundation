# RPF.Interaction.Benchmarks

This measures input and layout work for `DispatcherTimer`, `RepeatButton`, `GridSplitter` and `PasswordBox` on the portable backend with Skia text measurement. Time is simulated, so no real timer waits.

## Run it

This is a plain console program that targets `net10.0`. It prints one CSV row for each workload.

```sh
dotnet run --project benchmarks/RPF.Interaction.Benchmarks -c Release -f net10.0
dotnet run --project benchmarks/RPF.Interaction.Benchmarks -c Release -f net10.0 -- --preflight
```

`--preflight` only checks that the workloads behave correctly.

## What to look for

A regression is more time or bytes per operation for the same control and workload.

See [measure performance](../../docs/contribute/measure-performance.md).
