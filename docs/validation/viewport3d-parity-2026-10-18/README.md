# Viewport3D WPF and Portable RPF parity

This evidence records one shared WPF XAML and C# source tree running on native Microsoft WPF and Portable RPF on Windows, then on pure Portable RPF through WSL2 Linux. The scene combines typed `PresentationCore` CLR-namespace declarations, shared resources, opaque material groups, three light types, nested transforms, two camera projections, live Freezable mutation, visual ancestry, namescope lookup, and deterministic CPU mesh picking.

## Runtime matrix

| Host | Rendering path | Initial depth pick | Full scenario | Evidence |
| --- | --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS | PASS | [initial](windows-wpf-initial.png), [full](windows-wpf-full.png) |
| Windows | Portable RPF | PASS | PASS | [initial](windows-portable-initial.png), [full](windows-portable-full.png) |
| WSL2 Linux | Portable RPF, X11 forced | PASS | PASS | [initial](linux-x11-initial.png), [full](linux-x11-full.png) |
| WSL2 Linux | Portable RPF, native Wayland forced | PASS | PASS | [initial](linux-wayland-initial.png), [full](linux-wayland-full.png) |

Every initial receipt reports eight mesh intersections and the same nearest hit: distance `8.900`, triangle `4,5,6`, barycentric weights `0.500,0.000,0.500`, and point `0,0,1`. Every full receipt reports `near-first=True`, `moved-far-first=True`, `orthographic-far-first=True`, `barycentric=True`, `ancestry=True`, `named=True`, `shared-mesh=True`, and `material=True`.

## Compatibility result

Semantic behavior matches across all four paths. Native WPF and Portable RPF intentionally do not produce pixel-identical lighting: Microsoft WPF uses its Windows 3D raster path, while Portable RPF uses the reviewed off-screen Vulkan renderer and Skia composition. The captures therefore compare stable geometry visibility, depth ordering, transform state, and interior material changes, while antialiasing and driver-dependent lighting remain visual observations.

## Build and platform provenance

- SDK: .NET `11.0.100-rc.2.26504.105`.
- Linux: Ubuntu `24.04.5 LTS` under WSL2 kernel `6.6.87.2-microsoft-standard-WSL2`.
- Windows native WPF: packaged sample project and unchanged shared source.
- Windows and Linux Portable RPF: source-backed validation wrapper and current repository projects.
- Analyzer builds: native WPF, Windows Portable RPF, isolated WSL compiler, and Linux Portable RPF all completed with zero warnings and zero errors.
- SDK regressions: net10.0 and net11.0 each completed 500 TUnit tests with 499 passed, one intentional skip, and zero failures.
- X11 selection: `DISPLAY=:0` with `WAYLAND_DISPLAY` unset.
- Wayland selection: `WAYLAND_DISPLAY=wayland-0` with `DISPLAY` unset.
- Native viewport engine: the copied Windows and Linux binaries match their RID-specific Rust build outputs by SHA-256.
- Framework repair: signed commit `efcbee52e8da6350b75b65674cb84a37020d19b5` teaches the XAML compiler to route WPF's explicit `PresentationCore` CLR namespace through the typed scene emitter.

The complete build, test, and native-binary receipts are in [BUILD-RECEIPTS.md](BUILD-RECEIPTS.md). Use [SHA256SUMS](SHA256SUMS) to verify the eight screenshots.

## Scope boundary

This receipt proves the exercised WPF scene semantics and four desktop hosting paths. Transparent material sorting and arbitrary brush shaders are outside the currently implemented Portable RPF surface. `D3DImage`, HWND hosting, Direct3D device sharing, Windows shell integration, and Windows-specific automation require Windows and are documented as Windows-only rather than emulated or silently suppressed.
