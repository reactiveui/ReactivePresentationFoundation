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

The `SKPaint` and `SKShader` that wrap a kept tile are kept with the tile entry (`KeptPaint`) and are rebuilt only when the mapping, the brush opacity, the tile modes or the antialias hint change, so drawing an unchanged kept tile allocates nothing. Callers that only read the paint (fills, text, widened strokes, shader brushes) take it through `SkiaBrushPaintFactory.Acquire`, which returns a lease that disposes the paint only when it is owned; callers that change the paint (stroke styles, opacity masks) keep using `Create`, which returns an owned paint that shares the kept shader. A replaced paint is not disposed at once, because a draw on another thread may still use it; the native objects are released when the entry is collected. Tests: `DrawingBrushCachingHintTests`, `TileBrushCachingHintTests` and `KeptTilePaintAllocationTests`. Not traced with EventPipe `GcVerbose`.

Verified on Linux. Not verified on Windows or macOS.
