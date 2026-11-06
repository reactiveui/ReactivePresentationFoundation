# XAML converter activation

The fixture disables `RPF.XamlValueConverterReflectionFallbackEnabled` and tests exact-type registration through the
source-project System.Xaml assembly. Without that switch, normal WPF-compatible reflection remains enabled. Registered-only
consumers must call `RPF.XamlValueConverterRegistry.Register(typeof(Converter))` for each converter implementation; the
runtime registration generator does not currently discover these constructors.

The managed tests cover selected successful, missing, incompatible, throwing and enum converter paths. A strict Linux Native
AOT publish currently fails on the existing `XamlType.UnderlyingType` IL2073 diagnostic, so it does not establish end-to-end
Native AOT support. The separate source-linked `XamlValueConverterFactoryAot` fixture tests only the activation helper.
