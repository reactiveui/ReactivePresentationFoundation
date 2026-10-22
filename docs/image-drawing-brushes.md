# ImageBrush and DrawingBrush

The managed `System.Windows.Media.ImageBrush` and `DrawingBrush` declarations follow the pinned `Microsoft.WindowsDesktop.App.Ref` **10.0.13** `PresentationCore` reference. Each sealed class has an empty constructor, a content constructor accepting null, a nullable content dependency property with a null default, typed `Clone` / `CloneCurrentValue` methods, and the protected `CreateInstanceCore` and `GetContentBounds(out Rect)` overrides. Tile mapping properties are inherited from `TileBrush`.

Content participates in the existing Freezable dependency-property lifecycle: freezing a brush freezes its children, and cloning a frozen brush produces an independent mutable content tree. Bounds are read from live children instead of cached.

`DrawingBrush.GetContentBounds` returns `Drawing.Bounds`, including its original coordinates, or `Rect.Empty` for null content. `ImageBrush.GetContentBounds` follows WPF's managed hook: a `DrawingImage` reports its drawing's bounds, including its origin; other image source types report `Rect.Empty`. This hook intentionally does not describe bitmap dimensions. A renderer consuming bitmap content must use `ImageSource.Width` and `Height` in device independent units, rather than pixel dimensions. No new public bounds helper is introduced.

These classes provide managed resource and bounds contracts. They do not implement WPF's native composition channels. Renderer behavior, including image decoding, tile mapping, drawing rasterization, and supported drawing node types, belongs to the rendering backend; the presence of these classes alone does not establish full rendering parity.

Skia now implements [bounded raster DrawingBrush playback](drawing-brush-rendering.md) for its supported drawing graphs, alongside [raster ImageBrush playback](image-brush-rendering.md).

`ContentBrushTests` checks null and empty content, nonzero drawing origins, live child changes, the bitmap bounds-hook distinction and source DPI dimensions, and independent typed clones of frozen content.

Sources:

- Local pinned reference: `/home/engineer/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll` and `PresentationCore.xml`.
- [WPF ImageBrush implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ImageBrush.cs).
- [WPF generated ImageBrush declarations](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/ImageBrush.cs).
- [WPF DrawingBrush implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingBrush.cs).
- [WPF generated DrawingBrush declarations](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/DrawingBrush.cs).
