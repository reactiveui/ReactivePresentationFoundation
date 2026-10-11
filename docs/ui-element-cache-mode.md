# UIElement cache policy

`UIElement.CacheMode` and `CacheModeProperty` match the pinned WPF 10.0.13
declarations. The property uses `UIPropertyMetadata`, defaults to null, and accepts
`CacheMode` values through either the CLR wrapper or dependency-property API.
See the [canonical source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs).

Assignment, clearing and mutable child settings request presentation without
discarding the element's retained OnRender stream or invalidating layout. Existing
dependency-property Freezable ownership delivers child changes and detaches old
settings; no extra event subscriptions are installed. Frozen settings can be shared.
Presentation XAML accepts both `CacheMode="BitmapCache"` and explicit
`Border.CacheMode` property elements.

This property supplies target-owned policy for BitmapCacheBrush playback when the
brush has no explicit BitmapCache. It does not yet establish a persistent raster cache
for ordinary element rendering. Native compositor resources, device loss, pixel
snapping and ClearType cache rasterization remain separate work. The declaration
comparison projects only the new CacheMode members of UIElement; it does not certify
the entire UIElement API or full WPF binary/platform parity.
