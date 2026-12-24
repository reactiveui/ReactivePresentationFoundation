# Media3DMathBenchmarks

This measures the 3D math types in `System.Windows.Media.Media3D`: point and vector transforms, array transforms, matrix composition, quaternion interpolation and matrix inversion.

## Run it

This is a plain console program that targets `net10.0`. It takes no arguments.

```sh
dotnet run --project benchmarks/Media3DMathBenchmarks -c Release
```

It checks the math first, then prints one row for each repeat of each workload.

## What to look for

A regression is more time per iteration or any allocated bytes, because these math operations must not allocate.

See [measure performance](../../docs/contribute/measure-performance.md).
