# ContentControlLogical.Measurements

These four console programs measure memory and behavior around `ContentControl` and `UserControl` content. `Ordinary` covers dependency property reads and writes, `Lifetime` covers release of old content, `FirstUse` covers the first content write, and `Context` covers an inherited `DataContext`.

## Run it

Each program targets `net10.0`. It takes a folder that holds a complete built RPF runtime, then a case name. Build the product projects first.

```sh
dotnet run --project benchmarks/ContentControlLogical.Measurements/Ordinary -c Release -- /absolute/runtime-directory do-set-clear
```

Case names are listed in each `Source.cs`. Set `-p:ReferenceDirectory=/absolute/runtime-directory` to compile against a chosen runtime. To compare two runtimes, build once and run that same DLL against each.

## What to look for

A regression is more bytes per operation, especially in a warmed case that should allocate nothing. A failed coherence or release check is a bug.

See [measure performance](../../docs/contribute/measure-performance.md).
