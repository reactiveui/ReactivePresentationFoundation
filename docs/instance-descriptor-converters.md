# Instance descriptor conversion

The converters that WPF 11.0.0 lets convert to a `System.ComponentModel.Design.Serialization.InstanceDescriptor` do the same in RPF:
`GridLengthConverter`, `LengthConverter`, `FontSizeConverter`, `FigureLengthConverter`, `ThicknessConverter`, `CornerRadiusConverter`,
`DurationConverter`, `FontStyleConverter`, `FontWeightConverter`, `FontStretchConverter`, `ColorConverter`, `XmlLanguageConverter`,
`CultureInfoIetfLanguageTagConverter`, `VirtualizationCacheLengthConverter`, `DataGridLengthConverter`, `DynamicResourceExtensionConverter`,
`TemplateBindingExtensionConverter`, `PixelFormatConverter`, `TextDecorationCollectionConverter`, `StrokeCollectionConverter`,
`RepeatBehaviorConverter`, `KeyTimeConverter`, `KeySplineConverter`, `RequestCachePolicyConverter`, `ThemeModeConverter` and the ribbon
`RibbonControlLengthConverter`.

The converters of `Point`, `Size`, `Rect`, `Vector`, `Int32Rect`, `Matrix`, the 3D value types, the point, vector and double collections,
`Geometry`, `Transform`, `CacheMode`, `KeyGesture`, `MouseGesture`, `MouseAction` and the ribbon `StringCollection` convert to a
string only in WPF 11.0.0 (their source mentions an instance descriptor only in comments), and so they do in RPF.

Verified on Linux. Not verified on Windows or macOS.
