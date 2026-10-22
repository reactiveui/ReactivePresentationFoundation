# Text options

`System.Windows.Media.TextOptions` belongs to PresentationFramework, matching the .NET Windows Desktop 10.0.13 reference contract. Its three public static readonly dependency-property fields and six attached getter/setter methods store values on the supplied `DependencyObject`.

| Property | Default | Accepted values | Metadata |
| --- | --- | --- | --- |
| TextFormattingMode | Ideal | Ideal, Display | FrameworkPropertyMetadata: AffectsMeasure, AffectsRender, Inherits |
| TextRenderingMode | Auto | Auto, Aliased, Grayscale, ClearType | FrameworkPropertyMetadata: AffectsRender, Inherits |
| TextHintingMode | Auto | Auto, Fixed, Animated | UIPropertyMetadata; no inheritance or layout flags |

The formatting and rendering options use the existing dependency-property inheritance and framework invalidation mechanisms. Local values override inheritance; clearing a local value reveals the inherited value. Hinting is registered by the internal Core owner `MS.Internal.Media.TextOptionsInternal` and exposed through `AddOwner`, preserving the original property identity and metadata. It does not inherit.

All six methods throw `ArgumentNullException` for a null `element`. Undefined enum values fail dependency-property validation, including direct `SetValue` calls, without changing the stored value. Any dependency object supports local storage; no renderer integration is added here. In particular, accepting these properties does not promise different font shaping, glyph positioning, antialiasing, or animation hinting in existing rendering backends.

The tests cover defaults, metadata, accepted enum values, independent local storage, null guards, invalid values, inheritance, local precedence, and clearing.

Authority: local `artifacts/verification-packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll` and companion XML; official WPF [TextOptions.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Media/TextOptions.cs) and [TextOptionsInternal.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Media/TextOptionsInternal.cs), inspected through the GitHub connector.
