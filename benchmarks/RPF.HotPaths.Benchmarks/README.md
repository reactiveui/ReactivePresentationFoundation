# RPF.HotPaths.Benchmarks

This measures work that happens on every frame, query or key press: scene rendering and layout, command requery, key gestures, typing in a `TextBox`, freezing brushes, glyph measurements and system size settings.

## Run it

```sh
dotnet run --project benchmarks/RPF.HotPaths.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <workload> <operations>`. Workloads include `render`, `relayout`, `animate`, `requery`, `menu-requery`, `key-gesture`, `typing`, `typing-new`, `freeze-solid`, `freeze-gradient`, `glyph-widths`, `glyph-run`, `system-frames` and `system-icons`.

## What to look for

A regression is more time or allocated bytes per operation. Unchanged frames are the most sensitive case.

## Desktop metric measurements

Windows x64 Release, in-process BenchmarkDotNet, six warmups and 16 measured iterations. Values are nanoseconds per pair of warmed property reads with 99.9% confidence intervals. The baseline is `73a5c4ce` with the same benchmark methods. The first implementation read each component separately. The combined implementation reads each frame under one lock.

| Workload | Runtime | Baseline | Separate reads | Combined reads |
|---|---|---:|---:|---:|
| Both frame thicknesses | .NET 10 | 1.568 ± 0.015 | 74.84 ± 2.21 | 27.73 ± 0.44 |
| Both frame thicknesses | .NET 11 | 1.358 ± 0.006 | 72.56 ± 0.39 | 28.83 ± 0.65 |
| Icon width and height | .NET 10 | 26.36 ± 0.11 | 27.59 ± 0.33 | 28.14 ± 0.48 |
| Icon width and height | .NET 11 | 27.42 ± 0.35 | 29.01 ± 0.17 | 29.41 ± 0.54 |

The original frame properties returned constants. Reading live settings costs more. Combining reads reduced the cost of the dynamic implementation on both runtimes. Icon reads were slower than the baseline. Their intervals overlap between the two dynamic implementations, so the effect of grouping frame reads on icon timing is inconclusive. These Windows measurements exclude Plasma file parsing and AppKit.

Separate EventPipe CPU traces of the initial dynamic frame workload sampled `SystemMetrics.TryGet` 16 times directly and 4,563 times inclusively on .NET 10, and 4,190 directly and 4,260 inclusively on .NET 11. With combined reads the two frame getters together had 12 direct and 1,933 inclusive samples on .NET 10 and 1,663 direct and 1,746 inclusive samples on .NET 11. Inlining affects attribution. The traces differ in duration, so use the timed runs to compare costs.

Separate GCVerbose traces sampled startup allocations including registry entries, delegates and type metadata. No sampled allocation was attributed to the warmed frame or icon getters in the baseline or either candidate. Sampling cannot establish zero allocations.
