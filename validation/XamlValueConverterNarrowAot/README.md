# Narrow XAML converter Native AOT fixture

This source-project fixture tests a directly named non-enum converter with registered-only activation and generator
discovery under strict Native AOT. It exercises the real System.Xaml descriptor, but does not create a XAML schema type,
test enum conversion, parse XAML or establish full System.Xaml Native AOT support. The broader
`../XamlValueConverterAot` fixture still reaches the separately unresolved public `XamlType.UnderlyingType` IL2073 issue.
