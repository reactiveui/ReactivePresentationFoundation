# RPF.Wpf.Compatibility

Isolated assembly loading for unchanged WPF binary references on portable RPF.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use the ReactiveUI.RPF.Sdk generated portable launcher, which selects the compatibility assembly-loading path before application construction. Rebuild available control-library source with ReactiveUI.RPF.Sdk where possible.

Add `<PackageReference Include="RPF.Wpf.Compatibility" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Only binaries whose APIs and compiled markup are supported can run. Microsoft assembly metadata compatibility does not provide Microsoft provenance, a private signature or Windows-specific native dependencies.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

