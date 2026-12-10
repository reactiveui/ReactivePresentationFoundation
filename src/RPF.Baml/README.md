# RPF.Baml

Loader for supported records in existing compiled WPF BAML resources.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use with the portable presentation and compatibility packages when an existing WPF assembly contains compiled markup. Prefer the ReactiveUI.RPF.Sdk XML XAML compiler when rebuilding application or control-library source.

Add `<PackageReference Include="RPF.Baml" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The loader implements a subset of the BAML protocol. Validate each precompiled control and resource set. Upstream known-ID tables retain Microsoft MIT attribution in the packaged `licenses/` directory.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

