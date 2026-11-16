# Mouse cursor

`Mouse.SetCursor`, `Mouse.OverrideCursor`, `Mouse.UpdateCursor`, `FrameworkElement.Cursor`, `FrameworkElement.ForceCursor` and the `QueryCursor` routed event now change the pointer shape of the native window.

## Routing (as WPF)

- The element that captured the mouse, or else the deepest hit-testable element under the pointer, receives a bubbling `Mouse.QueryCursor` event whose `Cursor` starts as `Cursors.Arrow`.
- `FrameworkElement` and `FrameworkContentElement` answer the query from `Cursor` when the event is not handled yet, or when `ForceCursor` is true (class handler registered with `handledEventsToo`, as `FrameworkElement.OnQueryCursorOverride`).
- `Mouse.OverrideCursor` wins over every element. `Mouse.SetCursor(null)` hides the pointer (`Cursors.None`), as in WPF.
- Changing `Cursor` or `ForceCursor` on the element under the pointer, and setting `OverrideCursor`, re-queries at once.
- `TextBoxBase` (TextBox, RichTextBox) and `PasswordBox` show `Cursors.IBeam` except over a scroll bar. `GridSplitter` shows `SizeWE` or `SizeNS` for its axis when `Cursor` was not set.

## Native contract (RPF addition)

- `RPF.Presentation.ICursorWindowHost.SetCursor(CursorType, byte[]?)` is implemented by `PlatformWpfWindow`; `RPF.Presentation.WindowCursorRouter` does the query for a hit visual.
- `INativeCursorBackend.SetCursor(handle, type, customCursorBytes)` is an optional capability of a native backend. The host sends a cursor only when it changes; the backend re-applies it when the pointer enters the window.

## Platforms

| Platform | Predefined cursors | Cursor loaded from a file or stream |
| --- | --- | --- |
| Windows | `LoadCursor` with the ids WPF uses (`IDC_*` and the OEM ids for pen, scroll and ArrowCD), applied on `WM_SETCURSOR` for `HTCLIENT` and at once while the pointer is inside | `LoadImage` from a temporary file (`.cur` and `.ani`) |
| macOS | `NSCursor` standard cursors, re-applied on every pointer move; no public busy, diagonal resize or pen cursor, so arrow or crosshair are used; `Cursors.None` hides with `NSCursor.Hide` | not implemented (arrow) |
| Linux (Wayland) | `wp_cursor_shape_manager_v1` (`set_shape` with the pointer enter serial, re-sent on every enter); `Cursors.None` uses `wl_pointer.set_cursor` with no surface | not implemented (arrow) |

Wayland mapping: SizeAll to `move`, SizeNS/SizeWE/SizeNESW/SizeNWSE to the matching resize shapes, Scroll* to the directional resize shapes and `all_scroll`, AppStarting and ArrowCD to `progress`, Pen to `crosshair`, UpArrow to `default`.

A Wayland compositor without the cursor shape protocol keeps the cursor it chooses (themed cursor images through `wl_cursor` need libwayland-cursor or an Xcursor theme loader, which is not implemented).

Verified on Linux (unit tests with recorded Wayland bytes, a fake backend and routing tests). Not verified on Windows, macOS or a real Wayland compositor.
