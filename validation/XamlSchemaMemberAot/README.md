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

Registration preserves public and nonpublic constructors, properties, events and methods. The schema retains its original reflection flags, accessibility checks and member ordering. A missing registration throws when lookup is required. The generator registers nameable types used by direct `GetXamlType(typeof(T))` calls, directly constructed or stable-local default-schema reader roots and their supported nested initializer owners, and directly constructed or stable-local reference roots assigned to writer settings. Its initializer runs only when this switch is disabled. Indirect lookups, runtime-selected or projected types, custom reader schemas and other graph values can require manual exact-type registration; a switch change after module initialization also requires explicit registration. Preserving this metadata can expose further trimming or Native AOT diagnostics in the preserved members. This switch is independent of the other XAML reflection switches.

The source-linked fixture checks generated and manual metadata registrations, constructor activation and filtering, and missing registrations under strict Linux Native AOT, using minimal reader, writer and schema contracts. The managed integration fixture uses the real schema, reader and writers, including constructor arguments, protected root members and positional XML arguments; the fallback fixture checks ordinary reflection. These focused checks do not establish complete XAML or folder-dialog Native AOT support.

An incremental Fedora folder-dialog publish with this switch and the dependency-property field reflection switch disabled emitted 347 IL analysis-error lines and no longer reported the four schema member-enumeration diagnostics seen in the preceding 351-line incremental publish. Other diagnostics remain and no dialog executable was verified. Both runs used an overlaid source snapshot and retained managed build outputs.

A later incremental publish with reader enumeration routed through this registry failed with 417 IL analysis-error lines and no diagnostics for the three reader enumeration methods. The overlaid sources and retained build outputs differ from the earlier run, so the totals are not directly comparable. No dialog executable was verified.

An incremental publish on that snapshot with constructor activation and writer lookups routed through the registry failed with 413 IL analysis-error lines; the four diagnostics in the invoker, authorized constructor binding and positional XML lookup were absent. Managed build outputs were retained and no dialog executable was verified.
