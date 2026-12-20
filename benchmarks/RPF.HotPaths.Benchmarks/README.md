# Framework hot-path benchmarks

These BenchmarkDotNet workloads cover framework paths that run on every frame, query or keystroke:

- `SceneBenchmarks`: a window-sized `AdornerDecorator` with 500 buttons, text blocks and stroked borders in a `WrapPanel`, and one adorner. `Render` lays out and renders an unchanged scene with `SkiaVisualRenderer`, `Relayout` changes the panel width first, and `AnimateBrush` changes the color of a brush shared by the borders, as an animation does on each frame.
- `CommandRequeryBenchmarks`: 200 buttons whose routed commands are bound on their panel. Each operation suggests a requery and pumps the dispatcher.
- `MenuRequeryBenchmarks`: 200 menu items whose routed commands are bound on their menu. Each operation suggests a requery and pumps the dispatcher, and no answer changes.
- `KeyGestureBenchmarks`: a border that binds 40 commands with Ctrl+F-key gestures. Each operation raises a key press that matches none of them.
- `TextBoxTypingBenchmarks`: types and erases one character in a 200-line `TextBox`, with layout and rendering after each key. `TypeAndErase` types the same character each time; `TypeNewAndErase` cycles through 320 characters, so the edited line has text that was not drawn in the frames before.
- `FreezeBenchmarks`: creates and freezes a solid and a gradient brush.
- `GlyphMetricsBenchmarks`: reads 100 advance widths through `GlyphTypeface.AdvanceWidths`, and converts a 100-character `Glyphs` element to a glyph run after a font size change.

Run each target in Release without a profiler, for example:

```bash
dotnet build benchmarks/RPF.HotPaths.Benchmarks -c Release
dotnet benchmarks/RPF.HotPaths.Benchmarks/bin/Release/net11.0/RPF.HotPaths.Benchmarks.dll --filter '*' --inProcess --warmupCount 5 --iterationCount 15
```

For EventPipe captures, run the built DLL with `--trace <workload> <operations>`. The workloads are `render`, `relayout`, `animate`, `requery`, `typing`, `typing-new`, `freeze-solid`, `freeze-gradient`, `glyph-widths`, `glyph-run`, `menu-requery` and `key-gesture`. Capture `gc-verbose` and sampled thread time separately from timing, keep the traces outside the repository, and separate the setup of the scene from the measured operations.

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

## Linux measurement, second pass, 2026-12-19

The baseline is the unchanged source at `a3cbe0ea`, built with the same benchmark files as the change. In-process runs used five warmups and 15 measured iterations on one Linux x64 host, with base and change run in turn in one session. Values are means ± BenchmarkDotNet error (99.9% confidence interval half-width); overlapping intervals are marked inconclusive.

| Benchmark | Runtime | Baseline | Changed |
| --- | --- | ---: | ---: |
| `RequeryMenu` (200 menu items) | .NET 10 | 832.0 ± 9.50 µs | 448.3 ± 4.38 µs |
| `RequeryMenu` (200 menu items) | .NET 11 | 808.9 ± 9.60 µs | 450.9 ± 4.28 µs |
| `PressUnmatchedKey` (40 commands) | .NET 10 | 1.091 ± 0.006 µs | 403.7 ± 3.10 ns |
| `PressUnmatchedKey` (40 commands) | .NET 11 | 1.034 ± 0.012 µs | 404.9 ± 0.55 ns |
| `ToGlyphRun` | .NET 10 | 12.94 ± 0.05 µs | 11.00 ± 0.06 µs |
| `ToGlyphRun` | .NET 11 | 12.91 ± 0.19 µs | 10.64 ± 0.14 µs |
| `Render` (500 controls) | .NET 10 | 3.895 ± 0.042 ms | 3.606 ± 0.030 ms |
| `Render` (500 controls) | .NET 11 | 3.971 ± 0.040 ms | 3.810 ± 0.034 ms |
| `Relayout` (500 controls) | .NET 10 | 32.71 ± 0.52 ms | 32.54 ± 0.15 ms (inconclusive) |
| `Relayout` (500 controls) | .NET 11 | 31.45 ± 0.44 ms | 32.32 ± 0.36 ms (see below) |
| `AnimateBrush` (500 controls) | .NET 10 | 4.835 ± 0.055 ms | 4.574 ± 0.059 ms |
| `AnimateBrush` (500 controls) | .NET 11 | 4.847 ± 0.034 ms | 4.768 ± 0.083 ms (inconclusive) |
| `TypeAndErase` | .NET 10 | 16.18 ± 0.18 ms | 16.50 ± 0.42 ms (inconclusive) |
| `TypeAndErase` | .NET 11 | 16.07 ± 0.16 ms | 15.93 ± 0.13 ms (inconclusive) |

The .NET 11 `Relayout` row was slower with intervals that barely miss each other, so `Relayout` and `AnimateBrush` were run again with 30 iterations, twice per runtime, base and change in turn. `Relayout`: .NET 10 31.72 ± 0.56 ms to 30.19 ± 0.25 ms and 31.69 ± 0.51 ms to 30.64 ± 0.43 ms; .NET 11 31.12 ± 0.48 ms to 30.82 ± 1.14 ms and 30.20 ± 0.28 ms to 30.42 ± 0.49 ms (both inconclusive). `AnimateBrush`: .NET 10 4.798 ± 0.042 ms to 4.392 ± 0.032 ms and 4.849 ± 0.035 ms to 4.384 ± 0.029 ms; .NET 11 4.757 ± 0.048 ms to 4.806 ± 0.206 ms (inconclusive) and 4.657 ± 0.045 ms to 4.330 ± 0.034 ms. The .NET 11 slowdown of the first run did not repeat; `Relayout` on .NET 11 is inconclusive.

The changes behind these numbers:

- `SkiaVisualRenderer` records each visual into a recorder it keeps for the next visual (`DrawingRecorder.Reset`), builds snapping plans into reused guideline plans, for snapped visuals and for pushed guideline sets, and draws solid fills and strokes with paints from a small per-renderer pool that it resets after each draw. It reads the dynamic-guideline marker of a guideline set without enumerating its local values once the marker is known.
- `MenuItem` recoerces `IsEnabled` only when the command's answer changes, as WPF does.
- `CommandManager` matches the gestures of bound commands in place instead of copying the bindings of the element and the gestures of each command per key press.
- `TextBlock` finds paragraph breaks and wrap candidates by text element length instead of a string per text element, and gives the ranges of one style a single copy of the host text options.
- The glyphs parser keeps parsed glyphs as values in a list sized for the remaining characters.

`gc-verbose` traces on .NET 10 sampled these allocation weights, including setup: 194 MB to 71 MB for 200 unchanged frames, 213 MB to 90 MB for 200 animation frames, 883 MB to 804 MB for 100 relayouts, 146 MB to 63 MB for 1,000 menu requeries, 44 MB to 4.5 MB for 20,000 unmatched key presses and 56 MB to 37 MB for 5,000 glyph conversions. The allocation regression tests measured 1,809 to 3.4 bytes per snapped box and frame, 500 bytes to under 160 bytes per menu item requery, 2,000 bytes to under 64 bytes per unmatched key press with 40 commands, 36 to 12 bytes per character of a text block relayout, and 93 to 46 bytes per converted glyph. An animation frame still re-renders every `Border` that uses the animated brush, because a brush sub-property change invalidates its render. A requery still allocates the routed event arguments of each query. Frames still allocate in text layout and drawing, and typing allocates mainly in text drawing. The scene is synthetic, sampled weights are not exact totals, and real WPF was not measured.

Verified on Linux. Not verified on Windows or macOS.

## Linux measurement, third pass, 2026-12-20

This pass removes the typing regression of `a3cbe0ea`, which drew single-style formatted text from formatter lines: a `TextBox` created formatted text for every visible line on every frame, so every line was formatted and its glyph runs built again on each keystroke. The baselines are `5499c793`, before that commit, and the unchanged source at `7ff2b0c6`, both built with the benchmark files of the change. In-process runs used five warmups and 15 measured iterations on one Linux x64 host, with the three builds run in turn in one session while other work ran on the host. Values are means ± BenchmarkDotNet error (99.9% confidence interval half-width); overlapping intervals are marked inconclusive. `TypeNewAndErase` did not exist at `5499c793`.

| Benchmark | Runtime | `5499c793` | `7ff2b0c6` | Changed |
| --- | --- | ---: | ---: | ---: |
| `TypeAndErase` | .NET 10 | 3.070 ± 0.040 ms | 16.25 ± 0.23 ms | 1.573 ± 0.019 ms |
| `TypeAndErase` | .NET 11 | 3.094 ± 0.056 ms | 16.78 ± 0.58 ms | 1.541 ± 0.018 ms |
| `TypeNewAndErase` | .NET 10 | | 16.86 ± 0.49 ms | 1.616 ± 0.012 ms |
| `TypeNewAndErase` | .NET 11 | | 16.73 ± 0.27 ms | 1.589 ± 0.022 ms |
| `Relayout` (500 controls) | .NET 10 | 26.54 ± 0.73 ms | 32.62 ± 1.17 ms | 7.537 ± 0.136 ms |
| `Relayout` (500 controls) | .NET 11 | 27.38 ± 0.72 ms | 30.79 ± 1.34 ms | 7.356 ± 0.188 ms |
| `AnimateBrush` (500 controls) | .NET 10 | 6.086 ± 0.120 ms | 4.561 ± 0.087 ms | 3.712 ± 0.064 ms |
| `AnimateBrush` (500 controls) | .NET 11 | 6.233 ± 0.156 ms | 4.334 ± 0.055 ms | 3.688 ± 0.068 ms |

The formatted text workloads of `RPF.TextLayout.Benchmarks` did not regress. From `7ff2b0c6` to the change on .NET 10: `ConstructMeasureAndDraw` 121,884 ± 2,085 ns to 121,443 ± 2,078 ns (long) and 8,878.5 ± 102.1 ns to 8,748.3 ± 154.0 ns (short); `ConstructDrawAndRender` 164,838 ± 2,373 ns to 164,393 ± 2,088 ns and 21,690 ± 436 ns to 21,920 ± 407 ns; `RenderAgain` 24,803 ± 172 ns to 25,201 ± 262 ns and 3,183.7 ± 35.4 ns to 3,242.5 ± 54.5 ns, all inconclusive; `DrawAgain` 106.7 ± 0.60 ns to 102.0 ± 0.66 ns and 106.6 ± 0.81 ns to 101.9 ± 0.56 ns, faster although the change does not touch the code it runs. On .NET 11: `ConstructMeasureAndDraw` 120,876 ± 1,993 ns to 120,612 ± 1,914 ns and 8,276.7 ± 76.4 ns to 8,375.5 ± 87.8 ns; `ConstructDrawAndRender` 162,064 ± 3,469 ns to 161,537 ± 3,056 ns and 21,397 ± 382 ns to 21,550 ± 430 ns; `RenderAgain` 25,223 ± 244 ns to 25,305 ± 290 ns and 3,187.4 ± 22.2 ns to 3,210.2 ± 44.5 ns; `DrawAgain` 88.08 ± 0.92 ns to 89.56 ± 1.21 ns and 88.75 ± 0.92 ns to 89.94 ± 0.54 ns, all inconclusive. The change does not touch the code these workloads run.

The changes behind these numbers:

- `TextBox` keeps the formatted text of the lines it drew in the last two frames, keyed by text, brush, flow direction and decorations, with each kept text tied to the origins it was drawn at, so unchanged lines are drawn from their kept glyph runs. The store belongs to the text style of the box, which is replaced when a font property, the measurer or the display scale changes, and holds at most 4,096 lines a frame. Text with mutable decorations is not kept.
- `TextBlock` keeps the lines of its last two layouts, keyed by its layout revision, the available width (any width when the text neither wraps nor aligns to the right or center), the measurer and the display scale, and measures and arranges an unchanged block again without formatting it. Trimmed text and inline elements are not kept.
- `Border` registers `Background` and `BorderBrush` with `SubPropertiesDoNotAffectRender`, and the brushes and the thickness clear its kept pen through property callbacks, as in WPF. `FrameworkElement` repaints such a property that changed in place without recording the element again, as WPF does, and the border no longer records itself again for a brush that changed in place unless the change switches it between line and geometry drawing. An animated brush is drawn in its current color from the recorded drawing.

`gc-verbose` traces on .NET 11 sampled these allocation weights, including setup: 160 MB at `5499c793`, 931 MB at `7ff2b0c6` and 48 MB changed for 200 typed and erased characters; 1,092 MB to 48 MB for 200 new characters; 200 MB, 413 MB and 60 MB for 50 relayouts; and 90 MB to 60 MB for 200 animation frames. At `7ff2b0c6`, typing allocated mostly under `FormattedText.GetDrawnCommands` (615 MB inclusive) and `BaselineGuidelines.Get` (367 MB) from `TextBoxTextStyle.Draw`, and relayout under `TextBlock.TryLayoutInlineContent` (266 MB) and `FormattedText.FormatLines` (143 MB). A trace of 2,000 typed and erased characters sampled 265 MB including setup, about 110 KB per character typed and erased in the 200-line box: most of it is the drawing commands of each frame of the text box (`DrawCommand` arrays grown by a new recorder, 68 MB sampled under `TextBox.DrawLineText` and `FormattedText.TryDrawLines`, and copied by `UIElement.CopyRecordedCommands`, 43 MB), the new text of the box (`TextBox.ReplaceSelection`, 25 MB) and the formatting of the edited line. The animation frames no longer record the borders again (`UIElement.CopyRecordedCommands`, `UIElement.RenderDrawing`, `DrawingRecorder.DrawRoundedRectangle` and `Border.OnRender`, together about 15 MB sampled). The allocation regression tests measured about 2.3 MB to about 40 KB per keystroke in a 100-line text box, and 57,760 bytes to 96 bytes per layout of an unchanged wrapped text block, the same as an empty border laid out alike. The scene is synthetic, sampled weights are not exact totals, and real WPF was not measured.

Verified on Linux. Not verified on Windows or macOS.
