# RPF.Rendering

Backend-neutral frame-rendering contracts.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Reference this package to implement `IFrameRenderer` with `FrameColor` and `FrameRectangle`, or to consume a renderer without depending directly on SkiaSharp. Use RPF.Rendering.Skia for the supplied headless CPU implementation.

Add `<PackageReference Include="RPF.Rendering" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

This package supplies contracts rather than a window host or full presentation visual-tree renderer. No GPU or complete WPF rendering behavior is implied.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/rendering-options.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

