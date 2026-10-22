# BitmapCacheBrush hidden roots — 22 October 2026

Hidden/collapsed target roots replay completed local drawings through the canonical
VisualTreeHelper.GetDrawing API, with ordinary children traversed once. Visible
roots keep immediate content playback. No hidden OnRender callbacks, new public
helpers, friend access or assembly identity changes are required. See
[behavior and supported commands](../../bitmap-cache-brush-hidden-root.md).

The Linux net10.0 build passes with zero warnings/errors. All 63 selected tests
pass: BitmapCacheBrushHiddenRootTests 5, BitmapCacheBrushRenderingTests 21,
BitmapCacheBrushLiveFrameTests 3, MediaVideoRenderingTests 10,
VisualBrushRenderingTests 10, VisualBrushLiveFrameTests 3,
ViewportRetirementRenderingTests 10 and ViewportEarlyRetirementRenderingTests 1.
Build and test receipts accompany this file. The final test-only rebuild corrects
the empty-output assertion to test alpha; RGB channels of zero-alpha output are
not a transparency contract. The seven unchanged product regression groups retain
their preceding successful receipts.

The new cases verify hidden and collapsed dirty roots retain old pixels, becoming
visible rebuilds once, never-recorded content stays transparent, root opacity/clip
do not suppress ordinary visible children, and unsupported-command failure unwinds
canvas/visual guards before recovery with the same source and renderer.

The drawing converter still rejects text and RPF embedded visual/viewport commands.
These failures are explicit; no unsupported hidden callback is invoked to replace
missing conversion. Persistent compositor caching, native device policies and
complete WPF/platform equivalence remain open. Product changes are C# and preserve
SDK/settings-only migration. Frozen inventory totals are unchanged.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/BitmapCacheBrushHiddenRootTests/*'
```
