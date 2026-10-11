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

Registration preserves public and nonpublic methods and interfaces. A missing registration throws when that metadata is needed; arrays and existing built-in shortcuts retain their normal behavior. For directly constructed default-schema reader roots, stable locals and supported nested initializer owners, the generator registers the exact owner types, their statically declared named property types and their closed generic collection and dictionary interfaces. It registers ordinary property types too because schema classification can examine non-collections. The generated initializer runs only when the schema reflection fallback is disabled. Runtime-selected types, custom schemas, unsupported roots, array property types and types discovered through other paths can require manual registration; changing the switch after module initialization also requires explicit registration. The separate `XamlCollectionMethodRegistry` still handles the reader's read-only collection Add check; opting into both paths requires both registrations where applicable. Preserving methods may expose additional trimming or Native AOT diagnostics in those methods.

The presentation XAML writer also uses this registry to discover a dictionary's generic key type. With fallback disabled, register the exact runtime dictionary type before writing it; an unregistered type reports the registry error. Forty-five non-explicit managed writer cases pass on Fedora 45, including generic and non-generic dictionaries in both modes. The writer path has not been verified in a Native AOT executable or on Windows.

The source-linked fixture checks generated and manually registered types, collection patterns, nonpublic methods, closed generic interfaces and missing registrations. The integration fixture exercises collection classification and invocation through the actual XAML schema; the fallback fixture checks the default reflection behavior. These checks do not establish complete XAML or folder-dialog Native AOT support.
