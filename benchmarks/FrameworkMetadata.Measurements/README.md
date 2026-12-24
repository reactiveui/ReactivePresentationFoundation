# FrameworkMetadata.Measurements

This measures the memory used to create and change `FrameworkPropertyMetadata`, which describes the default value and behavior of a dependency property.

## Run it

This console program targets `net10.0`. It takes a folder that holds a complete built RPF runtime, then a case name. Build the product projects first.

```sh
dotnet run --project benchmarks/FrameworkMetadata.Measurements -c Release -- /absolute/runtime-directory fresh-default
```

Case names are listed in `Source.cs`. To compare two runtimes, build once and run that same DLL against each.

## What to look for

A regression is more bytes for a new metadata object, or any bytes for a warmed flag or default value change.

See [measure performance](../../docs/contribute/measure-performance.md).
