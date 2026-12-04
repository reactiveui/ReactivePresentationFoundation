# HwndHost

`System.Windows.Interop.HwndHost` hosts a native child window inside the element tree. The public surface is the one of
WPF 11.0.0: `BuildWindowCore`, `DestroyWindowCore`, `Handle`, `MessageHook`, `DpiChanged`, `WndProc`,
`OnWindowPositionChanged`, `UpdateWindowPos`, `HasFocusWithinCore` and the `IKeyboardInputSink` members. The code is in
`src/RPF.PresentationFramework/Interop/HwndHost*.cs`. `ActiveXHost` and `WebBrowser` stay in
`schema/browser-api.cs.template`; `WebBrowser` renders without a native window, so it overrides the internal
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
- `HwndHostAutomationPeer` reports a pane named `HwndHost`.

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
enabled state of their own: `FocusChild`, `ChildHasFocus` and `SetChildEnabled` do nothing. `WaylandChildSurfaces.IsAvailable`
is `false` when the compositor has no `wl_subcompositor`.

## RPF additions

`INativeChildWindowHost`, `NativeChildAttachResult` and `RPF.Platform.Linux.WaylandChildSurfaces` are additions to WPF.

## Not covered

- `HwndSource` as a parent of the child, and `WM_GETOBJECT` UI Automation interop for the hosted window.
- Layered or transparent child windows on Windows.
- Focus, enabled state and input of individual Wayland child surfaces.

Verified on Linux. Not verified on Windows or macOS.
