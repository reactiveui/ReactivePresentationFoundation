# ContentControlMarkup.Measurements

This measures the memory used when content is set on `ContentControl` and `UserControl`. It also covers adding children and text through `IAddChild`, which is how XAML markup adds content.

## Run it

This console program targets `net10.0`. It takes a folder that holds a complete built RPF runtime, then a case name. Build the product projects first.

```sh
dotnet run --project benchmarks/ContentControlMarkup.Measurements -c Release -- /absolute/runtime-directory content-object-set-clear
```

Case names are listed in `Source.cs`. To compare two runtimes, build once and run that same DLL against each, because `dotnet run` can rebuild it.

## What to look for

A regression is more bytes per operation, especially in a warmed set, clear or read that should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
