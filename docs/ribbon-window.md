# RibbonWindow

`System.Windows.Controls.Ribbon.RibbonWindow` is a `Window` whose default template draws the frame, the caption and the caption buttons itself, so that a ribbon can overdraw the non-client area. It is ported from dotnet/wpf v11.0.0 (`RIBBON_IN_FRAMEWORK` branch).

## Behavior

- Template parts: `PART_Icon` (`Image`) and `PART_ClientAreaBorder` (`Border`). The default template also names `PART_RootContentPresenter` (inside an `AdornerDecorator`), the four caption buttons (`PART_MinimizeWindowButton`, `PART_RestoreWindowButton`, `PART_MaximizeWindowButton`, `PART_CloseWindowButton`), `WindowResizeGrip` and the frame borders.
- The class binds the system commands minimize, maximize, restore, close and show system menu. Minimize, maximize and restore can run unless the window is already in that state; close and the system menu can always run. Running them calls the matching `SystemCommands` method.
- A single left click on the icon runs the system menu command, a double click runs the close command, and a right click runs the system menu command with the mouse event as parameter, so that the menu opens at the pointer. A left click opens the menu in the top left corner of `PART_ClientAreaBorder`; without that part nothing opens.
- The `Title` metadata raises the internal `TitleChanged` event; `ChangeIconVisibility` (internal, called by the ribbon) shows or hides the icon.
- Triggers of the template: inactive window colors, restore button instead of maximize button while maximized, 18 wide caption buttons under high contrast, the default icon while `Icon` is null, and the resize grip while `ResizeMode` is `CanResizeWithGrip` and the window is normal.

## Limits and deviations

- The style is registered for the type `RibbonWindow` (as for the other ribbon controls) and `DefaultStyleKey` is `typeof(RibbonWindow)`, not WPF's `ComponentResourceKey`.
- The `WindowChrome` of the default style is one frozen instance shared by all windows (WPF creates one per window with `x:Shared="False"`). RPF's `WindowChrome` only records its values, and a window that wants other values sets its own chrome.
- The caption gradients are computed from the system colors when the template is created and each time the window becomes inactive; they do not follow a later change of the system colors for a window that stays in the same state.
- The default icon is embedded in the assembly as `DefaultSystemIcon.png` instead of a pack URI resource.
- Only the classic template exists, as in the WPF dictionary. The Windows-only right-to-left double click workaround is not part of the framework branch and is not ported.
- On Windows the system menu is the one of the operating system; elsewhere it is the menu of RPF (see `window-system-menu.md`). Nothing was run on macOS or on Windows hosts.
