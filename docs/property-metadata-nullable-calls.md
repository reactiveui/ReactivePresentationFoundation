# Metadata nullable-call compatibility

RPF's `PropertyMetadata` and `UIPropertyMetadata` expose WPF's nullable-oblivious canonical call boundaries. Ordinary WPF code that returns a known assigned default or callback can compile unchanged with nullable analysis and warnings-as-errors:

```csharp
public static object GetDefault()
    => new PropertyMetadata(17).DefaultValue;
```

The compatible boundary includes base and UI metadata constructors, the base default/callback properties and the protected `Merge` hook. `FrameworkPropertyMetadata` benefits through inheritance; its own compatible declarations remain intact.

A nullable-oblivious API does not guarantee that a default value or callback is present. Null defaults and absent callbacks retain their existing runtime behavior. The repair preserves registration, merging, sealing, coercion and animation-prohibition behavior. Authored private nullable annotations and body warnings remain enabled.

See the [portable caller](../validation/PropertyMetadataNullableCalls/README.md), [isolated validation receipt](validation/property-metadata-nullable-calls/README.md) and [current integration](validation/property-metadata-nullable-root/README.md). Dependency-property converter discovery and other separately tracked API differences are outside this repair.
