# Viewport3D transform and picking parity sample

This sample keeps one ordinary WPF XAML and C# source tree for Microsoft WPF and Portable RPF. It uses a real `Viewport3D` to prove:

- typed XAML scene resources and namescope fields;
- one indexed `MeshGeometry3D` shared by multiple models;
- ambient, directional and point lighting over opaque diffuse/specular/emissive material groups;
- nested rotate/translate transforms and visual ancestry;
- perspective and orthographic camera projection;
- live Freezable material cloning and color mutation;
- projected point picking with nearest-depth identity, mesh identity, triangle indices, distance and barycentric weights.

Build or run with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for Portable RPF on Windows and Linux. Portable rendering requires the matching reviewed `rpf_viewport_native` library and a working Vulkan/platform graphics driver. The source-backed validation wrapper under `validation/Viewport3DParitySample` documents repository-local engine builds and keeps Windows and WSL2 intermediates isolated.

The four-host validation matrix and screenshots are recorded in [`docs/validation/viewport3d-parity-2026-10-18`](../../docs/validation/viewport3d-parity-2026-10-18/README.md). Native WPF and Portable RPF on Windows, plus Portable RPF through WSLg X11 and native Wayland on Linux, all reach the same semantic `PASS` receipts.

The receipt asserts semantic parity and leaves antialiasing and driver-dependent lighting as visual observations. Transparent material sorting and arbitrary brush shaders are not yet implemented by the portable viewport path and are excluded from this positive sample. `D3DImage` interop, HWND hosting, hardware-specific Direct3D device sharing, Windows shell integration, and Windows automation integration require Windows and remain Windows-only.
