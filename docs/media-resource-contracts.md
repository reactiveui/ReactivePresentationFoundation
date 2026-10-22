# WPF media resource contracts

RPF supplies managed WPF media resource APIs in `System.Windows.Media`. Applications continue to use the RPF SDK and project settings migration; these additions require no application-specific replacement namespace.

## Transform markup

`TransformConverter` and `Converters.TransformValueSerializer` use the WPF conversion contract. `Transform` carries their discovery attributes. A `MatrixTransform` can serialize as scalar matrix text only when it can freeze. Other transforms format as their full object type names and cannot serialize as scalar markup. Parsing uses invariant numeric syntax; converter formatting honors the supplied culture, while value serialization uses en-US markup syntax.

Conversion contexts affect eligibility. A context containing an unrelated object is rejected by `CanConvertTo`; unsupported context-bound scalar conversion throws. Contextless object formatting does not imply a scalar roundtrip is available.

The contract is checked against the .NET 10 WPF reference assembly and the [official generated converter](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TransformConverter.cs). Focused coverage is in `TransformMarkupParityTests`.
