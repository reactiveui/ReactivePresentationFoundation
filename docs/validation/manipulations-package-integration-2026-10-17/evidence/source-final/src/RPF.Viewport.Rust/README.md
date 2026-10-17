# RPF.Viewport.Rust

Optional persistent Rust wgpu provider for portable Viewport3D scenes.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

RPF.Sdk enables this provider for portable executable projects by default. Set `<RPFEnableViewport3D>false</RPFEnableViewport3D>` to omit it. Deploy matching native assets and use supported scene and camera APIs described in the viewport guide.

Add `<PackageReference Include="RPF.Viewport.Rust" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Requires a compatible graphics adapter/driver and target RID assets. Supported scene features are bounded; transparency sorting, arbitrary brushes and zero-copy Skia interoperation are outside the documented slice.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/native-viewport.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

