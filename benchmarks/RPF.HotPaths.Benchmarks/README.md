# RPF.HotPaths.Benchmarks

This measures work that happens on every frame, query or key press: scene rendering and layout, command requery, key gestures, typing in a `TextBox`, freezing brushes, glyph measurements and system size settings.

## Run it

```sh
dotnet run --project benchmarks/RPF.HotPaths.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <workload> <operations>`. Workloads include `render`, `relayout`, `animate`, `requery`, `menu-requery`, `key-gesture`, `typing`, `typing-new`, `freeze-solid`, `freeze-gradient`, `glyph-widths` and `glyph-run`.

## What to look for

A regression is more time or allocated bytes per operation. Unchanged frames are the most sensitive case.

See [measure performance](../../docs/contribute/measure-performance.md).
