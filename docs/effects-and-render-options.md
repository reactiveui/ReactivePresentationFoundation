# Effects, rendering hints, guidelines and bitmap caching

The Skia renderer (`RPF.Wpf.Skia`) honours `UIElement.Effect`, the `RenderOptions` and `TextOptions` hints, guideline sets and `CacheMode`.

## Effects

Order of operations for one visual: offset, transform, guidelines, clip, opacity layer, effect layer, content and children, opacity mask, opacity.
The effect therefore applies to the whole subtree of the element before its opacity mask and opacity.

- `BlurEffect`: Gaussian blur with sigma `Radius / 3` (a `Radius` of 0 or less draws the content unchanged). `KernelType.Box` is a separable box blur whose half width is `Radius` device pixels.
- `DropShadowEffect`: the alpha of the content, blurred with sigma `BlurRadius / 3`, tinted with `Color` (its alpha times `Opacity`), offset by `ShadowDepth` along `Direction` (degrees counter-clockwise from +X), drawn under the content.
- `ShaderEffect` (any custom pixel shader): the content is rendered to a surface and the compiled Direct3D 9 pixel shader (ps_2_0, ps_2_x or ps_3_0) runs over it in the managed shader machine, see [shader-effects.md](shader-effects.md). A shader that is not valid, that requires hardware rendering or that is missing leaves the content unmodified. It does not throw.
- Effects are applied in the element's local space and then transformed, so a rotated element rotates its shadow.
- Hit testing and `VisualTreeHelper.GetDescendantBounds` are not inflated. `SkiaEffectPaints.GetRenderBounds` returns the inflated bounds with WPF's formula from `BlurEffect.GetRenderBounds` and `DropShadowEffect.GetRenderBounds`.
- Effect paints are cached per effect instance and rebuilt only when an effect property or the device scale (box blur only) changes.

## Rendering hints

Hints are inherited down the visual tree; an unspecified or automatic value uses the parent's.

- `RenderOptions.BitmapScalingMode`: `NearestNeighbor` samples nearest, `Linear`/`LowQuality` bilinear, `Fant`/`HighQuality` bilinear with mipmaps. Applies to images, video and drawing-image bitmaps.
- `RenderOptions.EdgeMode.Aliased` turns antialiasing off for fills, strokes and geometry clips.
- `TextOptions.TextRenderingMode`: `Aliased`, `Grayscale` and `ClearType` select the Skia font edging. `RenderOptions.ClearTypeHint.Enabled` selects sub-pixel edging when the mode is `Auto`.
- `TextOptions.TextHintingMode`: `Fixed` uses full hinting without sub-pixel positioning, `Animated` no hinting with sub-pixel positioning.
- `TextOptions.TextFormattingMode.Display` is not applied: it changes text measurement, and the RPF text pipeline has no integer-advance mode.
- `RenderOptions.CachingHint` and the cache invalidation thresholds only apply to tiled brushes and are not read.
- Hints are read from `UIElement` dependency properties. A bare `Visual` that sets a protected hint (other than `EdgeMode`, which is read through `VisualTreeHelper`) is not honoured because those getters are not public.

## Guidelines

`DrawingContext.PushGuidelineSet`, `DrawingGroup.GuidelineSet` and `Visual.XSnappingGuidelines`/`YSnappingGuidelines` are honoured when the device transform is a scale and translation.
Each guideline is moved to the nearest whole device pixel (halves round up) and the content between two guidelines is stretched to fit.
Content outside the first and last guideline is stretched like the adjacent segment instead of being shifted. A single guideline shifts the content.
More than two guidelines on an axis replay the content once per segment, clipped at whole pixel boundaries. Dynamic guideline pairs use the position and ignore the step.
Rotated or skewed transforms are not snapped.

## Bitmap cache

A visual with a `BitmapCache` is rasterized (with its effect and subtree) into a bitmap at `RenderAtScale` times the root device scale, and the bitmap is reused until `Visual.Invalidated` is raised for the visual or a descendant, or the scale changes.
The cache is drawn with the active scaling mode. `SnapsToDevicePixels` rounds the bitmap origin to a whole pixel. `EnableClearType = false` (the default) renders cached text with grayscale edging.
Subtrees that contain video, 3D viewports or visual brushes are never reused because they change without invalidating their owner.

## Verification

Verified on Linux with the Skia CPU backend. Not verified on Windows or macOS, against real WPF pixels, or with GPU backends.
The blur kernel, the drop shadow composition, the order of clip and effect and the snapping math follow WPF's documented behaviour; the milcore sources are not available.
Content outside a clip does not contribute to the blur near the clip edge because the clip is a canvas state while the effect layer renders.
`Border` with a non-uniform `CornerRadius` is not covered here; the renderer draws any path or rounded rectangle geometry it is given.
