# Geometry integration — 21 October 2026

Host: Fedora 45 Linux x64. SDK: 11.0.100-rc.2.26504.105. Managed target: net10.0. This receipt covers the geometry expansion following the Pen/dash resource checkpoint, not complete WPF parity.

## Strict builds

Both commands passed with zero warnings and errors, with repository analyzers enabled:

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore -v:q
```

The final focused presentation runs passed 36 geometry tests, 8 PathFigure tests, 3 path-segment data tests and 16 retained ink tests (63 total). The portable Skia geometry cohort passed 11 raster tests. These are 74 focused tests, not a full suite or coverage measurement. Earlier diagnostic builds with analyzers temporarily disabled were used while integrating; the final builds above retain the normal strict policy.

Run the built test DLLs with `--treenode-filter '/*/*/*Geometry*/*'`, `--treenode-filter '/*/*/PathFigure*/*'`, `--treenode-filter '/*/*/PathSegmentDataTests/*'` and `--treenode-filter '/*/*/DrawingVisualInkTests/*'` as applicable. The final raster cohort uses the first filter on `RPF.Wpf.Skia.Tests.dll`.

`cargo check --manifest-path native/rpf-window/Cargo.toml --locked` also passed. This checks the existing Rust Linux window backend; this section adds managed C# geometry, not new native OS functionality. No macOS or Windows runtime execution was performed.

## Bounded declaration audit

The repository's `tools/WpfExtensibilityAudit` compared the final Debug net10.0 PresentationCore/WindowsBase/System.Xaml outputs against the 50 assemblies in Microsoft.WindowsDesktop.App.Ref 10.0.13. The retained JSONL files filter the result to 21 named geometry, Pen/dash, converter and serializer classes. All 21 class/interface shapes match; there are zero missing accessible declarations and zero method-contract mismatches within that cohort.

The one candidate-only declared method is `StreamGeometry.FreezeCore`, an override of the inherited Freezable slot needed to freeze its private path and reject freezing an open context. The audit does not establish field/property/event custom attributes, nested value-type metadata, binary provenance, package consumption or runtime behavior equivalence. Its complete three-assembly output contains existing unrelated debt and is not a whole-product pass.

Audited PresentationCore SHA256: `7ce5a64ebbeae0e5905e02a34187a93eafeefe529a642445f6bb5c0747555f98`.

Microsoft reference PresentationCore SHA256: `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`.

See [geometry compatibility](../../geometry-compatibility.md) for implementation limits, migration and prebuilt-library guidance. Curve subdivision, clipping quantization and stroke dash/cap details still require further WPF differential work; these checks are not a promise that every WPF application runs unchanged.
