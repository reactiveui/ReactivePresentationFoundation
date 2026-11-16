# Window properties that reach the native window

## What works

| Member | Windows | macOS | Linux (Wayland) |
| --- | --- | --- | --- |
| `Window.WindowState` to the OS (Minimized, Maximized, Normal) | `ShowWindow` with `SW_MINIMIZE`, `SW_MAXIMIZE`, `SW_RESTORE` | `miniaturize`, `deminiaturize`, `zoom` | `xdg_toplevel.set_minimized`, `set_maximized`, `unset_maximized` |
| `Window.WindowState` from the OS (title bar buttons, shortcuts) | `IsIconic` and `IsZoomed`, sampled each pump | `isMiniaturized` and `isZoomed`, sampled each pump | `maximized` state of the `configure` event; Minimized is inferred from the request until the next activation, because the protocol reports no minimized state |
| State set before `Show` | applied right after the native window is shown | same | same |
| `Window.DragMove()` | `ReleaseCapture` and `WM_NCLBUTTONDOWN` with `HTCAPTION` while the left button is down | `performWindowDrag` with the latest press event | `xdg_toplevel.move` with the seat and the serial of the press |

The framework side is `RPF.Presentation.IWindowStateHost` (an RPF addition); `PlatformWpfWindow` implements it over the optional backend interface `INativeWindowStateBackend`. The window samples the native state in `PumpHost` and takes over only a change of the native state, so a request that the OS has not applied yet is not undone. The mouse cursor is described in `cursor.md`.

## What does not work yet

`Left` and `Top` round trip, `WindowStartupLocation` beyond what existed, `SizeToContent`, `ShowActivated`, `Icon` beyond the application icon, `WindowStyle`, `ResizeMode`, `ShowInTaskbar`, `AllowsTransparency`, `TaskbarItemInfo` and `WindowChrome` still have no effect on the native window. Wayland has no API for a client to position a top-level window, so `Left` and `Top` cannot work there.

Verified on Linux (unit tests with a scripted backend and recorded Wayland requests). Not verified on Windows or macOS, and not on a real Wayland compositor.
