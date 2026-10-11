# RPF.Native

Optional first-party geometry helpers, implemented in managed code.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

For a ReactiveUI.RPF.Sdk portable project, set `<RPFIncludeNativeGeometry>true</RPFIncludeNativeGeometry>` to include the geometry runtime, or explicitly reference this package when calling its native ABI. Most desktop applications do not need to enable it.

Add `<PackageReference Include="RPF.Native" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The package is plain managed code and runs wherever .NET runs. It carries no native assets.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

