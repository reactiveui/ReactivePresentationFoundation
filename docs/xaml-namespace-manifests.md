# Registered XAML namespaces in trimmed and Native AOT apps

`XamlSchemaContext` finds the types of a XAML namespace in one of two ways, and `RPF.ReflectionFallbackEnabled` selects between them.

| Switch value | How the schema finds XAML namespaces and types |
| --- | --- |
| `true` (the default of an ordinary .NET app) | It scans the loaded assemblies: `XmlnsDefinition`, `XmlnsPrefix` and `XmlnsCompatibleWith` attributes, `Assembly.GetType` and `Assembly.GetTypes`. Nothing has to be registered. |
| `false` (set by the build assets for `PublishTrimmed` and `PublishAot`, and the default without dynamic code) | It reads only what assemblies registered with `RPF.XamlSchemaTypeRegistry`. It never scans an assembly. |

`RPF.XamlSchemaReflectionFallbackEnabled` is no longer read. `XamlSchemaTypeRegistry.ReflectionFallbackEnabled` is a feature guard on `RPF.ReflectionFallbackEnabled`, so the trimmer removes the scanning code when that switch is off.

## What an assembly registers

- `RegisterXmlnsAttributes(assembly, attributes)` records the `XmlnsDefinition`, `XmlnsPrefix` and `XmlnsCompatibleWith` declarations of an assembly. Schema lookup reads them in place of the assembly's custom attributes: the XML namespaces of `GetAllXamlNamespaces`, the CLR namespaces a XAML namespace maps to, `GetPreferredPrefix` and `TryGetCompatibleXamlNamespace`. A repeated call adds the declarations that are new.
- `RegisterNamespace(assembly, clrNamespace, types)` records the complete type manifest of one CLR namespace. A manifest lists every type the schema may meet there, including internal types, open generic definitions and forwarded types. The overload that takes a `Func<Type[]>` builds the manifest on the first lookup that needs it. A manifest cannot change after it is built; an explicit array replaces a callback that has not run yet.
- Generic types need the closed identity registered with `XamlSchemaTypeRegistration<T>.Register()`, as before.

The RPF registration generator does the first two for you. It runs in every project, and in an assembly that declares `XmlnsDefinition`, `XmlnsPrefix` or `XmlnsCompatibleWith` attributes it emits a module initializer that registers those declarations and a lazy manifest for each mapped CLR namespace. The manifest lists the types of the assembly, nested types and the types the assembly forwards. It leaves out types that generated code cannot name: private and protected nested types, types inside generic types, file-local types, types marked obsolete as an error or experimental, and forwarded types whose assembly is referenced only through an extern alias (the defining assembly lists them). A type that is left out cannot be named in XAML while reflection is off; register such a namespace by hand with `RegisterNamespace` if the application needs it. The manifests keep the listed types alive for the trimmer, as XAML that names a type by string requires.

An assembly that maps no XML namespace gets nothing generated. XAML that names `clr-namespace:Some.Ns;assembly=App` needs the application to register the manifest of `Some.Ns` itself with `RegisterNamespace`. The same holds for an assembly that is loaded from a path.

## What happens when something is not registered

While the switch is off:

- `GetXamlType(xmlns, name)` and `GetAllXamlTypes(xmlns)` throw `XamlSchemaException` that names the XAML namespace when no registered assembly maps it.
- A CLR namespace that is mapped but has no manifest throws `XamlSchemaException` that names the CLR namespace and the assembly.
- A generic type without a registered closed identity, or an array shape that was not registered, throws `InvalidOperationException` as before.
- `TryGetCompatibleXamlNamespace` returns `false` for an unmapped namespace and does not throw.
- The schema no longer loads assemblies by name. A `clr-namespace` URI resolves against the registered assemblies only.

With the switch on nothing changes: unmapped namespaces still give a `null` type.

Assemblies register when their module initializer runs. On CoreCLR a module initializes when its code is first used, so an assembly that nothing touched before the first schema lookup is not yet registered. In the `validation/XamlSchemaTypesAot` fixture, published with Native AOT for `linux-x64`, the generated module initializer registered a mapped XML namespace, its prefix and its manifest before the first schema lookup. That fixture covers schema lookup only and does not establish Native AOT support for XAML loading in an application.

## Reflection that remains

`XamlWriterAttributeRegistry`, which the XAML writer uses to read type attributes, follows the same switch: with `RPF.ReflectionFallbackEnabled` off it reads the attributes of the registered type description (`TypeDescriptor.RegisterType<T>()`) instead of calling `TypeDescriptor.GetAttributes`. `RPF.XamlWriterAttributeReflectionFallbackEnabled` can still turn the reflection path off while the general switch is on.

The feature guards for the general switch are one property: `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`. `RuntimeTypeRegistry`, `XamlSchemaTypeRegistry`, `XamlStaticMemberRegistry`, `XamlObjectWriter` and `XamlRegisteredConverter` delegate to it. The trim analyzer accepts no expression that reads a runtime switch as the body of a feature guard (a conditional, `&&`, `||` and `RuntimeFeature.IsDynamicCodeSupported` are all reported as `IL4000`; a delegation to another guard, a constant `false` and an auto-property initializer are accepted), and an auto-property would freeze the switch at its first read, which the many tests that toggle `AppContext.SetSwitch` cannot use. That single property therefore carries one `UnconditionalSuppressMessage` for `IL4000`, as the other feature guards of System.Xaml already did.

Verified on Linux. Not verified on Windows or macOS.
