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

## Closed

- The strings of the ribbon (the command texts, the menu texts, the messages of exceptions, the key tip letters of the quick access toolbar) follow
  `CultureInfo.CurrentUICulture`, with the neutral text of WPF as the fallback. The translations of the 13 languages WPF 11.0.0 ships (cs, de, es,
  fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans, zh-Hant) are compiled into `RibbonStrings.Localized.cs` from the `xlf` files of WPF, so no satellite
  assembly and no reflection is needed. A region of a language finds the language through the parent cultures (`fr-CA` gives `fr`).
  The messages of `RibbonControlLength` use them, as in WPF.
- `RibbonTextBox` runs its command on the key down event and does not pass the event to the base class, as WPF, which passes it to the
  `OnKeyUp` of its base class (an empty method). The text box edits through command bindings, so nothing was lost.
- The text search of the ribbon forgets what was typed after twice the double click time of Windows (`GetDoubleClickTime`); the other desktops
  have no such setting in RPF and use 500 ms, so 1000 ms.
- The tab headers panel gives every header its default padding before the first measure of a pass, as WPF does.
- The key tip beep goes through the internal `RibbonHelper.BeepAction`, whose default plays `MessageBeep` on Windows and does nothing on the
  other desktops.
- The rectangles behind the items of the popups of the second and third level of a split application menu item have no size and no fill. This is
  what WPF does as well: their bindings name borders (`PopupBorder`, `PopupOverlayBorder`) that the template of these levels does not have.

## Still open

- `RibbonWindowSmallIconConverter.ConvertBack` throws `NotSupportedException`, WPF throws `NotImplementedException`. The analyzers of the
  repository reject `throw new NotImplementedException` and no suppression is allowed.
- The theme name is read from uxtheme.dll on Windows (`SystemParameters.UxThemeName`, as in WPF); on Linux and macOS it is `Aero`, which makes the ribbon use its Aero look.
- The drop down of a `RibbonMenuItem` is restricted to the work area of the monitor of its target and that of a `RibbonMenuButton` to the whole monitor, as in WPF, through `IPopupWindowHost.TryGetMonitor` (see `popup-placement.md`). A host that does not know its monitors (and a Wayland window, whose compositor places the popup) gives its work area for both. The width of the popup of a minimized ribbon is cut at the work area.
- `RibbonTextBox` has no rectangles behind its text for ClearType. WPF has them only in the XAML of its style: a canvas of 0 by 0 with two rectangles (filled with the background of the ribbon and of the text box, by element name bindings) in the content template of the implicit scroll viewer, whose grid has `ClearTypeHint` enabled. RPF keeps `ClearTypeHint` on the visual but no renderer reads it, so the rectangles would paint the two backgrounds a second time and change nothing that is drawn; they are left out.
- The peer of the tab has `GetVisibleBoundingRectCore` (internal, as the `RIBBON_IN_FRAMEWORK` build of WPF has it): the visible rectangle of the header while the tab is not selected. `AutomationPeer.GetVisibleBoundingRect` is the bounding rectangle in RPF unless a peer overrides it; the clipping of a bounding rectangle by the clips of the ancestors that WPF's `UIElementAutomationPeer` does is not ported, so the override makes no difference to the rectangle a client sees today.

Verified on Linux. Not verified on Windows or macOS.
