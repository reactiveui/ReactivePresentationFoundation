# FrameworkInitializationMeasurements

This measures the memory and time of creating elements, adding and removing panel children, and running a cached layout. It exercises `FrameworkElement`, `ContentControl` and `StackPanel`.

## Run it

This console program targets `net10.0`. You must set `RpfSourceRoot` to the source checkout to build against. It takes one new output file.

```sh
dotnet run --project benchmarks/FrameworkInitializationMeasurements -c Release -p:RpfSourceRoot=/absolute/path/to/rpf -- /absolute/path/to/result.json
```

## What to look for

A regression is more bytes or ticks for the same step, or repeated cached measurements that start to call `MeasureOverride` again.

See [measure performance](../../docs/contribute/measure-performance.md).
