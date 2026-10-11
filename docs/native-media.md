# Desktop media

RPF plays local audio and video files with a managed engine in `RPF.Media`. It binds the FFmpeg shared libraries at run time through `LibraryImport`, so no Rust code or bundled native engine is involved. The engine supports play, pause, stop, seek, playback rate, scrubbing and close, and hands out bounded RGBA frame leases.

## Register the provider

Portable executable projects register the provider automatically (see [SDK integration](desktop-media-viewport-sdk.md)). To register it by hand:

```csharp
using RPF.Media;
using RPF.Media;

var mediaProvider = new FFmpegMediaProvider();
MediaServices.Provider = mediaProvider;
```

Creating the provider does not load FFmpeg or open an audio device. Opening a supported absolute local file starts the decode worker. At shutdown, close players and sessions, clear the registration with `MediaServices.Provider = null`, and await `mediaProvider.DisposeAsync()`.

An opened session can expose `IFFmpegMediaDiagnostics` for acknowledged state snapshots and resource counters. These snapshots do not prove what was displayed or heard.

## What the machine needs

| Requirement | Detail |
| --- | --- |
| FFmpeg shared libraries | Versions 6.1 to 9.x: `avformat` 60 to 62, `avcodec`, `avutil`, `swscale` and `swresample` of the same release. Install them with the system package manager, or place them beside the application. |
| Audio output | Linux uses the PulseAudio simple API (`libpulse-simple`, also served by PipeWire). Windows uses `winmm`. macOS uses AudioToolbox. |

If the libraries are missing or too old, opening a file fails with an error. The managed engine reads the field offsets it needs from tables measured against the real FFmpeg headers for each library generation, and rejects any generation it has no table for. It does not guess.

## Behavior and limits

- Sources are local regular files, or `http` and `https` addresses served by a managed download (see [media sources](media-sources.md)). Directories, FIFOs, devices and other schemes are rejected, and only the `file` protocol is allowed inside FFmpeg.
- One worker thread owns demuxing and decoding. Seeking flushes buffered state and decodes forward from the previous keyframe to the requested position.
- Video is converted to full-range SDR RGBA with straight alpha. Rotated media and HDR content fail with an explicit error.
- Audio is converted to 32-bit float PCM at the device rate and channel count. Playback rates other than 1 mute audio while video keeps its rate. Rate 0 freezes position.
- Commands, lifecycle events, retained video and audio queues all have limits. A frame lease keeps its pixels valid until it is released, even after the session closes. Each consumer must release its leases.
- A missing or failing audio device is a real error. There is no silent fallback sink.
- Cancel and release signal the worker without joining it. FFmpeg deadlines do not promise a universal bound for blocked file systems or audio devices.

## Tests

`tests/RPF.Media.Decoder.Tests` generates short clips with the `ffmpeg` command line and decodes them through the real libraries (frame count, audio length, ordering, seek, interruption, rejected inputs). Those tests skip themselves when FFmpeg is not installed. `tests/RPF.Media.Native.Tests` opens a real video through the provider and checks that seek and pause still complete while lifecycle events are backed up. It reads the clip path from `RPF_MEDIA_VIDEO_FIXTURE`, which must be an absolute path to a finite, video-only file.

Linux has been run end to end with a real FFmpeg and the decode tests above. The Windows `winmm` and macOS AudioToolbox sinks, and FFmpeg on those systems, have not been run. Audible output and audio/video synchronization against a physical device are not measured.

## Licensing

The engine is MIT-licensed. FFmpeg is not bundled. Its license (LGPL, or GPL when built with GPL components) depends on the build you install. Check the build you ship or depend on.

Verified on Linux. Not verified on Windows or macOS.
