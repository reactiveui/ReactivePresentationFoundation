# HwndHost

`System.Windows.Interop.HwndHost` hosts a native child window inside the element tree. The public surface is the one of
WPF 11.0.0: `BuildWindowCore`, `DestroyWindowCore`, `Handle`, `MessageHook`, `DpiChanged`, `WndProc`,
`OnWindowPositionChanged`, `UpdateWindowPos`, `HasFocusWithinCore` and the `IKeyboardInputSink` members. The code is in
`src/RPF.PresentationFramework/Interop/HwndHost*.cs`. `ActiveXHost` is described below. `WebBrowser` stays in
`schema/browser-api.cs.template`; it renders without a native window, so it overrides the internal
`BuildsNativeWindow` to `false` and never asks the window for one.

## Lifecycle

- The element builds its window when it gets a `PresentationSource`. It asks the native host of the window for the parent
  handle, calls `BuildWindowCore` once and lets the native host attach the result. A window that does not exist, is not a
  child window or has another parent fails with the `InvalidOperationException` messages of WPF.
- When the source goes away the child is detached and parked, not destroyed. When the element gets a new source the
  same child is attached to the new parent without another `BuildWindowCore`.
- `Dispose` detaches the child, calls `DestroyWindowCore` once and sets `Handle` to zero. A call from another thread is
  forwarded to the dispatcher.
- `MeasureOverride` asks for the size the window was created with, limited by the available size.
- `LayoutUpdated` drives `UpdateWindowPos`. The element computes its bounding box in device pixels with the root DPI
  (rounding each edge half away from zero, as `PointUtil` does) and the intersection of the clips of its ancestors, sends
  both to the native host and calls `OnWindowPositionChanged`. `IsVisibleChanged` and `IsEnabledChanged` follow to the child.
  `OnDpiChanged` raises `DpiChanged` and re-places the child.
- `WndProc` runs first, then the `MessageHook` handlers in the order they were added until one sets `handled`. The base
  `WndProc` forgets the handle on `WM_NCDESTROY` and forces the assigned rectangle on `WM_WINDOWPOSCHANGING`.
- Focus on the element moves native focus into the child. Sinks registered with the host through
  `IKeyboardInputSink.RegisterKeyboardInputSink` receive keys, characters and mnemonics while they have focus, and
  `OnNoMoreTabStops` is forwarded to the keyboard site of the host.
- `HwndHostAutomationPeer` reports a pane named `HwndHost`. It sets `IsInteropPeer`, and `GetInteropChild()` builds an `InteropAutomationProvider` over the hosted window (a fragment root whose host provider is `HostProviderFromHandle` of the window, whose parent is the provider of the peer and whose focus is not supported). The provider of the peer returns it as first and last child. The provider is built again when the handle of the hosted window changes.
- `HwndHost.WndProc` answers `WM_GETOBJECT` itself: it asks the peer of the host for the interop child and passes it to `AutomationInteropProvider.ReturnRawElementProvider` with the handle of the host and the parameters of the message. A host without a window, or without a peer, answers 0.
- A `HwndSource` is a parent of the hosted window: the host finds the child window host of the window of the source when the root visual is not a `Window`. The native window of a source implements `INativeChildWindowHost` when its backend supports child windows. RPF marks only the content of a `Window` as `IsVisible`, so inside an `HwndSource` the host checks the `Visibility` of the elements up to the root of the source itself.

## Native host contract

`RPF.Presentation.INativeChildWindowHost` is the seam between the element and the platform window. `PlatformWpfWindow`
implements it by forwarding to the internal `INativeChildWindowBackend` of its window backend. A window host that does
not implement it (or reports `SupportsNativeChildWindows == false`) makes `HwndHost` throw when it has to build.

## Platforms

### Windows

`WindowsChildWindows` checks the child (`IsWindow`, `WS_CHILD`, `GetParent`), keeps it hidden until the element shows it,
and moves it with `SetWindowPos` using `SWP_ASYNCWINDOWPOS | SWP_NOZORDER | SWP_NOCOPYBITS | SWP_NOACTIVATE`. A clip is a
`SetWindowRgn` rectangle relative to the child. Messages reach the hooks through a `SetWindowSubclass` procedure that is an
`UnmanagedCallersOnly` function; exceptions of a hook are caught so they do not unwind into the system. Only windows of the
UI thread that have a hook are subclassed. A detached child is hidden and parked under `HWND_MESSAGE`. All Win32 calls go
through `IWindowsChildApi`, which the tests replace. The Win32 imports use `LibraryImport`.

### macOS

The child is an `NSView` added as a subview of the content view of the window. Frames come from `MacChildGeometry`
(device pixels with the origin at the top left to points with the origin at the bottom left); a clip is a `CAShapeLayer`
mask; focus goes to the view through `makeFirstResponder`. A detached view is removed from its superview.

### Wayland

A Wayland client cannot reparent a window of another client, and RPF owns its connection. The application therefore asks
RPF for a surface and draws into it:

```csharp
var surface = RPF.Platform.Linux.WaylandChildSurfaces.CreateSurface();
RPF.Platform.Linux.WaylandChildSurfaces.SetContent(surface, bgra, width, height);
// return `surface` as the handle from BuildWindowCore
```

`HwndHost` makes that `wl_surface` a desynchronized `wl_subsurface` of the toplevel, placed above it. Position is
`wl_subsurface.set_position` in surface units (device pixels divided by the buffer scale, rounded half away from zero) and is
applied by the commit of the parent. An ancestor clip becomes a `wp_viewport` source and destination (the crop of the
buffer in `wl_fixed` units, the unset value -1 when no crop is needed) and the offset of the subsurface moves by the clipped
edge. If the compositor has no `wp_viewporter` the clip is not applied. The input region of the child is empty, so pointer
and keyboard input go to the toplevel and reach the element as ordinary WPF input events. Subsurfaces have no focus or
enabled state of their own, so the toplevel keeps it for them (see below). `WaylandChildSurfaces.IsAvailable`
is `false` when the compositor has no `wl_subcompositor`.

Focus and enabled state follow what Wayland offers. The compositor gives keyboard focus to the toplevel and never to a
subsurface, so the toplevel remembers which child holds its focus (`WaylandWindow.SetFocusedChildSurface`):
`FocusChild` records the child and returns `false` for a child that is parked or disabled, and `ChildHasFocus` is `true` only
while that child is the recorded one and the toplevel is active. A new focus child, a disabled child, a detached child and a
disposed child take the focus away. `SetChildEnabled` records the enabled state of a surface that the application draws; the
surface has an empty input region, so there is no input to withhold. For the window of a child `HwndSource` the enabled state
also suppresses its input queue. Keys still arrive at the toplevel and reach the element that hosts the surface.

## ActiveXHost

`System.Windows.Interop.ActiveXHost` is a `HwndHost` that hosts an OLE control created from a CLSID. The code is in
`src/RPF.PresentationFramework/Interop/ActiveXHost*.cs`; the template keeps only the two overrides whose names the
analyzers reject (`OnWindowPositionChanged`, `MeasureOverride`), and they forward to the implementation. `WebBrowser`
derives from the same class, keeps `BuildsNativeWindow` at `false`, never creates a native window and is unchanged.

The host moves through the states None, Loaded, Running, InPlaceActive, UIActive and Open. Going up creates the
object, gives it its client site (before `Run` when the control asks for it with `OLEMISC_SETCLIENTSITEFIRST`), runs it,
and activates it in place with `OLEIVERB_INPLACEACTIVATE` or `OLEIVERB_UIACTIVATE`. Going down deactivates, stops and
releases in the reverse order. Gaining keyboard focus moves the host to UIActive; losing it moves back to InPlaceActive.
`Dispose` brings the host down to None. Accelerators go to `IOleInPlaceActiveObject.TranslateAccelerator` once the
control is in place.

On Windows the control is a COM object created with `CoCreateInstance` (`LibraryImport`) and run with `OleRun`. RPF
implements the site and the container itself, with hand-written function tables: `IOleClientSite`, `IOleInPlaceSite`,
`IOleControlSite`, `IPropertyNotifySink`, `IOleContainer` and `IOleInPlaceFrame`. Rectangles are sent through
`SetObjectRects` with the clip of the host, and `TransformCoords` converts between HIMETRIC and pixels with the device
resolution. Creating the host needs a single-threaded apartment.

On Linux and macOS no provider is registered, so `BuildWindowCore` throws `PlatformNotSupportedException` with the
message that ActiveX controls exist only on Windows.

## RPF additions

`INativeChildWindowHost`, `NativeChildAttachResult` and `RPF.Platform.Linux.WaylandChildSurfaces` are additions to WPF.
The ActiveX seam is an addition too: `RPF.Presentation.IActiveXControl`, `IActiveXControlOwner`, `IActiveXControlProvider`,
`ActiveXControls`, `ActiveXHostState` and `ActiveXBounds`. PresentationFramework cannot reference the platform assembly, so
the Windows backend registers its provider in `ActiveXControls.Provider`.

## Not covered

- Layered or transparent child windows on Windows.
- Input of individual Wayland child surfaces: their input region is empty, so only the focus and enabled state are tracked.

Verified on Linux. Not verified on Windows or macOS.

## Child transparency parameter verification

On 22 December 2026, a focused Windows Desktop 11.0.0 STA TUnit comparison created a parent HwndSource and a WS_CHILD HwndSource. Both cases passed. The legacy UsesPerPixelOpacity flag leaves the child unlayered. UsesPerPixelTransparency creates a child with WS_EX_LAYERED. GetParent returned the supplied parent and disposing the source destroyed its HWND. The test executable declares Windows 10 compatibility in its manifest, which Windows requires for layered child windows. Without that declaration, native child creation failed.

RPF now resolves these flags using the WPF EffectivePerPixelOpacity rules and rejects simultaneous legacy and modern requests. HwndSourceWindowTests covers the effective state and forwarded extended style. WindowsChildWindows already accepts WS_CHILD without filtering WS_EX_LAYERED and places the native window using SetWindowPos. This comparison does not verify composed pixels, clipping or reparenting of a painted layered child, so the HwndHost inventory entry remains open.

Source reference is dotnet/wpf v11.0.0 PresentationCore/System/Windows/InterOp/HwndSourceParameters.cs, EffectivePerPixelOpacity. The constructor benchmark is HwndSourceTransparencyBenchmarks. Paired Windows x64 Release runs used the same public constructor benchmark, six warmups and 18 iterations on .NET 10.0.15 and .NET 11.0.0. Baseline uses the unchanged PresentationCore snapshot with identical benchmark source. Legacy child construction measured 336.9 ± 27.19 ns before and 310.3 ± 35.87 ns after on .NET 10, and 276.8 ± 17.40 versus 271.3 ± 21.30 ns on .NET 11. Modern transparency measured 307.2 ± 20.91 versus 265.7 ± 28.10 ns on .NET 10 and 294.9 ± 22.43 versus 272.6 ± 21.67 ns on .NET 11. Errors are half the 99.9% confidence interval. Every interval pair overlaps, so timing is inconclusive. Profilers were disabled during timing. Separate EventPipe CPU and GC verbose runs exercised one million alternating legacy/modern constructors. Nearest HwndSource sampled inclusive/self CPU counts were 116/27 before and 110/39 after on .NET 10, and 134/4 versus 140/7 on .NET 11. Sampled constructor HwndTarget allocations were about 31.6 MB in both .NET 10 runs and 41.8 versus 37.7 MB in .NET 11. Existing disposal Action samples were about 126.8 versus 128.2 MB and 111.1 versus 112.5 MB respectively. These sampling differences do not establish an allocation change. The added boolean resolver allocates no objects of its own. Existing source/target construction and disposal ownership are outside this flag correction. Raw traces remain outside the repository. Linux and macOS tests remain unverified for this candidate.

## Layered children and clipping after reparenting

Windows x64, 23 December 2026. The [Windows compatibility declaration](https://learn.microsoft.com/windows/win32/winmsg/using-windows#using-layered-windows) in the app manifest enables layered child windows. The test apphost opts in. Without that declaration, SetLayeredWindowAttributes failed for the child. Applications using this feature need the same compatibility opt-in.

A Windows Desktop 11.0.0 STA TUnit probe moved one layered STATIC child between two HwndSource parents through HwndHost. The handle survived removal and reattachment. GetParent identified the new parent and GetLayeredWindowAttributes retained alpha 127. One test passed. This extends the earlier HwndSource flag check.

On RPF the original Windows backend retained a rectangular region (GetWindowRgn returned SIMPLEREGION) after a move. A new host with no clip would not send a replacement region. Detach now clears a clip installed by the old host. A rejected SetWindowRgn leaves ownership with the caller, so the backend releases that GDI object and leaves any prior region state intact. A child that never received a host clip needs no extra clear. A direct Windows pixel check used two 48-pixel test parents and a black translucent child. With half of the child clipped the covered and uncovered samples were ACACAC and F0F0F0. The previously clipped sample became ACACAC after reparenting. This check sampled only the dedicated test windows. It is separate from the native WPF handle and opacity comparison.

The retained Release net11.0 tests cover the real HWND region, opacity, parent and mocked success and rejection paths. Windows passed 15 tests. Fedora 45 passed the 14 portable tests and skipped the Windows-only test. No macOS execution yet. These comparisons cover constant opacity. Per-pixel animation and Wayland compositor interaction have not been verified.

### Child window measurements

[ChildWindowBenchmarks](../benchmarks/RPF.UiaInterop.Benchmarks/ChildWindowBenchmarks.cs) alternates two hidden native parents and one layered child without a message hook. The measured operation installs an optional half-width clip, parks the child, and reattaches it. Windows x64 Release, in-process BenchmarkDotNet with profilers off, six warmups and sixteen measurement iterations. Values are mean ± 99.9% confidence interval half-width in microseconds.

| Runtime | Clip | Before | Changed |
| --- | --- | ---: | ---: |
| .NET 10 | No | 42.53 ± 1.265 | 56.71 ± 15.77 |
| .NET 10 | Yes | 79.99 ± 16.514 | 146.30 ± 64.30 |
| .NET 11 | No | 52.38 ± 12.604 | 26.29 ± 0.424 |
| .NET 11 | Yes | 62.99 ± 9.392 | 97.06 ± 13.316 |

Both .NET 10 comparisons overlap and are inconclusive. On .NET 11 the unclipped case was faster and the clipped case was slower. Clearing the stale region requires an additional native operation. Omitting it reproduced the incorrect region. Concurrent work and native window scheduling limit these measurements.

Separate EventPipe sampled thread time and GC verbose runs used `--trace-child 100000` with clipping. Windows backend inclusive/self samples were 102/102 before and 75/75 after on .NET 10, and 218/217 before and 204/203 after on .NET 11. These samples include initialization and native waits and cannot isolate a CPU bottleneck. Before the change, GC ticks recorded about 3.93 and 4.03 MB of ChildEntry objects per 100,000 calls from WindowsChildWindows.Subclass. Storing the GCHandle and region flag in the attachment dictionary removes that allocation when no callback is installed. A same-thread hook still needs a rooted callback object for its native reference. No zero-allocation claim follows from sampling. Native region storage is outside the managed trace.
