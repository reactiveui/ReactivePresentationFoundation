# Real native MediaClock probe

This .NET 10 C# CLI exercises the genuine RustMediaProvider, MediaTimeline.CreateClock/MediaPlayer.Clock, real owner dispatcher time and retained DrawingVisual.DrawVideo leases. It uses no fake provider/frame, virtual time, private-state injection, custom native resolver or native hook. [Actual Linux validation](../../docs/validation/media-clock-binding/README.md) passed strict compilation and real video controls, with actor/decoder observations 0 → 1 → 0 and held pixels surviving close, owner shutdown and provider disposal.

From the repository, supply an actual matching production native module and independently generated finite local fixture:

```sh
dotnet run --project tools/MediaClockNativeProbe -c Release \
  -p:MediaClockProbeNativeLibrary=/absolute/librpf_media.so -- \
  /absolute/librpf_media.so /absolute/long-video.mkv /absolute/new-clock-receipt.json
```

The normal project reference builds the adopted clock feature and optional adapter. A complete compatible binary runtime can instead be used explicitly:

```sh
dotnet run --project tools/MediaClockNativeProbe -c Release \
  -p:RPFClockRuntimeDirectory=/absolute/compatible-clock-runtime -- \
  /absolute/compatible-clock-runtime/librpf_media.so \
  /absolute/long-video.mkv /absolute/new-clock-receipt.json
```

That directory must contain matching RPF.Core, RPF.WindowsBase, PresentationCore, System.Xaml and RPF.Media.Rust assemblies and their real dependencies/native assets. No module is bundled, registered automatically or inferred from its name. The CLI verifies the selected module SHA against the adjacent deployed module before opening. Use a fresh process/output; do not mix an old Core with current clock code.

Generate the five-second, 160×90, video-only FFV1 input with the published C# generator:

```sh
dotnet run --project tools/NativeMediaProbe -c Release -- \
  fixtures /absolute/new-fixtures --kind correctness --ffmpeg /usr/bin/ffmpeg
```

Use its long-video.mkv; the one-frame color fixture belongs to the separate raster probe. Fixtures, native libraries and dependent FFmpeg/audio libraries are external inputs. Deploy the platform-native name expected by the actual resolver: rpf_media.dll, librpf_media.so or librpf_media.dylib.

Finite waits exercise paused preroll, immutable URI selection, actual owner rejection, paused scrub/seek with acknowledged Position and bracketing native PTS, resume/progress, desired rate with actual native progress, pause stability, two real clock iterations with native rewind, fill endpoint, stopped frame masking, Close and dispatcher shutdown. A 64-byte marker checks genuine lease lifetime; it is not a whole-image comparison. Linux /proc task names independently observe rpf-media-decode worker retirement; other hosts report that observation unavailable. Cleanup attempts all actual owners and preserves the first error; held allocations are never force-freed. Success is emitted only after cleanup.

The public rate is a desired request, not an exposed native rate acknowledgement. The [frozen receipt](../../docs/validation/media-clock-binding/native/receipt.json) uses .NET 10 Linux/Core168b26fe/providerc6890903/nativeef1d3f80. That native artifact was built with ffmpeg-sys-next crate 7.1.0; current ffmpeg-sys-next crate declarations 7.1.3 require separate native validation. This evidence does not establish audible/device audio, physical audio slip, visible rendering, hardware, Windows/macOS/mobile, FPS, benchmark or WPF parity. Logical time and provider acknowledgement remain distinct.
