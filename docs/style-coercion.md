# Style produced by a coerce callback

A type can give its elements a style by coercing `FrameworkElement.StyleProperty`, as WPF does for the tab header of the ribbon
(`RibbonTabHeader.CoerceStyle`, driven by `Ribbon.TabHeaderStyle` and `RibbonTab.HeaderStyle`). The coerce callback receives the style
found for the element (the one that was set, or else the implicit style) and returns the style to use.

## What happens

- The effective value of the style property is the coerced one. `Style` is `GetValue(StyleProperty)`, as in WPF, and no longer asks the
  callback again.
- The style an element applies is the effective value of the style property. A resource refresh publishes the style it found as the
  base value of the property, so that the engine coerces it, and then applies what the engine settled on. It does not evaluate the
  callback itself.
- `DependencyObject.CoerceValue` raises the property changed callback and `OnPropertyChanged` with the old and the new effective value
  when the coerced value differs, and nothing when it does not. A coerce callback that returns `DependencyProperty.UnsetValue` keeps the
  old value. This is covered by tests of WindowsBase.
- A property changed callback may coerce the same property again (the ribbon does, in `OnNotifyPropertyChanged`, to transfer a value
  from the tab and the ribbon). While an attempt delivers its change, a nested attempt that only accepts the value the first one
  committed no longer takes away the notification of the first one. Before, `OnPropertyChanged` of the first change was skipped, so the
  element never applied the style it had just received. A nested attempt that changes the value still replaces the older one.

## What does not

- `FrameworkContentElement` keeps its own style handling and is not changed.
- The style of an element that was never refreshed is applied by the first read of any property, as before.

Verified on Linux. Not verified on Windows or macOS.
