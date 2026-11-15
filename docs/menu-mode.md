# Menu mode

`MenuBase` tracks menu mode as WPF does. The members keep the names of WPF: `IsMenuMode`, `OpenOnMouseEnter`, `CurrentSelection`,
`InternalMenuModeChanged`, `KeyboardLeaveMenuMode`, `PushMenuMode`, `PopMenuMode`, `RestorePreviousFocus`; `Menu` has
`OnEnterMenuMode`, `SetupMainMenu` and `CleanupMainMenu`. All are internal or private, as in WPF.

## Entering

A menu enters menu mode when an item takes the keyboard focus, when a pointer presses an item, when a submenu opens, and when the
keyboard navigates in it. The element that had the focus is remembered. The menu mode started with the keyboard (focus, Alt, F10, arrow
keys) does not open top-level items on hover; the one started with the mouse does (`OpenOnMouseEnter`). If the menu has a
presentation source, the input manager is told with `PushMenuMode`.

A main menu (`Menu.IsMainMenu`) also enters menu mode when Alt is pressed and released on its own, or F10 is pressed, in the window of
the menu: it focuses its first enabled item. This is `MenuModeKeyboard`, which follows the input manager of the thread; WPF does it
in `KeyboardNavigation`, which RPF leaves unchanged here. Menus are held weakly.

## Leaving

Menu mode ends when the menu dismisses (Escape on the menu or its top-level item, a click on a leaf item, a click on an open top-level
header, input outside the open popup, the focus moving to an element outside of the menu, Alt or F10 in the menu). Leaving closes the
open submenus, clears the selection, pops the menu mode of the input manager, and gives the keyboard focus back to the element that had it
before, if the focus is still in the menu. Escape in a submenu first closes it and keeps menu mode, as in WPF.
