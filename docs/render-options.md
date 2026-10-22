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

`ProcessRenderMode` starts at `RenderMode.Default`, retains `Default` or `SoftwareOnly` across calls, and rejects other values with `InvalidEnumArgumentException` for parameter `value`. Its storage is process-wide and uses volatile access. This is a managed preference: the current renderer does not consume these settings to select a graphics backend or enforce scaling, antialiasing, ClearType, or caching behavior. The API makes no claim about GPU availability or actual software rendering.

The three general rendering getters carry the canonical `AttachedPropertyBrowsableForType(DependencyObject)` annotation. WPF annotates the three caching getters with `TileBrush`; RPF currently has no `TileBrush` type, so those browsing annotations are omitted. No placeholder brush type is introduced for these annotations.

`RenderOptionsTests` covers defaults and metadata, independent storage, clearing, valid enum members and invalid values, nonfinite thresholds, null targets, and process preference retention with restoration of global state.
