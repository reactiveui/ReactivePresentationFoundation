# RPF.System.Xaml

Portable XAML/component-connection contracts under the System.Xaml assembly identity.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use through `ReactiveUI.RPF.Sdk` and the presentation packages. Existing code can retain supported `System.Windows.Markup` contracts, including generated component connection infrastructure.

Add `<PackageReference Include="RPF.System.Xaml" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

This package is not Microsoft's full System.Xaml implementation. The first-party XML XAML compiler is delivered inside ReactiveUI.RPF.Sdk; compiled resource loading is handled separately by RPF.Baml.

Private-access type lookup uses assembly reflection by default for WPF compatibility. Trimming can remove types or members required by that lookup. For registered-only lookup, set the `RPF.XamlPrivateAccessReflectionFallbackEnabled` runtime host configuration option to `false` at publish time with `Trim="true"`, and register each exact private-access type using `RPF.XamlPrivateAccessTypeRegistry.Register`. Registration preserves type identity only; applications must separately preserve the private constructors, methods and properties they invoke. Registered-only lookup does not support forwarded types or noncanonical generic type names, and collectible types must remain alive while in use. This option alone does not establish full XAML writer Native AOT support.

XAML attribute type names also use reflection by default. Applications can instead set `RPF.XamlAttributeTypeNameReflectionFallbackEnabled` to `false` at publish time with `Trim="true"` and call `RPF.XamlAttributeTypeNameRegistry.Register` for every lookup before it occurs. The name is case-sensitive and must match the attribute string exactly. Type metadata uses its underlying type's assembly as the context; member metadata uses a null context. Register a null result for an intentionally unresolved name. Empty names resolve to null without registration; an unregistered nonempty name throws. Duplicate identical registrations are allowed; conflicting registrations throw. Registrations retain their context assemblies and result types for the life of the process. They do not preserve constructors or other members, and the framework's `ValueSerializerAttribute.ValueSerializerType` property can still perform its own lookup. This option alone does not establish full XAML or dialog Native AOT support.

## Consumer documentation

- [ValueSerializer base conversion contracts](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/guides/value-serializer-base-contracts.md)

- [TypeExtension resolution, caching and descriptors](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/type-extension.md)
- [StaticExtension fields, properties, enums and descriptors](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/static-extension.md)
- [NullExtension values and provider bypass](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/null-extension.md)
- [ArrayExtension items, typed results and callbacks](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/array-extension.md)
- [Namespace declarations and resolver services](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-namespaces.md)
- [Attachable member identifiers](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/attachable-member-identifier.md)
- [Attached-property services](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/attached-property-services.md)
- [XAML node types](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-node-type.md)
- [XAML object event arguments](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-object-event-args.md)
- [XAML exception family](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-exception-family.md)
- [XAML writer settings](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-writer-settings.md)
- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

