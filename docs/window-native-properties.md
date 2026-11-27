# Window properties that reach the native window

## What works

| Member | Windows | macOS | Linux (Wayland) |
| --- | --- | --- | --- |
| `Window.WindowState` to the OS (Minimized, Maximized, Normal) | `ShowWindow` with `SW_MINIMIZE`, `SW_MAXIMIZE`, `SW_RESTORE` | `miniaturize`, `deminiaturize`, `zoom` | `xdg_toplevel.set_minimized`, `set_maximized`, `unset_maximized` |
| `Window.WindowState` from the OS (title bar buttons, shortcuts) | `IsIconic` and `IsZoomed`, sampled each pump | `isMiniaturized` and `isZoomed`, sampled each pump | `maximized` state of the `configure` event; Minimized is inferred from the request until the next activation, because the protocol reports no minimized state |
| State set before `Show` | applied right after the native window is shown | same | same |
| `Window.DragMove()` | `ReleaseCapture` and `WM_NCLBUTTONDOWN` with `HTCAPTION` while the left button is down | `performWindowDrag` with the latest press event | `xdg_toplevel.move` with the seat and the serial of the press |
| `Left` and `Top` to the OS | `SetWindowPos` (or the restore rectangle of a minimized or maximized window) | `setFrameOrigin` (or the remembered normal frame of a zoomed or miniaturized window) | not possible, see below |
| `Left` and `Top` from the OS (the user drags the window) | outer rectangle of the normal placement, sampled each pump; `LocationChanged` follows | frame of the window, sampled each pump | not possible, see below |
| `WindowStartupLocation` (`Manual`, `CenterScreen`, `CenterOwner`) | the window is created hidden, placed with the calculation of WPF `CalculateWindowLocation`, then shown | same | not possible, see below |
| `SizeToContent` (`Width`, `Height`, `WidthAndHeight`) | the content is measured without a limit on those axes and the client area gets that size (`SetWindowPos` with the size of the frame added) | `setFrame` through the resize backend | `Width` and `Height` of the toplevel; the compositor has the last word |
| `ShowActivated` | `SW_SHOW` or `SW_SHOWNA` | `makeKeyAndOrderFront` or `orderFront` | not possible, see below |
| `WindowStyle` (`None`, `SingleBorderWindow`, `ThreeDBorderWindow`, `ToolWindow`) | `WS_CAPTION`, `WS_EX_CLIENTEDGE` and `WS_EX_TOOLWINDOW`, as `Window.CreateWindowStyle` of WPF; changed with `SetWindowLong` and `SWP_FRAMECHANGED` | `Borderless` or `Titled` style mask; `ToolWindow` is an `NSPanel` with the utility look | `zxdg_toplevel_decoration_v1`: server side decorations for the three bordered styles, client side (none) for `None`, when the compositor offers the protocol |
| `ResizeMode` (`NoResize`, `CanMinimize`, `CanResize`, `CanResizeWithGrip`) | `WS_THICKFRAME`, `WS_MAXIMIZEBOX`, `WS_MINIMIZEBOX`, as `Window.CreateResizibility` of WPF | `resizable` and `miniaturizable` style bits, zoom button disabled when the window cannot be resized | `xdg_toplevel.set_min_size` and `set_max_size` pin the size when the user cannot resize; the grip itself is drawn by the theme template |
| `ShowInTaskbar` | `WS_EX_APPWINDOW`, or an invisible owner window (the technique of WPF `SetTaskbarStatus`); the window is hidden while the button changes | the window is kept out of the Window menu (`excludedFromWindowsMenu`), because Cocoa has no Dock button for one window | not possible, see below |
| `AllowsTransparency` | `WS_EX_LAYERED` and `UpdateLayeredWindow` with premultiplied alpha | non-opaque window with a clear background and premultiplied alpha | `wl_shm` `ARGB8888` buffers |
| `WindowChrome` caption and resize borders (`CaptionHeight`, `ResizeBorderThickness`, `IsHitTestVisibleInChrome`, `ResizeGripDirection`) | a press on the caption starts `WM_NCLBUTTONDOWN` with `HTCAPTION`, a press on a border starts it with `HTLEFT` to `HTBOTTOMRIGHT` | a press on the caption starts `performWindowDrag`; resizing from a border is not possible | a press on the caption starts `xdg_toplevel.move`, a press on a border `xdg_toplevel.resize` with the edge |
| `Icon` | `WM_SETICON` with an icon made from the image | sets the icon of the application (Dock) | not possible, see below |

The framework side is three RPF additions to WPF: `RPF.Presentation.IWindowStateHost` (state and move), `IWindowPlacementHost` (position, work areas, client size) and `IWindowIconHost` (icon). `PlatformWpfWindow` implements them over the optional backend interfaces `INativeWindowStateBackend`, `INativeWindowPlacementBackend`, `INativeWindowShowBackend` and `INativeWindowIconBackend`. `RPF.Presentation.WindowStartupPlacement` holds the startup calculation of WPF as a public static method.

How each member behaves:

- The window samples the native state and position in `PumpHost` and takes over only a change of the native value, so a request that the OS has not applied yet is not undone.
- Windows and macOS create the native window hidden, set its position, and only then show it, so the window never appears at a wrong position. `Left` and `Top` that are set win over the default position; a startup location other than `Manual` wins over `Left` and `Top`, as in WPF. The startup position is calculated with the outer size of the window and the work area of the monitor with the pointer (`CenterScreen`), or of the owner (`CenterOwner`, which stays inside the work area of the owner like WPF; an owner that is minimized or maximized centers on its monitor).
- `SizeToContent` follows `HwndSource`: the window is measured with infinity on the axes that follow the content, `Min` and `Max` limits apply, and the size is requested from the native window. A resize by the user (a client size that is neither the requested size nor the size before the request) and maximizing turn it off.
- `ShowActivated = false` together with `WindowState.Maximized` throws `InvalidOperationException` when the window is shown, as in WPF.

## What differs from WPF or does not work yet

- Wayland: a client cannot place a toplevel window, so the compositor chooses the position; `Left`, `Top` and `WindowStartupLocation` keep the values the application set and raise no `LocationChanged` for moves by the user. There is no protocol for showing a window without activation (activation is the compositor's decision), and the window icon needs the `xdg_toplevel_icon_v1` protocol, which is not implemented, so the icon comes from the desktop entry of the application id.
- macOS: `Icon` has no per-window equivalent; the image becomes the icon of the application in the Dock.
- `AllowsTransparency` is validated as in WPF: it cannot change once the window has a native window (`InvalidOperationException`), a transparent window must have `WindowStyle.None` (checked when the window is shown and when `WindowStyle` changes), and `ShowActivated = false` cannot be combined with `WindowState.Maximized`.
- `WindowStyle.ThreeDBorderWindow` and `ToolWindow` have no distinct native look on macOS (`ThreeDBorderWindow` is a plain title bar) and Wayland (the compositor draws every decoration). A tool window becomes a floating utility panel on macOS only when it is created as one; changing the style to or from `ToolWindow` after the window is shown is not applied there.
- On Windows a window with per-pixel alpha has no sizing border, because the system draws no frame for a layered window; `ResizeMode` then only controls the caption buttons of the window menu, and resizing is the job of `WindowChrome`.
- Wayland: `ShowInTaskbar` has no protocol. `ResizeMode.NoResize` and `CanMinimize` cannot remove the minimize button of a compositor decoration. Without `zxdg_decoration_manager_v1` (GNOME) the compositor draws no title bar, and RPF draws none either: client side decorations are not implemented.
- RPF `Width` and `Height` of a window are the size of its client area, not of the outer window, because the native client area is what the layout is measured against. Sizes that are passed to the native window are converted with the size of the frame.
- `WindowStartupLocation.CenterOwner` over an owner that is a native window (`WindowInteropHelper.Owner`) is not implemented; only an owner that is a `Window` centers.
- The monitor is chosen with the DPI scale of the window, so on a system whose monitors have different scales a position that lies on another monitor is approximate.

`TaskbarItemInfo` and `JumpList` reach the taskbar, the dock tile or the launcher through backends: see [shell integration](shell-integration.md). `GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` of `WindowChrome` are applied on Windows only: see [window chrome](window-chrome.md).

`WindowChrome`: `RPF.Presentation.WindowChromeHitTester` ports the hit test of `WindowChromeWorker` (an element with `IsHitTestVisibleInChrome` is client area, an element with `ResizeGripDirection` resizes, the caption height and the resize border give the rest, and the grip directions mirror in right-to-left windows). The host asks it for each press of the left button on a window that has a `WindowChrome` and, instead of passing the press to the content, starts the move or resize of the operating system. What is not ported: the removal of the standard frame (`WM_NCCALCSIZE`), the glass frame (`GlassFrameThickness`, `UseAeroCaptionButtons`, `NonClientFrameEdges`, `CornerRadius`), the system menu on a right click of the caption, the double click of the caption that maximizes, and the resize cursors on the borders. A window that has a `WindowChrome` and a standard frame therefore still shows its title bar; the usual use is `WindowStyle.None`.

The mouse cursor is described in `cursor.md`.

The checks used a scripted backend and recorded Wayland requests; nothing ran on a real Wayland compositor, and the macOS code compiles against the binding reference only.

Verified on Linux. Not verified on Windows or macOS.
