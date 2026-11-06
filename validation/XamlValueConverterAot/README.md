# XAML converter activation

The fixture disables `RPF.XamlValueConverterReflectionFallbackEnabled` and tests exact-type registration through the
source-project System.Xaml assembly. Without that switch, normal WPF-compatible reflection remains enabled. The runtime
registration generator discovers direct `typeof` converter arguments in descriptor constructors and base
initializers when the switch is disabled at module initialization. Indirect or cast type expressions, unnameable types,
dynamically bound calls, runtime XAML and uses before that initializer may need `RPF.XamlValueConverterRegistry.Register(typeof(Converter))`
explicitly. Changing the switch after module initialization does not backfill generated registrations.

The managed tests cover selected successful, missing, incompatible, throwing and enum converter paths. A strict Linux Native
AOT publish currently fails on the existing `XamlType.UnderlyingType` IL2073 diagnostic, so it does not establish end-to-end
Native AOT support. The source-linked `XamlValueConverterFactoryAot` fixture tests generated registration with a stand-in
descriptor; `XamlValueConverterNarrowAot` tests a limited non-enum path in the real System.Xaml project.
