# RenderOptions

`System.Windows.Media.RenderOptions` exposes the six canonical WPF attached dependency properties and `ProcessRenderMode`. The contract was checked against the pinned `Microsoft.WindowsDesktop.App.Ref` 10.0.13 PresentationCore XML and [WPF v10.0.13 source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/RenderOptions.cs).

| Attached property | Default | Validation |
| --- | --- | --- |
| EdgeMode | Unspecified | Defined enum values |
| BitmapScalingMode | Unspecified | Defined enum values, including aliases |
| ClearTypeHint | Auto | Defined enum values |
| CachingHint | Unspecified | Defined enum values |
| CacheInvalidationThresholdMinimum | 0.707 | All doubles |
| CacheInvalidationThresholdMaximum | 1.414 | All doubles |

All six use `UIPropertyMetadata` and real dependency-object storage, support `SetValue`, `GetValue`, and `ClearValue`, and reject null accessor targets with `ArgumentNullException`. The threshold values intentionally accept negative values, NaN, and infinities, and do not enforce ordering, matching the canonical registration. Enum validation also applies to direct dependency-property writes.

`ProcessRenderMode` starts at `RenderMode.Default`, retains `Default` or `SoftwareOnly` across calls, and rejects other values with `InvalidEnumArgumentException` for parameter `value`. Its storage is process-wide and uses volatile access. This is a managed preference: the current renderer does not consume these settings to select a graphics backend or enforce scaling, antialiasing or ClearType. The Skia renderer does consume the caching hint (see below). The API makes no claim about GPU availability or actual software rendering.

The three general rendering getters carry the canonical `AttachedPropertyBrowsableForType(DependencyObject)` annotation. The three caching getters carry the canonical `AttachedPropertyBrowsableForType(TileBrush)` annotation, covered by `RenderOptionsTileBrushMetadataTests`.

`RenderOptionsTests` covers defaults and metadata, independent storage, clearing, valid enum members and invalid values, nonfinite thresholds, null targets, and process preference retention with restoration of global state.

## Caching hint in the Skia renderer

`RenderOptions.CachingHint` set to `Cache` on a `DrawingBrush`, a raster `ImageBrush` or a `VisualBrush` keeps the painted tile of the brush between frames (`SkiaBrushPaintFactory` tile cache, one entry per brush, held weakly). A kept tile is used while the ratio of the tile size drawn now to the tile size painted lies between `CacheInvalidationThresholdMinimum` and `CacheInvalidationThresholdMaximum` (the ratio is checked on both axes), and while the brush content, stretch and alignment are unchanged; otherwise the tile is painted again and replaces the entry.

- `DrawingBrush`: the brush must be frozen, so the drawing cannot change.
- Raster `ImageBrush`: the bitmap must be frozen. The kept tile also avoids the decode of the bitmap.
- `VisualBrush`: the tile is repainted whenever the target visual or one of its descendants is invalidated (`Visual.Invalidated`, observed through a weak per-visual watch), so animated visuals stay correct while static ones are painted once. Vector `ImageBrush` sources are drawn as drawings and follow the `DrawingBrush` rule.
- Without the hint (`Unspecified`) or with `Unspecified` thresholds the tile is painted on every frame, as before.

The `SKPaint` and `SKShader` that wrap a kept tile are kept with the tile entry (`KeptPaint`) and are rebuilt only when the mapping, the brush opacity, the tile modes or the antialias hint change, so drawing an unchanged kept tile allocates nothing. Callers that only read the paint (fills, text, widened strokes, shader brushes) take it through `SkiaBrushPaintFactory.Acquire`, which returns a lease that disposes the paint only when it is owned; callers that change the paint (stroke styles, opacity masks) keep using `Create`, which returns an owned paint that shares the kept shader. A replaced paint is not disposed at once, because a draw on another thread may still use it; the native objects are released when the entry is collected. Tests: `DrawingBrushCachingHintTests`, `TileBrushCachingHintTests` and `KeptTilePaintAllocationTests`.

## Rechecking cached visual output, 23 December 2026

The first Windows allocation audit found that a VisualBrush reused the SKPaint yet recomputed the visual bounds for every acquisition. The live visual lookup now reuses the bounds stored when the tile was created. The source identity, invalidation version, mapping and thresholds must still match. A replacement visual with a different origin and the existing repaint-after-edit test cover invalidation. DrawingVisual also replays the captured command list by index to avoid allocating an interface enumerator per frame.

Windows x64 passed all 93 selected Skia tests. Fedora 45 x64 passed all 165 selected rendering and cache cases. The full draw and the individual lease regression tests use warmed-up per-thread counters. Repeating 2,500 batches of 200 measured acquisitions on Windows .NET 11 reduced VisualBrush allocation from 72,736,000 bytes to zero. The frozen drawing and bitmap remained at zero. All three retained their paint identity.

EventPipe GcVerbose originally attributed samples at FindKeptVisualTile to DrawingRecorder, DrawCommand arrays and command lists (53.83, 53.41 and 30.70 MB including repeated warmup). After the lookup change those samples disappeared. A separate trace of 200,000 complete renders still showed command enumerators, including 6.37 MB on .NET 11. After the indexed replay change no allocation ticks were attributed to RPF Skia frames on either runtime. Sampling alone cannot establish zero allocation. CPU sample counts at Skia frames (inclusive/self) were 674/315 before and 767/488 after on .NET 10 and 653/257 before and 430/289 after on .NET 11.

VisualBrushCacheBenchmarks measured the real raster renderer in Release on the same Windows x64 machine with default GC. The baseline used 0550ffc7 and the same benchmark code. Six warmups and 18 iterations ran without profilers. These are microseconds per render with 99.9% confidence interval half-widths.

| Runtime | Source rectangles | Before | Updated |
| --- | ---: | ---: | ---: |
| .NET 10 | 6 | 3.264 ± 0.1331 | 3.248 ± 0.2683 |
| .NET 10 | 16 | 6.075 ± 0.5993 | 4.968 ± 0.3623 |
| .NET 11 | 6 | 3.129 ± 0.0759 | 2.809 ± 0.1126 |
| .NET 11 | 16 | 5.470 ± 0.4885 | 4.624 ± 0.3890 |

The .NET 10 six-rectangle and .NET 11 sixteen-rectangle intervals overlap and are inconclusive. Other builds were active, limiting interpretation of the two separated intervals.

[Hosted verification](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/51218983391) passed 18 cache cases and 48 software rendering cases on Windows, Ubuntu and Intel macOS without skips. The integrated Windows and Fedora runs also passed 43 Presentation cases and 97 Media cases on each host, including the RenderOptions contracts and retained drawing tests.
