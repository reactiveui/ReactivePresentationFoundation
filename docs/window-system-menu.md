# Window system menu

`SystemCommands.ShowSystemMenu(window, screenLocation)` shows the menu of the frame of a window at a screen location given in
device-independent units, as in WPF.

- **Windows.** When the host of the window exposes its handle (`IWin32WindowHost`) and the window has a menu of the operating
  system, that menu is shown and the chosen command is posted to the window, exactly as WPF does.
- **Linux, macOS, and Windows hosts without such a menu.** RPF shows a menu of its own at the same location with the window
  commands: Restore, Minimize, Maximize and Close. An item is enabled when its command applies:
  - Restore, when the window is not in its normal state;
  - Minimize, when `ResizeMode` is not `NoResize` and the window is not minimized;
  - Maximize, when `ResizeMode` is `CanResize` or `CanResizeWithGrip` and the window is not maximized;
  - Close, always.
- A window that is not shown has no menu, so nothing happens. WPF behaves the same for a window without a handle.

`SystemCommands.ShowSystemMenuCommand` is only a command; a window that wants it, such as `RibbonWindow`, binds it and calls
`ShowSystemMenu`.

## Limits

- The menu of RPF has no Move and Size items, because a host cannot start an interactive move or resize from the keyboard yet.
- The headers of the menu of RPF are English.
- The Windows path is written against the Win32 API and has not been run on Windows. The menu of RPF is verified on Linux.
  Nothing is verified on macOS.
