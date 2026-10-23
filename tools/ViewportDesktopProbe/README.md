# Native desktop viewport probe

This standalone tool shows a real portable `Application`/`Window` containing a `Viewport3D`, renders through the actual Rust window host and Skia tree, and checks independently retained native image leases. It explicitly calls `RustWpfBootstrap.Initialize()` and assigns `ViewportServices.Provider = new RustViewportProvider()`. It requires matching native payloads; automatic SDK viewport-provider registration and native RID inclusion remain pending.

The [desktop validation record](../../docs/validation/viewport-desktop/README.md) preserves the stable final Linux .NET 10/Xvfb/software-Vulkan run using the final Application owner guard, alongside the separate historical run1 and failed source-drift attempt. The final run includes actual external window captures, unchanged known-pixel/camera/picking checks, real close, held-lease survival and zero remaining native client threads. [The frozen BCL C# capture fixture](../../docs/validation/viewport-desktop/csharp-capture-tool/README.md) reproduces the acknowledged capture path without Python. These records establish no hardware result, display FPS, performance improvement, physical input behavior or WPF parity.

## Build and deploy explicitly

Use the SDK selected by the repository's `global.json` and install the .NET 10 runtime. Building the native components requires the .NET Native AOT prerequisites, Rust/Cargo and the platform linker. On Linux, provide X11/Wayland development/runtime libraries for the window backend and a working Vulkan loader/driver for the viewport engine. The recorded desktop run used Xvfb and Mesa Lavapipe; a software driver exercises native rendering without establishing hardware performance.

From the repository root, build native payloads and publish this explicit tool for the host RID:

```sh
dotnet publish native/rpf-native/Rpf.Native.csproj -c Release -r linux-x64 -o artifacts/native-aot/linux-x64 -p:TreatWarningsAsErrors=true
cargo build --locked --release --manifest-path native/rpf-window/Cargo.toml
cargo build --locked --release --manifest-path native/rpf-viewport-native/Cargo.toml
dotnet publish tools/ViewportDesktopProbe/ViewportDesktopProbe.csproj -c Release -f net10.0 -r linux-x64 --self-contained false -o artifacts/viewport-desktop-probe/linux-x64
```

Copy the matching `librpf_native.so`, `librpf_window.so` and `librpf_viewport_native.so` beside the tool's managed assemblies. The geometry publish output is under `artifacts/native-aot/linux-x64`. With Cargo's ordinary per-crate target directories, the other release outputs are under `native/rpf-window/target/release` and `native/rpf-viewport-native/target/release`. A configured `CARGO_TARGET_DIR` or explicit target changes their locations. Preserve the complete publish output, including SkiaSharp/HarfBuzz native runtime assets; copying only the tool DLL is insufficient. The first-party resolver checks known library names beside their owning managed assembly, then permits normal runtime-asset resolution. Native payloads must match the managed ABI and deployment OS/architecture.

On Windows the first-party filenames are `rpf_native.dll`, `rpf_window.dll` and `rpf_viewport_native.dll`; on macOS they are `librpf_native.dylib`, `librpf_window.dylib` and `librpf_viewport_native.dylib`. Use an appropriate RID/toolchain and retain required dependency/driver notices for the actual distribution. These filename/deployment contracts do not establish Windows/macOS tool execution. See [native viewport build and dependency scope](../../docs/native-viewport.md) and [manual provider ownership](../../docs/viewport-controls.md#select-and-own-the-optional-renderer).

An isolated source checkout can select complete first-party project inputs with `-p:RPFViewportSourceRoot=/absolute/path/to/repository`. The default is this repository root. The tool references the platform and viewport projects directly; it does not depend on generated SDK bootstrap registration.

## Run and observe

Use a fresh output directory and a native display configured for scale 1. The fixed observation expects a 320 by 320 logical client with a centered 64 by 64 viewport. On Linux with an existing X11 display:

```sh
DISPLAY=:99 dotnet artifacts/viewport-desktop-probe/linux-x64/ViewportDesktopProbe.dll artifacts/viewport-desktop-observation --capture-acks
```

Use your own display number. If selecting an installed Lavapipe driver explicitly, set `VK_ICD_FILENAMES` to its actual ICD JSON manifest; do not reuse a machine-specific path from a historical receipt. Each owner-loop wait pumps the real dispatcher and native host and has a 15-second deadline.

The original indexed-quads fixture submits a nearer opaque emissive red quad at z=0, then a larger saturated-green quad at z=-1. An orthographic camera at (0,0,2) looks along -Z with world width 2. The tool checks native BGRA center red, exposed green edge and transparent corner, then checks the exact nearest model through a camera-projected managed point hit and an independent world ray at distance 2. Moving the camera horizontally by 1.2 changes the native frame sequence, clears its center and moves red pixels left without additional geometry-upload bytes. These are native rendering and CPU picking correctness checks; they do not claim GPU picking.

With `--capture-acks`, the tool produces two phases:

1. It encodes `baseline.png` from the actual displayed tree using the public `SkiaVisualRenderer`, checks its composed pixels and forces another genuine native presentation. It atomically writes `ready-baseline.json` with the actual window title/process ID, layout, public presentation count and a fresh absolute `acknowledgment` filename.
2. While the tool pumps its real window, capture that exact titled X11 window using a genuine available X11 capture utility. For example, obtain its ID with `xwininfo -root -tree`, then use ImageMagick's `import -window WINDOW_ID x11-baseline.png`. Only after the capture completes, create the acknowledgment file named by the readiness record. Root's historical captures were independent of this tool's tree PNGs.
3. Repeat for `camera.png` and `ready-camera.json`. The camera phase also has a fresh acknowledgment filename and its own 15-second limit. A missing acknowledgment fails the run. Stale files cannot match the fresh GUID.

Omitting `--capture-acks` runs the same bounded desktop/pixel/lifetime checks without pausing for external captures. That mode supplies actual tree PNGs but does not establish external window-image capture. The tool itself neither generates nor claims an X11 screenshot.

After both phases, a real `Window.Close()` must produce one `Closed`, actual target retirement, a closed/released native host and an empty application window collection. Both independent native leases must remain readable after close and provider disposal. The tool then releases those leases and awaits the actual native client-thread count reaching zero. It writes `report.json` and exits zero only after every check passes; any unmet observation exits nonzero.

The report contains actual native statistics samples and raw `PresentedFrames`, not an FPS calculation. A `DeviceKind` of four is reported as CPU/software. Sampled resident/resource counters are not whole-process or driver memory measurements, and post-retirement samples are not required to be zero. This quad fixture's historical unchanged upload count is **304 bytes**; the separate earlier triangle probe's **216 bytes** describe a different fixture and cannot be compared as a performance result.
