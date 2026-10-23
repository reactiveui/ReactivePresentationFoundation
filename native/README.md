# RPF Rust native components

Windowing, input, clipboard, geometry, media and Viewport3D are managed C#:

| Layer | Location |
| --- | --- |
| Windows (Win32 through `LibraryImport`) and macOS (Microsoft AppKit bindings) | `src/RPF.Platform.Rust/Platforms` |
| Linux (pure C# Wayland client) | `src/RPF.Wayland`, `src/RPF.Platform.Linux` |
| Ordered input packets | `src/RPF.Platform.Input` |
| Geometry helpers | `src/RPF.Native` |
| GPU device bring-up for Skia (Vulkan, Direct3D 12, Metal) | `src/RPF.Gpu` |
| Media (FFmpeg through `LibraryImport`, per-OS audio output) | `src/RPF.Media.Rust` |
| Viewport3D software rasterizer | `src/RPF.Viewport.Rust` |

One Rust crate remains, because the browser engine has no managed equivalent:

- `rpf-servo`: the Servo browser engine adapter.

SkiaSharp and HarfBuzz remain external native dependencies. Media playback uses the FFmpeg libraries installed on the machine.
