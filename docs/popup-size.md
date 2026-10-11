# Popup size

`Popup.Width`, `Height`, `MinWidth`, `MinHeight`, `MaxWidth` and `MaxHeight` constrain the child of a popup, as in WPF.

- The root of the surface the popup shows (the equivalent of the `PopupRoot` of WPF) takes the six values from the popup when
  the surface is opened and whenever one of them changes while the popup is open. The child is measured and arranged through
  that root, so a child that stretches fills the width and height of the popup, and a child that asks for more than
  `MaxWidth` or `MaxHeight` is held to them.
- The placement of the popup uses the size of that root, so the surface has the size the popup asks for and not only the size
  its child asks for.
- Changing one of the values of an open popup places the surface again.
- The popup itself takes no space in the layout of its parent, whatever these values are: as in WPF its `Visibility` is always
  `Collapsed` (the default, and what any other value is coerced to), so `IsVisible` of a popup is false while its surface shows.

Verified on Linux. Not verified on Windows or macOS.
