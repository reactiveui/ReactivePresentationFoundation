# Ribbon icon converter workload

`RibbonIconConverterBenchmarks` measures the reverse conversion of the Ribbon small icon converter. A two-way binding calls `ConvertBack`, which throws `NotImplementedException` as WPF does.

## Run it

```sh
dotnet run --project benchmarks/RPF.Bindings.Benchmarks -c Release -f net11.0 -- --filter "*RibbonIconConverter*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

The time is mostly the cost of throwing. A regression is more time or memory per failed call.

See [measure performance](../../docs/contribute/measure-performance.md).
