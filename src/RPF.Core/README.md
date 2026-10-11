# RPF.Core

Portable reactive property storage used by RPF's dependency-property engine.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Reference this package when building integrations around `ReactiveProperty`, `ReactivePropertyChange` and `ReactivePropertyStore` in the `RPF.Core` namespace. Most application projects receive it through the presentation packages.

Add `<PackageReference Include="RPF.Core" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The core has no Skia or native-window dependency. Property storage does not supply a UI dispatcher or a complete WPF object model.

The library enables Native AOT and trimming compatibility analysis on .NET 10 and 11. Its source-generated TUnit suite can be published and executed as a native Linux executable. This applies to the core library; the portable WPF package graph has separate assembly-ownership and publishing requirements.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

