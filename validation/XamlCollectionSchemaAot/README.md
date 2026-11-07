# Registered XAML collection schema lookup

XAML schema collection classification discovers enumerators, interfaces and Add methods. Ordinary reflection remains enabled by default, preserving the existing WPF-compatible behavior.

Trimmed and Native AOT applications can opt into registered-only schema lookup at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlCollectionSchemaReflectionFallbackEnabled" Value="false" Trim="true" />
```

Register each exact collection type before schema discovery, and register closed generic collection interfaces separately when the schema selects their Add methods:

```csharp
RPF.XamlCollectionSchemaRegistry.Register(typeof(List<string>));
RPF.XamlCollectionSchemaRegistry.Register(typeof(ICollection<string>));
```

Registration preserves public and nonpublic methods and interfaces. A missing registration throws when that metadata is needed; arrays and existing built-in shortcuts retain their normal behavior. Registration is manual, including for runtime-selected types and custom schemas. The separate `XamlCollectionMethodRegistry` still handles the reader's read-only collection Add check; opting into both paths requires both registrations where applicable. Preserving methods may expose additional trimming or Native AOT diagnostics in those methods.

The source-linked fixture checks registered collection patterns, nonpublic methods, closed generic interfaces and missing registrations. The integration fixture exercises collection classification and invocation through the actual XAML schema; the fallback fixture checks the default reflection behavior. These checks do not establish complete XAML or folder-dialog Native AOT support.
