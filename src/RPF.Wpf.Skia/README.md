# RPF.Wpf.Skia

CPU rendering, text measurement and hit testing for the RPF presentation visual tree.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use ReactiveUI.RPF.Sdk to compose this renderer with the portable presentation packages and Rust window host. Custom hosts can reference it explicitly when rendering RPF visuals.

Add `<PackageReference Include="RPF.Wpf.Skia" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

`SkiaVisualDocumentWriterFactory` writes visuals as the pages of a PDF document, with vector shapes and embedded fonts. RPF.Platform registers it in `ImageServices.VisualDocumentWriterFactory`, and printing uses it for printers that take no XPS, such as the printers of a CUPS server.

## Requirements and limits

Requires SkiaSharp native runtime assets. Linux font packages or configured `RPF_FONT_*_PATH` files may be needed. Native Windows WPF uses Microsoft's renderer unless `RPFBackend=Portable` is selected.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/rendering-options.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

