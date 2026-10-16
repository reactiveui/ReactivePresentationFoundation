# RPF.WindowsBase

Portable dependency properties, dispatcher services and foundational geometry.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use through `RPF.Sdk` for application code using `System.Windows.DependencyObject`, dependency properties and `System.Windows.Threading.Dispatcher`. Low-level integrations can reference this package explicitly.

Add `<PackageReference Include="RPF.WindowsBase" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `RPF.WindowsBase.dll`. It supplies a defined WPF-shaped subset; dispatcher ownership and property precedence must be validated for your application.

## Consumer documentation

- [Nonvisual binding and raw local expression behavior](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/nonvisual-one-time-bindings.md)
- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Sorting criteria and observable sort descriptions](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/sort-descriptions.md)
- [Group descriptions and notifications](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/group-descriptions.md)
- [ICollectionView interface and application-owned views](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-interface.md)
- [Sort collection notification and Empty validation](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/validation/sort-description-collection-correction/README.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

