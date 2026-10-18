# RPF.PresentationCore

Portable visual, input, drawing and media contracts.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use through `RPF.Sdk` to compile visual-tree and input code in familiar `System.Windows` namespaces. Add a renderer and a platform host for an executable desktop application.

Add `<PackageReference Include="RPF.PresentationCore" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `PresentationCore.dll`. API presence does not establish complete WPF behavior. Rendering, operating-system windows and optional media/3D providers are separate components.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

## Resize event data

`System.Windows.AutoResizedEventArgs(Size size)` stores a copied `Size` and exposes it through the getter-only `Size` property. `AutoResizedEventHandler(object sender, AutoResizedEventArgs e)` supplies the companion delegate contract. These types do not produce window resize events. See the [resize and packaging event data guide](../../docs/guides/simple-event-carriers.md).

The [validation dossier](../../docs/validation/simple-event-carriers-2026-10-18/README.md) records passing managed tests, measured whole-class coverage, exact genuine REF/runtime metadata, genuine-REF typed calls on RPF and four-target builds. The separate official-runtime attempt failed during module initialization; no Windows event behavior is established.
