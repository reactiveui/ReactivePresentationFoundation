# RPF.DataGridAutomation.Benchmarks

This measures how a `DataGrid` row lists its child elements for UI Automation, which screen readers use. It also measures finding a row or cell by property. Cases use 2, 18 and 100 columns.

## Run it

```sh
dotnet run --project benchmarks/RPF.DataGridAutomation.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace` (list children), `--trace-first` (find the first cell) or `--trace-search` (search for a missing name).

## What to look for

A regression is more time or bytes per call, or a cost that grows with columns that are not on screen.

See [measure performance](../../docs/contribute/measure-performance.md).
