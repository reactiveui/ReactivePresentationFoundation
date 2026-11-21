# Registered XAML schema member discovery

XAML schema member discovery enumerates constructors, properties, events and attachable methods using reflection. The object reader also uses this registry for constructor-argument and protected-root property enumeration; the schema invoker and writers use it for constructor activation, authorized constructor lookup and positional-argument mapping. Ordinary reflection remains enabled by default.

Trimmed and Native AOT applications can opt into registered-only lookup at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlSchemaMemberReflectionFallbackEnabled" Value="false" Trim="true" />
```

Before enumerating members or positional constructors, register the exact CLR type:

```csharp
RPF.XamlSchemaMemberRegistry.Register(typeof(MyControl));
```

The object writer also uses this registry when resolving a factory method. Register the exact factory owner when registered-only schema-member lookup is enabled, including a separately named owner. Its parameterless lookup retains the original reflection overload; named candidates are filtered from preserved methods in reflection order before the existing CLR binder selects an overload. Default reflection remains unchanged. The source-linked Fedora 45 strict Native AOT fixture passed 13 cases, including factory visibility, overload order, inheritance, case matching and missing registration. The real managed writer passed parameterless and argument-bearing factory cases. A registered-only strict folder-dialog publish based on `7f630693` with this change overlaid still failed with 623 analysis-error lines, but did not report the two previous `GetFactoryMethod` diagnostics; the source and build state differ from earlier runs, so the counts are not a controlled comparison. Windows runtime and complete dialog Native AOT support remain unverified.

Registration preserves public and nonpublic constructors, properties, events and methods. The schema retains its original reflection flags, accessibility checks and member ordering. A missing registration throws when lookup is required. The generator registers nameable types used by direct `GetXamlType(typeof(T))` calls, directly constructed or stable-local default-schema reader roots and their supported nested initializer owners, and directly constructed or stable-local reference roots assigned to writer settings. Its initializer runs only when this switch is disabled. Indirect lookups, runtime-selected or projected types, custom reader schemas and other graph values can require manual exact-type registration; a switch change after module initialization also requires explicit registration. Preserving this metadata can expose further trimming or Native AOT diagnostics in the preserved members. This switch is independent of the other XAML reflection switches.

XAML assignment handlers declared through `XamlSetMarkupExtensionAttribute` or `XamlSetTypeConverterAttribute` require a separate registration for the exact queried CLR type:

```csharp
RPF.XamlSchemaMemberRegistry.RegisterHandlerType(typeof(MyControl));
```

This preserves all methods, including inherited nonpublic methods required by the CLR delegate binder, and can retain additional code. Register derived types separately when they are queried. The generator also registers exact schema types it discovers through its supported schema, reader and writer entry points, direct ``XamlType`` constructors and derived constructor or primary-constructor base calls when those types declare or inherit one of the two WPF handler attributes. Attribute identity is resolved through the paired runtime assembly. Generator tests cover forwarded attributes and conflicting same-name assemblies; runtime and Native AOT execution with forwarded attributes remain unverified. Constructor-only handler registrations do not preserve unrelated schema members. A custom attribute provider can supply handlers even on an unattributed type; those types, indirect or otherwise undiscovered types, and registrations needed before the generated module initializer runs still require explicit registration. Ordinary reflection-enabled lookup remains the default.
The Linux Native AOT fixture covers registered handler binding, inherited handlers, binder errors and missing-registration retries. Windows and Linux managed tests cover the real schema and the default reflection fallback.

The source-linked fixture checks generated and manual metadata registrations, constructor activation and filtering, and missing registrations under strict Linux Native AOT, using minimal reader, writer and schema contracts. The managed integration fixture uses the real schema, reader and writers, including constructor arguments, protected root members and positional XML arguments; the fallback fixture checks ordinary reflection. These focused checks do not establish complete XAML or folder-dialog Native AOT support.

An incremental Fedora folder-dialog publish with this switch and the dependency-property field reflection switch disabled emitted 347 IL analysis-error lines and no longer reported the four schema member-enumeration diagnostics seen in the preceding 351-line incremental publish. Other diagnostics remain and no dialog executable was verified. Both runs used an overlaid source snapshot and retained managed build outputs.

A later incremental publish with reader enumeration routed through this registry failed with 417 IL analysis-error lines and no diagnostics for the three reader enumeration methods. The overlaid sources and retained build outputs differ from the earlier run, so the totals are not directly comparable. No dialog executable was verified.

An incremental publish on that snapshot with constructor activation and writer lookups routed through the registry failed with 413 IL analysis-error lines; the four diagnostics in the invoker, authorized constructor binding and positional XML lookup were absent. Managed build outputs were retained and no dialog executable was verified.

A strict Fedora dialog publish using a clean `22e05b49a` baseline and an incremental rebuild with handler registration emitted 414 analysis-error lines in each run. With the default reflection fallback enabled, the two handler diagnostics moved to the guarded fallback calls. Neither run produced a dialog executable; the real XAML schema handler path has not been verified in a complete Native AOT application.
