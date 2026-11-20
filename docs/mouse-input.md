# Mouse buttons and context menus

## What works

- The native window routes all five mouse buttons to the elements. The packet of a backend carries the host button identity: 1 left, 2 right, 3 middle, 4 XButton1, 5 XButton2 (`PointerButtonMapping`). A packet with another identity is ignored.
- Backends: Wayland maps `BTN_LEFT`, `BTN_RIGHT`, `BTN_MIDDLE`, `BTN_SIDE` (XButton1) and `BTN_EXTRA` (XButton2); Windows handles `WM_LBUTTON*`, `WM_RBUTTON*`, `WM_MBUTTON*` and `WM_XBUTTON*` (the button comes from `GET_XBUTTON_WPARAM`; the message is answered with TRUE); macOS handles `leftMouse*`, `rightMouse*` and `otherMouse*` with button number 2 as the middle button, 3 as XButton1 and 4 as XButton2.
- A press or release raises the WPF events in WPF order: `PreviewMouseDown`, then `PreviewMouseRightButtonDown` (right button only), `MouseDown`, `MouseRightButtonDown`; the same for releases. Middle and the extra buttons have no button specific events. `ChangedButton`, `ButtonState`, `ClickCount`, `Mouse.LeftButton`, `RightButton`, `MiddleButton`, `XButton1` and `XButton2` and the button properties of `MouseEventArgs` are correct while several buttons are held. Click counts follow the button: two quick right presses count 1 and 2, and a press of another button starts over.
- Only the left button starts and ends the gesture of a control (focus, capture, `Button` press and click, `Thumb` drag, text selection, window chrome drag). As in WPF a press of another button does not focus or capture an element, and it does not disturb a left press that is held. The release of another button is routed to the element under the pointer, or to the window when that element became disabled meanwhile, so the state of the mouse device never stays pressed.
- Any button dismisses the transient surfaces (popups, menus) that the left button dismisses.
- `UIElement.DispatchPointerPressed(Point, MouseButton)` and `DispatchPointerReleased(Point, MouseButton)` are additive overloads of the existing left-button methods (RPF only).
- Context menus: `ContextMenuService` raises `ContextMenuOpening` on the element under the mouse when an unhandled `MouseRightButtonUp` arrives (cursor position relative to that element) and opens its `ContextMenu` at the mouse position; `ContextMenuClosing` is raised when it closes. The menu key and Shift+F10 open it for the focused element next to the element.
- `TextBox`, `RichTextBox` and `PasswordBox` show a default menu with Cut, Copy and Paste when no menu was set (a menu set to `null` shows none), as `TextEditorContextMenu` does in WPF. The items run `ApplicationCommands.Cut`, `Copy` and `Paste` with the control as the command target. `TextBoxBase` and `PasswordBox` now answer these commands (class command bindings): cut and copy need a selection, cut and paste need a control that is not read-only and paste needs text on the clipboard; a `PasswordBox` allows only paste. A right click outside the selection puts the caret there first; a read-only control offers the menu only over a selection.
- A pen barrel tap, which the stylus pipeline promotes to the right mouse button, reaches the elements as the right button (see `docs/pen-and-touch-input.md`).

## What does not work

- The default menu has no spelling suggestions or reconversion items (WPF adds them for the spell checker and the input method).
- The default menu is placed at the mouse point with the standard popup placement; WPF places it relative to the control with offsets from the text layout. The selection highlight is not kept while the menu is open.
- `RichTextBox` enables Paste when the clipboard has text; WPF also enables it for other formats it can paste.
- Non-client double click messages are not handled (the left path does not handle them either); `WM_CONTEXTMENU` is not used, the menu comes from the right button release.
- The release of a non-left button is not captured to the element that received its press unless the element captures the mouse itself.

Verified on Linux. Not verified on Windows or macOS (the macOS backend compiles against the macOS reference assembly only).
