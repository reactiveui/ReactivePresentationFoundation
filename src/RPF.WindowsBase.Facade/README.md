# RPF.WindowsBase.Facade

WindowsBase facade with direct collection-view contract definitions and legacy type forwarders for existing WPF binary references.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use with `RPF.Wpf.Compatibility` when loading an unchanged precompiled WPF library on the portable backend. Source projects should normally resolve the complete graph through `RPF.Sdk`.

Add `<PackageReference Include="RPF.WindowsBase.Facade" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `WindowsBase.dll`. It directly defines `IEditableCollectionView`, `NewItemPlaceholderPosition`, `IEditableCollectionViewAddNewItem`, and `ICollectionViewFactory`; existing forwarders continue to target portable implementation assemblies. These direct definitions do not resolve all existing forwarded-type ownership differences or supply a collection-view engine. Matching assembly identity alone cannot make Windows interop or unsupported WPF APIs portable.

## Consumer documentation

- [ICollectionView interface forwarding](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-interface.md)
- [Editable collection-view and placeholder contracts](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/editable-collection-view.md)
- [Adding caller-supplied items contract](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/editable-collection-view-add-new-item.md)
- [Collection-view factory contract and ownership limits](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-factory.md)
- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

