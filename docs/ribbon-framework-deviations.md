# Ribbon deviations that came from the framework

What was checked against WPF 11.0.0 and what changed.

- Clearing the selection of a `RibbonGallery` from code (`SelectedItem = null`) now empties the selection box of a combo box that is
  not editable. The gallery cleared its selected item with `InvalidateProperty` from inside the coerce callback of that same property,
  which gives the old value until the callback returns (the shipped WPF ribbon assigns the properties instead). The gallery now sets the
  current value to null, which a read inside the callback sees at once (`CoerceCallbackNestedWriteTests`). The property engine is
  unchanged: a nested local or current write inside a coerce callback is read back as written.
- `RibbonMenuItem` no longer derives its role (`MenuRole`, `HasHeaderRole`, `HasLeafRole`): the ribbon and its automation peers use
  `MenuItem.Role`, which the menu item keeps up to date. As in WPF, `RibbonMenuButton` is a `Menu`, so its items are top level items,
  and the items of a `RibbonContextMenu` or of a menu item are submenu items.
- Keyboard focus inside a popup counts as keyboard focus within the owner (menu button, combo box, filter menu button). Tests in a shown
  window cover the menu button, the combo box (the choice is not committed while an element of the popup has the focus, and is committed
  when the focus leaves both) and the foreground triggers of the filter menu button.
- Routed events raised on an item in the open popup of a menu button reach the button.
- The drop down of a menu button puts the button in menu mode: see [menu-mode.md](menu-mode.md).
- The tab header items control and the contextual tab group items control no longer prepare their containers again when the generator is
  done: the containers are attached and linked to their items before they are prepared, as in WPF.

The style of a tab header follows `RibbonTab.HeaderStyle` and `Ribbon.TabHeaderStyle` through the coerce callback of `Style`, as in WPF:
`RibbonTabHeader.Style` returns the style that was transferred, the header applies it, and it survives layout and resource changes. The
framework fix is described in [style-coercion.md](style-coercion.md).

Verified on Linux. Not verified on Windows or macOS.
