# RPF.SteadyFrame.Benchmarks

This measures frames of a window full of common controls that does not change, drawn with Skia: layout, render, a whole frame, and a pointer moving between two buttons. The allocation tests in `tests/RPF.Wpf.Skia.Tests` use the same scene.

## Run it

```sh
dotnet run --project benchmarks/RPF.SteadyFrame.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <layout|render|frame|hover> <count>`. It prints the bytes each operation allocated.

## What to look for

Layout, render and frame of an unchanged scene must allocate nothing. Any new bytes or more time per frame is a regression.

See [measure performance](../../docs/contribute/measure-performance.md).
