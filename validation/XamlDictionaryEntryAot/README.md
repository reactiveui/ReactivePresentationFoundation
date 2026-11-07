# Registered XAML dictionary-entry fallback

`XamlObjectReader` first asks the selected XAML schema for each dictionary entry's `Key` and `Value` members. If a member is absent, it falls back to public CLR property lookup on the schema's underlying entry type. Ordinary reflection remains enabled by default, including in trimmed applications, to preserve the existing WPF-compatible behavior.

For a trimmed or Native AOT application that needs this fallback, set `RPF.XamlDictionaryEntryReflectionFallbackEnabled` to `false` **at publish time** and register every exact underlying entry type that can reach the fallback:

```csharp
RPF.XamlDictionaryEntryRegistry.Register(typeof(KeyValuePair<string, int>));
```

For example, an application project can include:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlDictionaryEntryReflectionFallbackEnabled" Value="false" Trim="true" />
```

Registration preserves the type's public property metadata. It does not register dictionary types automatically, replace custom schema members or make the complete XAML reader Native AOT-compatible. A missing registration throws only when a fallback lookup is needed. Registering a type does not alter normal reflection mode.

The source-linked TUnit fixture in this directory verifies the registry's lookup and metadata preservation under strict Native AOT. The separate `XamlDictionaryEntryReaderTests` fixture exercises the real reader under managed execution. Neither fixture demonstrates end-to-end Native AOT support for the reader or folder dialog.
