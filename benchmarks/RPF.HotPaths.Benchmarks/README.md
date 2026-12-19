# Framework hot-path benchmarks

These BenchmarkDotNet workloads cover framework paths that run on every frame, query or keystroke:

- `SceneBenchmarks`: a window-sized `AdornerDecorator` with 500 buttons, text blocks and stroked borders in a `WrapPanel`, and one adorner. `Render` lays out and renders an unchanged scene with `SkiaVisualRenderer`, `Relayout` changes the panel width first, and `AnimateBrush` changes the color of a brush shared by the borders, as an animation does on each frame.
- `CommandRequeryBenchmarks`: 200 buttons whose routed commands are bound on their panel. Each operation suggests a requery and pumps the dispatcher.
- `TextBoxTypingBenchmarks`: types and erases one character in a 200-line `TextBox`, with layout and rendering after each key.
- `FreezeBenchmarks`: creates and freezes a solid and a gradient brush.
- `GlyphMetricsBenchmarks`: reads 100 advance widths through `GlyphTypeface.AdvanceWidths`, and converts a 100-character `Glyphs` element to a glyph run after a font size change.

Run each target in Release without a profiler, for example:

```bash
dotnet build benchmarks/RPF.HotPaths.Benchmarks -c Release
dotnet benchmarks/RPF.HotPaths.Benchmarks/bin/Release/net11.0/RPF.HotPaths.Benchmarks.dll --filter '*' --inProcess --warmupCount 5 --iterationCount 15
```

For EventPipe captures, run the built DLL with `--trace <workload> <operations>`. The workloads are `render`, `relayout`, `animate`, `requery`, `typing`, `freeze-solid`, `freeze-gradient`, `glyph-widths` and `glyph-run`. Capture `gc-verbose` and sampled thread time separately from timing, keep the traces outside the repository, and separate the setup of the scene from the measured operations.

## Linux measurement, 2026-12-19

The baseline is the unchanged source; the benchmark assembly was the same for both sides. In-process runs used five warmups and 15 measured iterations on one Linux x64 host. Values are means ± BenchmarkDotNet error (99.9% confidence interval half-width).

| Benchmark | Runtime | Baseline | Changed |
| --- | --- | ---: | ---: |
| `Requery` (200 commands) | .NET 10 | 898.9 ± 6.80 µs | 355.6 ± 3.71 µs |
| `Requery` (200 commands) | .NET 11 | 882.6 ± 22.21 µs | 363.8 ± 10.07 µs |
| `FreezeSolidBrush` | .NET 10 | 200.7 ± 2.85 µs | 3.188 ± 0.045 µs |
| `FreezeSolidBrush` | .NET 11 | 197.2 ± 3.40 µs | 3.357 ± 0.073 µs |
| `FreezeGradientBrush` | .NET 10 | 906.7 ± 9.21 µs | 24.57 ± 0.31 µs |
| `FreezeGradientBrush` | .NET 11 | 880.1 ± 16.63 µs | 24.27 ± 0.52 µs |
| `ReadAdvanceWidths` | .NET 10 | 2.397 ± 0.021 µs | 1.111 ± 0.006 µs |
| `ReadAdvanceWidths` | .NET 11 | 2.269 ± 0.011 µs | 1.095 ± 0.006 µs |
| `ToGlyphRun` | .NET 10 | 16.13 ± 0.34 µs | 14.04 ± 0.14 µs |
| `ToGlyphRun` | .NET 11 | 15.44 ± 0.04 µs | 13.43 ± 0.08 µs |
| `Render` (500 controls) | .NET 10 | 6.980 ± 0.142 ms | 5.073 ± 0.034 ms |
| `Render` (500 controls) | .NET 11 | 6.730 ± 0.109 ms | 5.109 ± 0.109 ms |
| `Relayout` (500 controls) | .NET 10 | 31.00 ± 0.96 ms | 26.48 ± 0.33 ms |
| `Relayout` (500 controls) | .NET 11 | 29.03 ± 0.32 ms | 25.06 ± 0.23 ms |
| `AnimateBrush` (500 controls) | .NET 10 | 9.058 ± 0.051 ms | 6.061 ± 0.100 ms |
| `AnimateBrush` (500 controls) | .NET 11 | 8.914 ± 0.115 ms | 6.012 ± 0.044 ms |
| `TypeAndErase` | .NET 10 | 3.080 ± 0.077 ms | 3.095 ± 0.079 ms (inconclusive) |
| `TypeAndErase` | .NET 11 | 2.979 ± 0.051 ms | 3.026 ± 0.041 ms (inconclusive) |

The changes behind these numbers:

- `DependencyProperty.CaptureApplicableDefaults` caches the applicable properties and defaults of each type until a property is registered, an owner is added or metadata is overridden. It was 84% of the sampled time of the solid brush workload.
- `CommandManager` matches the command bindings of an element in place instead of copying every binding of every element on the route, and the requery notification reuses its delegate and a pooled handler array. `ButtonBase` recoerces `IsEnabled` only when the command's answer changes, as WPF does.
- `AdornerLayer` compares the adorned element's transform as a matrix and creates a `MatrixTransform` only when it changed.
- `SkiaVisualRenderer` builds a rectangle geometry for a stroke only when the pen needs widening, and enumerates `List<Visual>` children without boxing.
- `GlyphTypeface` reuses the accessor delegate of each metric view, while still returning a new view per read as WPF does, and the glyphs parser reads advances without a view.

`gc-verbose` traces on .NET 10 sampled these allocation weights, including setup: 4.31 GB to 72 MB for 3,000 requeries, 806 MB to 215 MB for 200 animation frames, 485 MB to 196 MB for 200 unchanged frames, 1.23 GB to 727 MB for 200 relayouts, 350 MB to 207 MB for 20,000 glyph conversions, and 197 MB to 69 MB for two million advance width reads. Each advance width read through the property still allocates its new 32-byte view, as in WPF. A requery still allocates the routed event arguments of each query, about 80 bytes per command. Frames still allocate in text layout and drawing, per-visual drawing recorders, `SKPaint` objects and guideline segments; typing allocates mainly in text drawing. The scene is synthetic, sampled weights are not exact totals, and real WPF was not measured.

Verified on Linux. Not verified on Windows or macOS.
