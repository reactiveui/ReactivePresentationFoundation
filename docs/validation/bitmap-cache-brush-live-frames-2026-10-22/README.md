# BitmapCacheBrush live-frame validation — 22 October 2026

Five new C# cases exercise the existing renderer's cache-specific viewport/video
path: three viewport pixel/lifetime/reentrancy/failure cases and two native video
cases for direct commands and nested DrawingImage content. They use real supplied
native-buffer pixels, alpha, independently counted leases and allocation cleanup.
See [behavior and limits](../../bitmap-cache-brush-live-frames.md).

The Linux net10.0 build passes with zero warnings/errors. All 27 selected tests
pass: BitmapCacheBrushLiveFrameTests 3, MediaVideoRenderingTests 10,
ViewportRetirementRenderingTests 10, ViewportEarlyRetirementRenderingTests 1 and
VisualBrushLiveFrameTests 3. Receipts accompany this file. Tests verify fresh leases
for successive snapshots, lease return before paint completes, player closure,
outer-root omission/reacquisition, newer reentrant generations and recovery after
throwing snapshots.

No production API or assembly identity changes are required by this section.
Native GPU/decoder/compositor and macOS operation are not certified by fixture
buffers. SDK/settings-only migration and historical inventory totals are unchanged;
complete WPF parity remains open.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/BitmapCacheBrushLiveFrameTests/*'
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/MediaVideoRenderingTests/*'
```
