# RPF.Platform

Managed lifecycle and input/frame bridge for the portable desktop window backends.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use ReactiveUI.RPF.Sdk for automatic portable startup and dependency selection. Select a concrete RID such as `linux-x64` when publishing; use `-p:RPFBackend=Portable` to exercise this host on Windows.

Add `<PackageReference Include="RPF.Platform" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Targets Windows, Linux and macOS. Cocoa is compiled only into macOS-specific framework assets; plain .NET assets throw on macOS. The macOS packaged route requires a workload and matching assets and has not been verified end to end. A working display session and host dependencies are required. Native dialogs, accessibility and other WPF interop features need individual validation.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/native-window-licensing.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.
