# WindowChrome

`System.Windows.Shell.WindowChrome` describes the non-client area of a window. This page says which of its members reach the native window of each host. The caption height, the resize border thickness, `IsHitTestVisibleInChrome` and `ResizeGripDirection` are answered by the framework (`WindowChromeHitTester`) for every host; the other members need a native frame and only Windows has one that applications can change.

## What every host does

- A press on the caption, on a resize border or on an element with a `ResizeGripDirection` is hit tested by the framework (`WindowChromeHitTester`, a port of `_HitTestNca` and `_GetHTFromResizeGripDirection`), and `PlatformWpfWindow` then starts the native move or the native resize: `WM_NCLBUTTONDOWN` with `HTCAPTION` or `HTLEFT` to `HTBOTTOMRIGHT` on Windows, `performWindowDrag` and the edge resize of `MacEdgeResize` on macOS, `xdg_toplevel.move` and `xdg_toplevel.resize` on Wayland. An element with `IsHitTestVisibleInChrome` wins over the caption and the borders. `ResizeGripDirection` is mirrored for `FlowDirection.RightToLeft`. All three hosts implement the move and the resize, so these two attached properties work on every host.
- A change of the `WindowChrome` of a window, and a change of `GlassFrameThickness`, `NonClientFrameEdges`, `CaptionHeight` or `CornerRadius` of the chrome (the properties that WPF repaints for), makes the window apply its chrome to the native window again (`IWindowChromeHost.UpdateNativeChrome`). `ResizeBorderThickness` and `UseAeroCaptionButtons` do not, as in WPF. The window forgets the old chrome when another one is set.
- `SacrificialEdge` is not a member of WPF 11.0.0: it was the name of `NonClientFrameEdges` in the Windows Shell library that WPF took the class from, so there is nothing to add.

## Windows

The host answers the frame messages of `WindowChromeWorker` for a window that has a `WindowChrome` (`WindowsWindow.Frame.cs`, with the arithmetic in `WindowsChromeFrame`). Like WPF it makes the whole window the client area, so the system draws no caption and no border; the thin frame, the shadow and, with glass, the caption buttons are drawn by the desktop window manager.

| Message of `WindowChromeWorker` | RPF Windows host |
| --- | --- |
| `WM_NCCALCSIZE` | answered: the client rectangle is the window rectangle, except for the edges in `NonClientFrameEdges`, which keep the sizing border (`SM_CXSIZEFRAME` + `SM_CXPADDEDBORDER` at the DPI of the window). The result is zero for one rectangle and `WVR_REDRAW` for the parameter block. The creation size and the frame size that `SizeToContent` and `Width` and `Height` use follow the same rule. |
| `WM_NCHITTEST` | answered: an element with `IsHitTestVisibleInChrome` or a `ResizeGripDirection` decides first; then, when `UseAeroCaptionButtons` is true, glass is on and `GlassFrameThickness` is not empty, `DwmDefWindowProc` gets the message and its answer wins when it is not zero; then the regions of `WindowChromeHitTester` become `HTCLIENT`, `HTCAPTION` or `HTLEFT` to `HTBOTTOMRIGHT`. Coordinates are relative to the window rectangle in device-independent units, as in WPF. The press on the caption therefore reaches the system as a non-client press, which gives native move, double click to maximize and the system menu. |
| `WM_NCACTIVATE` | answered: `DefWindowProc` with `lParam` -1, so the system does not draw over the caption. |
| `WM_SETTEXT`, `WM_SETICON` | answered: the default handling runs with `WS_VISIBLE` removed, so the caption is not redrawn. |
| `WM_DWMCOMPOSITIONCHANGED` | answered: the glass is extended or withdrawn and the frame is calculated again. |
| `WM_NCRBUTTONUP` | not intercepted: `DefWindowProc` opens the system menu for `HTCAPTION`. WPF emulates it by calling the system menu itself. |
| `WM_SIZE`, `WM_WINDOWPOSCHANGED` (system menu items and the rounded region) | not ported. WPF enables and disables the items of the system menu itself so that the caption is not redrawn, and sets a rounded window region from `CornerRadius` when glass is off. RPF leaves the system menu to the system and sets no region, so `CornerRadius` has no effect on the native window. |

Members:

- `GlassFrameThickness`: `DwmExtendFrameIntoClientArea` with the thickness in device pixels, rounded up on each side. A negative thickness (`GlassFrameCompleteThickness`) extends the glass over the whole window. For an edge in `NonClientFrameEdges` the glass is thinner by the sizing border, never below zero. The glass is only extended while the desktop composition is on. The pixels that the application leaves transparent show the glass, so the background of the window and its content have to be transparent there, as in WPF; WPF also sets the background colour of its composition target, which RPF has no counterpart for.
- `NonClientFrameEdges`: see `WM_NCCALCSIZE`. WPF additionally moves the root element of the template by the negative border so that layout coordinates stay window coordinates; RPF does not, so on a flagged edge the layout starts inside the client area and the hit test point is relative to the window rectangle, which differs from layout coordinates by that border.
- `UseAeroCaptionButtons`: see `WM_NCHITTEST`. With false, or without glass, the regions of the chrome decide and the system buttons are not hit testable.
- A maximized window with a chrome is as large as the window rectangle that the system gives it, which overhangs the work area by the sizing border. WPF has the same behaviour and the template of the window compensates; RPF does not.
- Taking the chrome off a window withdraws the glass and lets the system draw the standard frame again.

## macOS

`GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` have no effect: AppKit has no non-client area that an application can change, and the title bar of a titled window is drawn by AppKit. A window without a title bar (`WindowStyle.None`) has no frame to extend or to keep. Moving a window from its caption and resizing it from a border work through `performWindowDrag` and the edge resize described in [macOS host](macos-host.md).

## Wayland

`GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` have no effect. A Wayland client has only client-side decorations, or server-side decorations that the compositor draws and the client cannot change (`zxdg_toplevel_decoration_v1`), so there is no frame of the system for the client to keep or to extend. The caption and the resize borders of the chrome start `xdg_toplevel.move` and `xdg_toplevel.resize`.

## Not verified

The Windows code compiles and its arithmetic is tested on Linux (`WindowsChromeFrameTests`); the messages were never run on Windows, so how the window manager draws the glass, the caption buttons and the shadow, and how the first frame calculation behaves for a window that is created with a chrome, are as documented by Microsoft and not observed. The behaviour of WPF was taken from `WindowChromeWorker.cs` and `WindowChrome.cs` of dotnet/wpf v11.0.0 and, for the negative margins that extend the glass over the whole window and for handling `WM_DWMCOMPOSITIONCHANGED`, the Microsoft Learn page "DwmExtendFrameIntoClientArea function (dwmapi.h)". The other Win32 behaviour is taken from the upstream source only.

Verified on Linux. Not verified on Windows or macOS.
