# XAML converter activation

The fixture disables `RPF.XamlValueConverterReflectionFallbackEnabled` and tests exact-type registration through the
source-project System.Xaml assembly. Without that switch, normal WPF-compatible reflection remains enabled. Registered-only
the runtime registration generator discovers direct `typeof` converter arguments in descriptor constructors and base
initializers when the switch is disabled at module initialization. Indirect or cast type expressions, unnameable types,
dynamically bound calls, runtime XAML and uses before that initializer may need `RPF.XamlValueConverterRegistry.Register(typeof(Converter))`
explicitly. Changing the switch after module initialization does not backfill generated registrations.

The managed tests cover selected successful, missing, incompatible, throwing and enum converter paths. A strict Linux Native
AOT publish currently fails on the existing `XamlType.UnderlyingType` IL2073 diagnostic, so it does not establish end-to-end
Native AOT support. The separate source-linked `XamlValueConverterFactoryAot` fixture tests only the activation helper.
