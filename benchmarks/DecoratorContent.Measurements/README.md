# DecoratorContent.Measurements

This measures the memory used by `Decorator` and `Border` when a child is added, replaced, measured and arranged.

## Run it

This console program targets `net10.0`. It takes a folder that holds a complete built RPF runtime, then a case name. Build the product projects first.

```sh
dotnet run --project benchmarks/DecoratorContent.Measurements -c Release -- /absolute/runtime-directory warm-owned-child-context
```

Case names are listed in `Source.cs`. Run each case in its own process. To compare two runtimes, build once and run that same DLL against each.

## What to look for

A regression is more bytes per operation, especially in child changes and cached layout that should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
