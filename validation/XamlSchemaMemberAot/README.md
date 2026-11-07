# Registered XAML schema member discovery

XAML schema member discovery enumerates constructors, properties, events and attachable methods using reflection. Ordinary reflection remains enabled by default.

Trimmed and Native AOT applications can opt into registered-only lookup at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlSchemaMemberReflectionFallbackEnabled" Value="false" Trim="true" />
```

Before enumerating members or positional constructors, register the exact CLR type:

```csharp
RPF.XamlSchemaMemberRegistry.Register(typeof(MyControl));
```

Registration preserves public and nonpublic constructors, properties, events and methods. The schema retains its original reflection flags, accessibility checks and member ordering. A missing registration throws when lookup is required. Registrations are manual, including runtime-selected or projected types; preserving this metadata can expose further trimming or Native AOT diagnostics in the preserved members. This switch is independent of the other XAML reflection switches.

The source-linked fixture checks registered metadata and missing registrations under strict Linux Native AOT. The integration fixture uses the real schema to discover properties, events, attachable members and constructor parameters; the fallback fixture checks ordinary reflection. These focused checks do not establish complete XAML or folder-dialog Native AOT support.

An incremental Fedora folder-dialog publish with this switch and the dependency-property field reflection switch disabled emitted 347 IL analysis-error lines and no longer reported the four schema member-enumeration diagnostics seen in the preceding 351-line incremental publish. Other diagnostics remain and no dialog executable was verified. Both runs used an overlaid source snapshot and retained managed build outputs.
