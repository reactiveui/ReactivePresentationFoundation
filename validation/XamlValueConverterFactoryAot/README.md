# XAML converter activation helper

This fixture links the production registry source and tests registered construction in isolation. It does not exercise
the System.Xaml assembly, feature-switch branch, descriptor caching, enum handling or full XAML parsing. See
`../XamlValueConverterAot` for the source-project descriptor fixture and its current Native AOT limitation.
