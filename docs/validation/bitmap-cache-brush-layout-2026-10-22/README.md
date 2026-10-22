# BitmapCacheBrush detached layout validation — 22 October 2026

BitmapCacheBrush now shares VisualBrush's internal one-shot detached layout
scheduler. A private owner type switch preserves request identity checks without
allocating an extra owner delegate. The canonical OnPropertyChanged override now
schedules real work, removing its redundant-override suppression. See
[behavior and limits](../../bitmap-cache-brush-layout.md).

The Linux net10.0 build passes with zero warnings/errors. All 82 selected tests
pass: BitmapCacheBrushLayoutTests 19, VisualBrushLayoutTests 10,
VisualBrushNativeRootTests 6, BitmapCacheBrushTests 5, BitmapCacheTests 6,
RetainedOnRenderTests 6, FrameworkElementLifecycleTests 12,
ContentLayoutDispatchTests 16 and FrameworkInitializationDirtyLayoutTests 2.
Build and test receipts accompany this file.

New cases exercise Normal-priority posting, deferred infinite measurement,
desired-size arrangement, successful ordinary-layout completion, failed layout,
target replacement/clearing, toggles, attachment, presentation connection,
reentrancy, clones, shutdown and aborted operations. Presentation connection
tests use the existing internal lifecycle seam; existing VisualBrush native-root
tests also exercise fake native hosts. No hardware/native compositor is certified.

The [declared-symbol audit](surface.json) reports zero missing/extra declarations
for BitmapCacheBrush and VisualBrush against Microsoft.WindowsDesktop.App.Ref
10.0.13. It uses the [existing C# auditor](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs)
and excludes most attributes, recursive annotations, physical assembly identity and
runtime equivalence. Public declarations and SDK/settings-only migration remain
unchanged. Raster cache rendering, internal wrapper visuals and complete WPF
layout-manager/platform parity remain open; frozen inventory totals are unchanged.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/BitmapCacheBrushLayoutTests/*'
```
