# RPF.WindowsBase.Facade

WindowsBase type-forwarding facade for existing WPF binary references.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use with `RPF.Wpf.Compatibility` when loading an unchanged precompiled WPF library on the portable backend. Source projects should normally resolve the complete graph through `RPF.Sdk`.

Add `<PackageReference Include="RPF.WindowsBase.Facade" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `WindowsBase.dll`, forwarding supported types to portable implementation assemblies. Matching assembly identity alone cannot make Windows interop or unsupported WPF APIs portable.

## Consumer documentation

- [ICollectionView interface forwarding](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-interface.md)
- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

