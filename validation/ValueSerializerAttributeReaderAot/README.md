# Value serializer attribute reader Native AOT check

This source-linked TUnit fixture disables serializer reflection fallback and registers a current-attribute reader for `System.Type`. It checks changing results, replacement and reentrant removal without registering the type's full reflection surface. The callback is invoked outside the registry lock and is responsible for providing the provider and metadata behavior needed by its application. A small serializer shim exercises the production registry and source generator; it is not the full WPF serializer implementation.

The assembly-level `XamlValueSerializerReaderOnly` attribute opts an exact type out of broad serializer value-type registration generated for that assembly. The application must register a suitable reader or full value-type metadata before registered-only discovery. It does not suppress converter, schema, or registrations generated in other assemblies; ordinary reflection-enabled descriptor discovery remains available. In this fixture, removing the opt-in makes strict Native AOT fail on generated `System.Type` reflection requirements, while an unrelated value type remains automatically registered with the opt-in present.

The strict .NET 10 Native AOT publish and test passed on Fedora 45. Separately, the managed source-project serializer suite passed 18 cases, including the reader's interaction with serializer selection and the default descriptor path. A full source-project Native AOT publish on an earlier iteration failed with 74 emitted analysis-error lines, including existing generated schema registrations; this narrow fixture does not establish complete serializer or folder-dialog Native AOT support. Windows runtime and visual comparison remain unverified.

```sh
dotnet publish validation/ValueSerializerAttributeReaderAot/ValueSerializerAttributeReaderAot.csproj -c Release -r linux-x64
validation/ValueSerializerAttributeReaderAot/bin/Release/net10.0/linux-x64/publish/ValueSerializerAttributeReaderAot
```

For the negative control, publish with `-p:DefineConstants=RPF_TEST_NO_READER_MARKER`; the generated broad registration for `System.Type` is expected to produce Native AOT analysis errors.
