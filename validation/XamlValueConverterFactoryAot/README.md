# XAML converter activation helper

This fixture links the production registry source and supplies minimal stand-ins for the XAML descriptor contract to test
generated registration and construction in isolation. It does not exercise the actual System.Xaml assembly, its descriptor,
schema metadata, enum handling or full XAML parsing. See `../XamlValueConverterAot` for the source-project descriptor fixture
and its current Native AOT limitation.
