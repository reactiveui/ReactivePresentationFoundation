# XAML schema type identities

This fixture exercises protected schema type lookup in the real System.Xaml source project with
`RPF.XamlSchemaDynamicCodeFallbackEnabled` and `RPF.XamlSchemaReflectionFallbackEnabled` disabled. It registers the
fixture's namespace manifests and closed generic, vector, jagged and rectangular array identities. Tests cover nongeneric
arrays, nested generic arguments, missing registrations, retry, cached descriptors, and ordered namespace mappings.
Managed-only tests cover a forwarded type, rank-one non-vector arrays, and both mixed switch configurations. Tests verify
that direct `GetXamlType(typeof(...))` calls and `XamlType` constructors trigger generated registration before they execute.

The publish uses strict Native AOT and trimming warnings as errors. A complete namespace manifest must include every CLR
type and forwarded type that could match a name, including types that shadow later namespace mappings; an omitted entry is
treated as absent. Each searched namespace needs a manifest, including an explicitly empty one where appropriate. A
constructed generic or array shape missing from the registry throws an `InvalidOperationException`, which is an opt-in
limitation and can differ from WPF's generic constraint errors. This fixture does not establish Native AOT support for the
broader schema or a complete application.

The eleven source-project tests pass on Windows and Linux managed runtimes. The strict Linux Native AOT fixture passes eight;
runtime-loaded forwarding and the two runtime switch-change tests are skipped in that configuration.

For a namespace containing only the `Sample<T>` type relevant to a lookup, an application can register its manifest and
constructed vector before resolving the name:

```csharp
XamlSchemaTypeRegistry.RegisterNamespace(typeof(Sample<>).Assembly, typeof(Sample<>).Namespace!, typeof(Sample<>));
XamlSchemaTypeRegistration<Sample<int>[]>.Register();
```

The vector registration also registers the intermediate `Sample<int>` identity and any nested constructed generic arguments.
This example is complete only if no other type or forwarder in that assembly namespace can affect the application's schema
lookups.

The generator can register constructed generic and array types directly named in calls to the framework
`XamlSchemaContext.GetXamlType(Type)` overload and in the Type-based `XamlType` constructors and direct base initializers.
It also recognizes parentheses and identity casts to the actual `System.Type`; generator tests cover those expressions,
while this Native AOT fixture exercises the emitted registration through uncast `typeof` calls.
It runs the generated registrations only when dynamic fallback is disabled at module initialization; changing the switch
later does not backfill them. Indirect values, types found only in runtime XAML, and use before initialization still
require explicit registration. The generator does not create namespace manifests.

`XamlSchemaTypeRegistry.Register(Type)` can register an already available rank-one non-vector array identity. Obtaining such
an identity through `Type.MakeArrayType(1)` requires dynamic code and is not established as Native AOT-safe by this fixture.
