# RPF.Reactive

Observable dependency-property and dispatcher adapters for portable RPF and native Microsoft WPF.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Add this package to an RPF.Sdk application or library and import `RPF.Reactive`. `ObserveValue` emits the current effective dependency-property value followed by changes. Keep subscription disposal and UI access on the owning dispatcher.

Add `<PackageReference Include="RPF.Reactive" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Portable and Windows-specific assets cover .NET 8, 9, 10 and 11. The Windows assets use Microsoft WPF; portable assets use the RPF presentation engine. Select the asset matching the application's backend.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

