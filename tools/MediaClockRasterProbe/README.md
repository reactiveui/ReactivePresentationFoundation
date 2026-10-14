# Real MediaClock Skia raster probe

This C# .NET 10 CLI validates genuine MediaTimeline.CreateClock/MediaElement.Clock, an explicitly registered RustMediaProvider, real FFmpeg-decoded leases and the public SkiaVisualRenderer drawing tree. It substitutes no frame/provider/time/resolver and injects no private state. The [actual Linux receipt](../../docs/validation/media-clock-binding/README.md) records strict compilation and six successful headless CPU phases with exact pixel checks and real PNGs.

Supply a complete compatible clock-enabled runtime directory containing RPF.Core, RPF.WindowsBase, PresentationCore, PresentationFramework, System.Xaml, RPF.Media.Rust, RPF.Wpf.Skia, SkiaSharp and their dependencies, the genuine platform Skia runtime asset and selected production media native module. The project directly references/copies these explicit assets without rebuilding production projects or adding automatic SDK native dependencies. Its standalone SDK imports retain Recommended analysis and warnings-as-errors. No binary is shipped by this source project.

Generate the independent one-frame, one-second, 64×16 FFV1 color input:

```sh
dotnet run --project tools/NativeMediaProbe -c Release -- \
  fixtures /absolute/new-fixtures --kind correctness --ffmpeg /usr/bin/ffmpeg
```

Then use the actual deployed native module, generated rgba.mkv and a new output directory:

```sh
dotnet run --project tools/MediaClockRasterProbe -c Release \
  -p:RPFClockRuntimeDirectory=/absolute/compatible-clock-runtime -- \
  /absolute/selected/librpf_media.so /absolute/new-fixtures/rgba.mkv \
  /absolute/new-raster-receipt
```

The selected module must hash-match the platform-named native asset beside the copied adapter; the production resolver owns loading. Deploy actual compatible FFmpeg/audio libraries. Use a fresh process and output, not a mixed Core/clock runtime. A silent video fixture does not demonstrate an audio device.

Real owner-dispatcher pumping and finite 15-second waits exercise initial-paused, active, paused, fill, stopped and closed phases. Pausing checks exact clock stability and acknowledged provider position within the protocol's 1ms pause tolerance over 120ms. Fill requests/acknowledges the finite endpoint while painting the real held frame. Stop/Close suppress leases and render the white background. The probe explicitly closes the media control; window unload alone does not detach clock-owned playback.

Visible phases compare every one of 4096 actual RGBA bytes, descriptor dimensions/stride, zero PTS and one-second duration against independently specified stripes. Every phase compares all 1024 actual composited pixels: opaque red, half-alpha green, transparent blue and RGBA(17,33,65,77) on white. Independent integer rounding yields opaque output (255,0,0), (127,255,127), (255,255,255), (183,188,198), with no tolerance. PNGs come only from actual rendered bitmaps.

An independent native lease retains descriptor/full SHA/CRC across Close and awaited provider disposal. Actual ActiveNativeClientThreads must be zero; this raster assertion does not promise synchronous native decoder-thread exit. Cleanup closes/retire/restores/releases/shuts down each owner and preserves the first failure. Success writes six PNGs/report.json only after cleanup; failure exits nonzero without conversion to skips.

The [frozen report](../../docs/validation/media-clock-binding/raster/report.json) preserves actual module/source/fixture/frame/pixel/PNG hashes. It used Core168b26fe, providerc6890903 and nativeef1d3f80 built against ffmpeg-sys-next crate 7.1.0, not a native build of current ffmpeg-sys-next crate 7.1.3 declarations. This is headless Linux CPU pixel evidence, with no visible desktop, hardware, Windows/macOS/mobile, physical audio/slip, FPS, benchmark or full WPF claim.
