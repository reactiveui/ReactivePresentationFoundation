# UI Automation peers

This page records how the automation peers of RPF compare with WPF 11.0.0, and where RPF intentionally differs.

## Behaviour aligned with WPF

- `ButtonBaseAutomationPeer`: accelerator key and automation id come from a `RoutedCommand` (`RoutedUICommand.Text`, `RoutedCommand.Name`); the name falls back from the base name to the content text without its access-key marker, then to the command text.
- `FrameworkElementAutomationPeer`: automation id falls back to `Uid` then `Name`; help text falls back to the tool tip.
- `MenuItemAutomationPeer`: the patterns follow the item role (Invoke for leaf items, ExpandCollapse for headers, Toggle for checkable items); the access key is reported with the `Alt+` prefix; position and size in set skip separators; children of a submenu are only reported while it is open. The three providers are explicit interface implementations.
- `ComboBoxAutomationPeer`: Value is only offered while the box is editable; the editable text box is the first child; focus goes to the text box when editable. Providers are explicit.
- `ProgressBarAutomationPeer`: the range-value provider is explicit and read-only; the pattern is not offered while the bar is indeterminate.
- `ScrollViewerAutomationPeer`: not a control element when the viewer is part of a control template, unless that template parent is a content presenter.
- `WindowAutomationPeer`: `IsDialog` is true for a modal dialog unless `AutomationProperties.IsDialog` is set locally.
- `StatusBarAutomationPeer`, `TextBlockAutomationPeer` (hyperlink children), `FlowDocumentPageViewerAutomationPeer`, `DocumentAutomationPeer` (bounds, clickable point, off-screen), `SliderAutomationPeer` (clickable point) and the data grid item peers report what the WPF peers report.
- Control types and class names were corrected where they differed: toggle button class `Button`, media element and 3D viewport are `Custom`, frame is `Pane`, label class `Text`, generic root class `Pane`, table cell is `Custom`; peers whose WPF class name is the owner type name report `Owner.GetType().Name`.
- Selector peers raise the selection, add-to-selection, remove-from-selection and invalidated events, and the `IsSelected` property change of the affected items, when a client listens.
- Menu item, combo box and progress bar peers raise the expand/collapse, toggle state, value and range property changes.

## RPF additions and differences

- Bounding rectangles are relative to the window, not to the screen.
- Peers that WPF leaves with the base class name report `Owner.GetType().Name`; `ItemsControl` is reported as a list with class name `ItemsControl`; slider and progress bar report their orientation.
- Some peers implement provider interfaces implicitly where WPF implements them explicitly. They are still reachable through the interface.

## Not covered

- Raisers that depend on `MenuBase`, `Popup`, `TextBox` and `DataGrid` control code (menu opened/closed, tool tip opened/closed, text box value and read-only changes, data grid cell value changes) are not wired.
- Window bounds are not in screen coordinates.

Verified on Linux. Not verified on Windows or macOS.
