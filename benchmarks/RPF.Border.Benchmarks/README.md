# RPF.Border.Benchmarks

This measures recording the drawing of a `Border` with square and rounded corners. It also measures how a layout snapping setting passes from a parent panel to its children.

## Run it

```sh
dotnet run --project benchmarks/RPF.Border.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace` (border drawing) or `--trace-snapping` (snapping).

## What to look for

A regression is more time or allocated bytes per redraw, or a snapping cost that grows faster than the number of children.

See [measure performance](../../docs/contribute/measure-performance.md).
