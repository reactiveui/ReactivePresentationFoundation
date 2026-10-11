# XAML converter activation

The fixture disables `RPF.XamlValueConverterReflectionFallbackEnabled` and tests exact-type registration through the
source-project System.Xaml assembly. Without that switch, normal WPF-compatible reflection remains enabled. The runtime
registration generator discovers direct `typeof` converter arguments in descriptor constructors and base
initializers when the switch is disabled at module initialization. Indirect or cast type expressions, unnameable types,
dynamically bound calls, runtime XAML and uses before that initializer may need `RPF.XamlValueConverterRegistry.Register(typeof(Converter))`
explicitly. Changing the switch after module initialization does not backfill generated registrations.

The seven selected successful, missing, incompatible, throwing, enum and reentrant lookup tests pass in a strict Linux Native
AOT publish. This does not establish Native AOT support for the broader schema or a complete application. The source-linked
`XamlValueConverterFactoryAot` fixture tests generated registration with a stand-in descriptor;
`XamlValueConverterNarrowAot` tests a limited non-enum path in the real System.Xaml project.
