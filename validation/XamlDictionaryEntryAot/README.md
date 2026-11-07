# Registered XAML dictionary-entry fallback

`XamlObjectReader` first asks the selected XAML schema for each dictionary entry's `Key` and `Value` members. If a member is absent, it falls back to public CLR property lookup on the schema's underlying entry type. Ordinary reflection remains enabled by default, including in trimmed applications, to preserve the existing WPF-compatible behavior.

For a trimmed or Native AOT application that needs this fallback, set `RPF.XamlDictionaryEntryReflectionFallbackEnabled` to `false` **at publish time** and ensure that every exact underlying entry type that can reach the fallback is registered:

```csharp
RPF.XamlDictionaryEntryRegistry.Register(typeof(KeyValuePair<string, int>));
```

For example, an application project can include:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlDictionaryEntryReflectionFallbackEnabled" Value="false" Trim="true" />
```

The source generator registers the corresponding `KeyValuePair<TKey, TValue>` for a BCL `Dictionary<TKey, TValue>` passed to a `XamlObjectReader` constructor using the default schema, including the overload with reader settings. It recognizes direct constructions and stable local initializers or aliases when flow analysis finds no reassignment, capture, or by-reference escape. It also recognizes dictionaries directly assigned or added in chains of property and collection initializers within these reader roots, including existing collection members and target-typed constructions. The registration preserves the constructed dictionary's entry type even if a setter, add method, or later mutation replaces it; applications must register any other runtime entry types. Other indirect or runtime-selected roots, dictionary subclasses, nested dictionaries reached through other forms, and readers using a custom schema require explicit registration of the actual entry types. The generated initializer checks the switch during module initialization; applications changing it later must register their entry types themselves.

Registration preserves the type's public property metadata. It does not replace custom schema members or make the complete XAML reader Native AOT-compatible. A missing registration throws only when a fallback lookup is needed. Registering a type does not alter normal reflection mode.

The source-linked TUnit fixture in this directory verifies the registry's lookup and metadata preservation under strict Native AOT. `XamlDictionaryEntryGeneratorAot` isolates generated registration under strict Linux Native AOT with a small reader contract; its macOS x64 target has been cross-built but not run. `XamlDictionaryEntryGeneratorReader` exercises generated registration with the real reader under managed execution on Windows and Linux. These fixtures do not demonstrate end-to-end Native AOT support for the reader or folder dialog.
