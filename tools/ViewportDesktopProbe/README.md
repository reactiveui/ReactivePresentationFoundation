# Native desktop viewport probe

This standalone tool shows a real portable `Application`/`Window` containing a `Viewport3D`, renders through the managed window host and Skia tree, and checks independently retained image leases. It explicitly calls `PlatformWpfBootstrap.Initialize()` and assigns `ViewportServices.Provider = new SoftwareViewportProvider()`.

The window host and the viewport renderer are managed code. The only native libraries involved are SkiaSharp and HarfBuzz, which come from their NuGet packages.

The [older desktop validation record](../../docs/validation/viewport-desktop/README.md) was made with the previous native renderer. It is history and does not describe the managed renderer.

## Build

Use the SDK selected by the repository's `global.json` and install the .NET 10 runtime. On Linux the window backend needs a Wayland compositor. Publish the tool for the host RID:

```sh
dotnet publish tools/ViewportDesktopProbe/ViewportDesktopProbe.csproj -c Release -f net10.0 -r linux-x64 --self-contained false -o artifacts/viewport-desktop-probe/linux-x64
```

Preserve the complete publish output, including the SkiaSharp and HarfBuzz runtime assets. See the [Viewport3D guide](../../docs/native-viewport.md) and [manual provider ownership](../../docs/viewport-controls.md#select-and-own-the-optional-renderer).

An isolated source checkout can select complete first-party project inputs with `-p:RPFViewportSourceRoot=/absolute/path/to/repository`. The default is this repository root. The tool references the platform and viewport projects directly; it does not depend on generated SDK bootstrap registration.

## Run and observe

Use a fresh output directory and a display configured for scale 1. The fixed observation expects a 320 by 320 logical client with a centered 64 by 64 viewport. On Linux, run it inside a Wayland session (for example a nested `weston` started with `tools/RunUnderWeston.cs`):

```sh
dotnet artifacts/viewport-desktop-probe/linux-x64/ViewportDesktopProbe.dll artifacts/viewport-desktop-observation --capture-acks
```

Each owner-loop wait pumps the real dispatcher and window host and has a 15-second deadline. The external window capture described below was written for an X11 window; capture the window with a tool that suits your Wayland compositor.

The original indexed-quads fixture submits a nearer opaque emissive red quad at z=0, then a larger saturated-green quad at z=-1. An orthographic camera at (0,0,2) looks along -Z with world width 2. The tool checks native BGRA center red, exposed green edge and transparent corner, then checks the exact nearest model through a camera-projected managed point hit and an independent world ray at distance 2. Moving the camera horizontally by 1.2 changes the native frame sequence, clears its center and moves red pixels left without additional geometry-upload bytes. These are native rendering and CPU picking correctness checks; they do not claim GPU picking.

With `--capture-acks`, the tool produces two phases:

1. It encodes `baseline.png` from the actual displayed tree using the public `SkiaVisualRenderer`, checks its composed pixels and forces another genuine native presentation. It atomically writes `ready-baseline.json` with the actual window title/process ID, layout, public presentation count and a fresh absolute `acknowledgment` filename.
2. While the tool pumps its real window, capture that exact titled X11 window using a genuine available X11 capture utility. For example, obtain its ID with `xwininfo -root -tree`, then use ImageMagick's `import -window WINDOW_ID x11-baseline.png`. Only after the capture completes, create the acknowledgment file named by the readiness record. Root's historical captures were independent of this tool's tree PNGs.
3. Repeat for `camera.png` and `ready-camera.json`. The camera phase also has a fresh acknowledgment filename and its own 15-second limit. A missing acknowledgment fails the run. Stale files cannot match the fresh GUID.

Omitting `--capture-acks` runs the same bounded desktop/pixel/lifetime checks without pausing for external captures. That mode supplies actual tree PNGs but does not establish external window-image capture. The tool itself neither generates nor claims an X11 screenshot.

After both phases, a real `Window.Close()` must produce one `Closed`, actual target retirement, a closed/released native host and an empty application window collection. Both independent native leases must remain readable after close and provider disposal. The tool then releases those leases and awaits the actual native client-thread count reaching zero. It writes `report.json` and exits zero only after every check passes; any unmet observation exits nonzero.

The report contains actual native statistics samples and raw `PresentedFrames`, not an FPS calculation. A `DeviceKind` of four is reported as CPU/software. Sampled resident/resource counters are not whole-process or driver memory measurements, and post-retirement samples are not required to be zero. This quad fixture's historical unchanged upload count is **304 bytes**; the separate earlier triangle probe's **216 bytes** describe a different fixture and cannot be compared as a performance result.
