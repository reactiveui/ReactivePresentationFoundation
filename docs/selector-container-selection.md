# Selector container selection

A class derived from `Selector` keeps the selection and the `Selector.IsSelected` flag of its item containers in step, for any
kind of container, as in WPF:

- The container of the selected item has `IsSelected` set, and every other container has it cleared. The flag is written as a
  current value, so a binding or a style on the container stays in place.
- A container of the selector that raises `Selector.Selected` selects its item; the container of the selected item that
  raises `Selector.Unselected` clears the selection. Both events are marked handled by the selector they belong to. A
  container raises these events from its own `IsSelected` change, as `ListBoxItem`, `TabItem` and `RibbonTab` do.
- A container that is generated while its item is selected is marked when it is prepared. An item that is its own container
  and already has `IsSelected` set becomes the selection when it is added.
- The flag of a generated container is cleared when its item leaves the selector.

Only containers that exist are touched when the selection changes; changing the selection does not generate containers.

`ListBox`, `ComboBox`, `TabControl` and `MultiSelector` (with `DataGrid`) keep the flags of their containers themselves, as
before.

Verified on Linux. Not verified on Windows or macOS.
