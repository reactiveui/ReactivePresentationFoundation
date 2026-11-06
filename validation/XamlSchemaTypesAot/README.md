# XAML schema type identities

This fixture exercises protected schema type lookup in the real System.Xaml source project with
`RPF.XamlSchemaDynamicCodeFallbackEnabled` and `RPF.XamlSchemaReflectionFallbackEnabled` disabled. It registers the
fixture's namespace manifests and closed generic, vector, jagged and rectangular array identities. Tests cover missing
registrations, retry, cached descriptors, and ordered namespace mappings. A managed-only test covers a forwarded type.

The publish uses strict Native AOT and trimming warnings as errors. A complete namespace manifest must include every CLR
type and forwarded type that could match a name, including types that shadow later namespace mappings; an omitted entry is
treated as absent. Each searched namespace needs a manifest, including an explicitly empty one where appropriate. A
constructed generic or array shape missing from the registry throws an `InvalidOperationException`, which is an opt-in
limitation and can differ from WPF's generic constraint errors. This fixture does not establish Native AOT support for the
broader schema or a complete application.

On Fedora 45 WSL, the source-project fixture published with strict Linux Native AOT and passed its four selected native tests;
the runtime-loaded forwarding test was skipped. All five tests passed on Windows and Linux managed runtimes.

For a namespace containing only the `Sample<T>` type relevant to a lookup, an application can register its manifest and
constructed vector before resolving the name:

```csharp
XamlSchemaTypeRegistry.RegisterNamespace(typeof(Sample<>).Assembly, typeof(Sample<>).Namespace!, typeof(Sample<>));
XamlSchemaTypeRegistration<Sample<int>[]>.Register();
```

The vector registration also registers the intermediate `Sample<int>` identity. This example is complete only if no other
type or forwarder in that assembly namespace can affect the application's schema lookups.
