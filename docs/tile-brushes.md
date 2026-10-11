# Tile brushes

`System.Windows.Media.TileBrush` supplies the abstract WPF tile-brush contract. Its protected constructor and `GetContentBounds(out Rect contentBounds)` extension point allow derived brushes to describe their content without introducing renderer dependencies.

The eight dependency properties use the WPF defaults:

| Property | Default |
| --- | --- |
| `ViewportUnits`, `ViewboxUnits` | `BrushMappingMode.RelativeToBoundingBox` |
| `Viewport`, `Viewbox` | `Rect(0, 0, 1, 1)` |
| `Stretch` | `Stretch.Fill` |
| `TileMode` | `TileMode.None` |
| `AlignmentX`, `AlignmentY` | `Center` |

Enum properties reject undefined values through dependency-property validation, including direct `SetValue` calls. Rectangle properties have no additional validator, matching WPF. All values use the existing dependency-property and `Freezable` implementation, including change notifications, resource inheritance contexts, dynamic resources, freezing, and deep copies of inherited transforms. `Clone()` and `CloneCurrentValue()` return `TileBrush`; concrete instance creation remains the derived brush's responsibility through `CreateInstanceCore()`.

This change establishes resource and extension contracts. It does not implement tile sampling, layout mapping, or renderer integration.

Contract evidence: Microsoft.WindowsDesktop.App.Ref **10.0.13**, `ref/net10.0/PresentationCore.xml`, and the official WPF [TileBrush implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/TileBrush.cs) and [generated dependency-property declarations](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TileBrush.cs). `TileBrushTests` exercises a derived probe, defaults, validation, arbitrary rectangles, notifications, typed copies, transform ownership, freezing, and dynamic resources.
