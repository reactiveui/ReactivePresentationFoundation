# RPF.Menu.Measurements

This measures `Menu` construction, layout, checked state changes, header changes and opening nested popups. It also saves pictures of a shared sample window.

## Run it

This is a plain console program that targets `net10.0`. It takes one output folder.

```sh
dotnet run --project benchmarks/RPF.Menu.Measurements -c Release -f net10.0 -- /absolute/output-folder
```

The folder receives `measurement.json` and PNG images of the menus.

## What to look for

A regression is more bytes or ticks for the same workload. A cached layout should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
