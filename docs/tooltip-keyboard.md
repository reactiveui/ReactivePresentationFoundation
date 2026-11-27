# Keyboard tool tips

The tool tip of an element opens from the keyboard in two ways, as in WPF:

- **Keyboard focus.** When the element gets the keyboard focus and the most recent input came from the keyboard, its tool tip opens after
  `ToolTipService.InitialShowDelay` (at once within `BetweenShowDelay` of the previous tool tip). The attached
  `ToolTipService.ShowsToolTipOnKeyboardFocus` of the element decides first; when it is null the `ToolTip.ShowsToolTipOnKeyboardFocus` of the tool tip
  decides; a tool tip opens unless one of them is false. `ToolTipService.IsEnabled` and `ShowOnDisabled` apply as for the mouse.
- **Ctrl+Shift+F10.** The tool tip of the focused element opens at once, whatever device was used last, and the same keys close it again. The key is
  handled when the element has a tool tip.

A tool tip that the keyboard opened closes when the focus changes, after `ToolTipService.ShowDuration`, and when the Ctrl key is pressed and released
alone. It is placed below its element when its placement is `Mouse`. The pointer moving over an element without a tool tip does not close it; the
pointer moving over another element with a tool tip replaces it.

`ToolTipService.ToolTipOpening` and `ToolTipClosing` are raised on the element for every tool tip, from the mouse or the keyboard. A handler of the opening
event that sets `Handled` keeps the tool tip from opening.

Only elements (`UIElement`) are tool tip owners, as for the mouse. A `ContentElement` that has the focus does not open a tool tip.

Verified on Linux. Not verified on Windows or macOS.
