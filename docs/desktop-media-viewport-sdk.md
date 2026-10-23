# Portable SDK media and Viewport3D integration

A portable executable using the RPF SDK registers the media and viewport providers automatically. Both providers are managed code: `RPF.Media.Rust` decodes with the FFmpeg libraries installed on the machine, and `RPF.Viewport.Rust` is a software rasterizer. The adapters are included by default for portable Exe and WinExe projects. Set `RPFEnableMedia=false` or `RPFEnableViewport3D=false` to leave one out. Native WindowsWpf projects and portable libraries get no automatic provider references or registration.

Registration creates lazy providers only. It does not load FFmpeg, open an audio device or start a worker. A missing FFmpeg install or audio device fails when media is used, not at startup. Defaults are installed with an atomic compare-and-exchange only while the registry is empty. A provider registered by the application wins and is never overwritten. An unused losing default is disposed. At shutdown the bootstrap removes a default only if the registry still holds that exact instance.

The generated application wrapper owns the constructor, markup initialization and `Run`. It admits a `PresentationRuntime.BeginApplicationConstruction()` token before bootstrap initialization, keeps the first constructor or application exception, and still attempts every application, provider and dispatcher cleanup. Reentrant or concurrent `Run` calls are rejected before they can retire another call's providers.

Media cancellation and release run asynchronously away from owner callbacks. Viewport callbacks detach on their owner before context and frame retirement is awaited. A final ten-second wait bounds the caller. A timeout is reported as a cleanup failure and does not mean all work has stopped. Frames held by consumers stay valid and must be released by them. Completion means the managed worker loops have retired. It is not an operating-system thread join.

## What an application needs

| Feature | Requirement on the machine |
| --- | --- |
| Media | FFmpeg shared libraries (6.1 to 9.x) and an audio output: PulseAudio or PipeWire on Linux, `winmm` on Windows, AudioToolbox on macOS |
| Viewport3D | Nothing extra; rendering runs on the CPU |
| Window rendering | A Vulkan, Direct3D 12 or Metal device is used when present, with a CPU fallback. `RPF_RENDERER=cpu` forces the CPU path |

See the [media guide](native-media.md) and the [Viewport3D guide](native-viewport.md).

## Optional native engines

The SDK can still copy reviewed native engine files that you supply, such as the Servo browser engine. It does this through `RPFOptionalNativeAssetsRoot`, `RPFOptionalNativeNoticesRoot` and `RPFOptionalNativeDependency`; see [SDK and packages](consumer/sdk-and-packages.md). Media and Viewport3D no longer use this mechanism.

## Licenses

RPF source is MIT-licensed. FFmpeg is not bundled, and its license (LGPL, or GPL when built with GPL components) depends on the build installed on the machine.
