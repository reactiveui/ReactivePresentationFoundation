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
| `WM_NCRBUTTONUP` | answered for `HTCAPTION`: the system menu opens at the pointer through `TrackPopupMenuEx` with `TPM_RETURNCMD`, and the chosen command is posted as `WM_SYSCOMMAND`, as `_HandleNCRButtonUp` of WPF does. `WindowsSystemMenuUpdater` does it behind `IWindowsSystemMenuApi`. |
| `WM_WINDOWPOSCHANGED` (the rounded region) | answered: unless `SWP_NOSIZE` is set and while glass is off, `CornerRadius` becomes the window region, as `_SetRoundingRegion` of WPF does (see below). |
| `WM_SIZE`, `WM_WINDOWPOSCHANGED` and applying the frame (system menu items) | answered as `_UpdateSystemMenu` of WPF does: `SC_RESTORE`, `SC_MOVE`, `SC_SIZE`, `SC_MINIMIZE` and `SC_MAXIMIZE` are enabled or disabled from the window state and `WS_MINIMIZEBOX`, `WS_MAXIMIZEBOX` and `WS_THICKFRAME`, with `WS_VISIBLE` removed around the calls so the caption is not redrawn. `SIZE_MAXIMIZED` is taken as the maximized state, as in WPF. The decision table is `WindowsSystemMenuTable` and compiles everywhere; the calls are `Win32SystemMenuApi`. |

The backdrop of a window (`WindowBackdropManager`) shares the frame with the chrome: a window with a custom frame and a backdrop extends the glass over the whole window, and removing the backdrop updates the frame again. See [ThemeMode](theme-mode.md#backdrop-and-dark-title-bar).

Members:

- `GlassFrameThickness`: `DwmExtendFrameIntoClientArea` with the thickness in device pixels, rounded up on each side. A negative thickness (`GlassFrameCompleteThickness`) extends the glass over the whole window. For an edge in `NonClientFrameEdges` the glass is thinner by the sizing border, never below zero. The glass is only extended while the desktop composition is on. The pixels that the application leaves transparent show the glass, so the background of the window and its content have to be transparent there, as in WPF; WPF also sets the background colour of its composition target, which RPF has no counterpart for.
- `NonClientFrameEdges`: see `WM_NCCALCSIZE`. As `_FixupTemplateIssues` of WPF does, the root element of the template of the window gets a negative margin of the border that the host keeps on each flagged edge (`WindowChromeTemplateFixup`), so layout coordinates stay window coordinates. The host supplies the border through `IWindowChromeFrameHost`. The fix-up runs when the chrome is applied, on `SourceInitialized`, and after a change of the template or the flow direction; a chrome taken off gives the margin back. WPF waits for the template with `ApplyTemplate` in the same way.
- `CornerRadius`: the window region. When glass is off, the window is not maximized and the radii are the same, one rounded rectangle is the region (`CreateRoundRectRgn` with the radius scaled to device pixels, rounded up, and one extra pixel on the right and bottom); different radii give four rounded rectangles that reach into the middle of the window and are combined with `RGN_OR`. A radius is clamped to half of the shortest side. A maximized window gets the work area of its monitor as its region, so the border the system removes does not overhang. Glass or taking the chrome off removes the region. The region is set when the position changes with a size change (`WM_WINDOWPOSCHANGED`) and whenever the frame state is updated. The planning (`WindowsRoundingRegion`) calls nothing of the system and is tested; the calls are behind `IWindowsRegionApi`, which a test replaces.
- `UseAeroCaptionButtons`: see `WM_NCHITTEST`. With false, or without glass, the regions of the chrome decide and the system buttons are not hit testable.
- A maximized window with a chrome is as large as the window rectangle that the system gives it, which overhangs the work area by the sizing border; the window region of a maximized window cuts it to the work area (see `CornerRadius`). The template of the window can still compensate, as in WPF.
- Taking the chrome off a window withdraws the glass and lets the system draw the standard frame again.

## macOS

`GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` have no effect: AppKit has no non-client area that an application can change, and the title bar of a titled window is drawn by AppKit. A window without a title bar (`WindowStyle.None`) has no frame to extend or to keep. Moving a window from its caption and resizing it from a border work through `performWindowDrag` and the edge resize described in [macOS host](macos-host.md).

## Wayland

`GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` have no effect. A Wayland client has only client-side decorations, or server-side decorations that the compositor draws and the client cannot change (`zxdg_toplevel_decoration_v1`), so there is no frame of the system for the client to keep or to extend. The caption and the resize borders of the chrome start `xdg_toplevel.move` and `xdg_toplevel.resize`.

## Not verified

The Windows code compiles and its arithmetic is tested on Linux (`WindowsChromeFrameTests`, `WindowsRoundingRegionTests`, with the region calls replaced by a fake); the messages were never run on Windows, so how the window manager draws the glass, the caption buttons and the shadow, and how the first frame calculation behaves for a window that is created with a chrome, are as documented by Microsoft and not observed. The behaviour of WPF was taken from `WindowChromeWorker.cs` and `WindowChrome.cs` of dotnet/wpf v11.0.0 and, for the negative margins that extend the glass over the whole window and for handling `WM_DWMCOMPOSITIONCHANGED`, the Microsoft Learn page "DwmExtendFrameIntoClientArea function (dwmapi.h)". The other Win32 behaviour is taken from the upstream source only.

## Composition background

WPF sets the background colour of the composition target to transparent when a window has a backdrop or extended glass (`WindowBackdropManager`), and back to `SystemColors.WindowColor` when it is removed; `Window.Background` is painted on top. RPF asks the backend (`INativeWindowBackdropBackend.ShowsBehind`) before each frame: the frame is cleared to transparent and presented with alpha when the window allows transparency or something shows behind it (Windows: a backdrop or extended glass; macOS: a clear window or the visual effect view; Wayland: a window that presents with alpha), else it is cleared to `SystemColors.WindowColor`. A window background that is opaque still hides the backdrop.

Verified on Linux. Not verified on Windows or macOS. The system menu code and the Windows and macOS composition paths compile (macOS against the reference assembly) and the Windows decisions are tested with fakes; they were not run on those systems.
