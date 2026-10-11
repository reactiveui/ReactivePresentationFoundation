# RPF.Rendering.Skia

SkiaSharp CPU raster implementation for backend-neutral headless frames.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Reference this package with RPF.Rendering and use `SkiaFrameRenderer` for headless CPU rendering. Use RPF.Wpf.Skia when rendering the RPF presentation visual tree.

Add `<PackageReference Include="RPF.Rendering.Skia" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

SkiaSharp and its native runtime assets must support the target platform. Text/font availability and advanced drawing parity require application-level validation.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/rendering-options.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

