# UI virtualization

`VirtualizingStackPanel` realizes item containers on demand when it hosts the items of an `ItemsControl`: only the items in the
viewport and its cache get a container, and the others are removed or recycled as the panel scrolls, as in WPF.

The theme template of `ListBox` (see [theme styles](theme-styles.md)) supplies a scroll viewer around its items presenter, and the scroll viewer takes the attached scroll settings of the list from its templated parent. A custom control template can replace this host. A list box that is not in a tree has not looked up its theme style and so has no template; it then shows its items in the layout of RPF without a scroll viewer.

## Design: how the on-demand path sits next to the container coordinator

RPF realizes item containers through `ItemContainerCoordinator`, which keeps the realized entries (item, container, source index)
of one items host. A non-virtualizing panel (`StackPanel`, `WrapPanel`, any custom panel, and a `VirtualizingPanel` that does not
generate) keeps the eager path: every refresh realizes a container for every item and the coordinator inserts, prepares, orders and
clears them.

A host that generates its containers itself (`VirtualizingStackPanel` and derived panels, while the items are not grouped) puts the
same coordinator in on-demand mode:

- A refresh only takes the new item snapshot, keeps the realized entries whose items are still present, prepares them again when the
  presentation changed, and clears the others. It realizes nothing.
- The panel drives the public `IItemContainerGenerator` contract: `GeneratorPositionFromIndex`, `StartAt`, `GenerateNext(out
  isNewlyRealized)`, `PrepareItemContainer`, `Remove`, `IRecyclingItemContainerGenerator.Recycle` and `RemoveAll` work on the
  realized entries of the coordinator, which stay sorted by item index. Generator positions are counted as in WPF: a realized item
  is `(n, 0)` where `n` is the number of realized items before it, an unrealized item is `(n - 1, i - p)` where `p` is the index of
  the last realized item before it.
- `GenerateNext` links a new (or recycled) container to its item; the panel inserts it into its children and then calls
  `PrepareItemContainer`, so a container is in the tree and linked before `PrepareContainerForItemOverride` runs, as on the eager
  path. `Remove` and `Recycle` call `ClearContainerForItemOverride`; recycled containers wait in a queue and are prepared again for
  their next item.
- Collection changes keep going through the coordinator's existing positional mapping (`RemoveMissing`), which moves realized
  entries and takes removed ones out of the host. The generator then reports `ItemsChanged` with WPF generator positions.

The code for this mode is in new files (`ItemContainerCoordinator.OnDemand.cs`, `ItemContainerGenerator.OnDemand.cs`,
`VirtualizingStackPanel.*.cs`), so the eager path is unchanged.

## What is virtualized

`VirtualizingStackPanel` as the items panel of an `ItemsControl` (for example a `ListBox` or `ListView` whose `ItemsPanel` is a
`VirtualizingStackPanel` and whose template shows the `ItemsPresenter` in a `ScrollViewer` with `CanContentScroll` set), in both
orientations, for a flat (ungrouped) list:

- Only the items in the viewport and its cache are realized. The cache is read from the items control:
  `VirtualizingPanel.CacheLength` (default 1, as in WPF) in `VirtualizingPanel.CacheLengthUnit` units. `Item` counts items,
  `Pixel` counts device-independent pixels, `Page` counts viewport lengths. When the unit is not set on a flat list the item unit
  is used, as the WPF items control coerces it.
- `ScrollUnit.Item`: offsets, extent and viewport count items; the first item in view is the integral offset.
  `ScrollUnit.Pixel`: offsets count pixels; the first item in view is found from the measured container lengths, with the uniform
  or average length for items not measured yet. When newly measured containers change the distance to the first item in view, the
  offset follows that item, so the content does not jump (the WPF anchoring result, computed directly).
- `VirtualizationMode.Standard`: containers that left the cache are removed (and `ClearContainerForItemOverride` is called) by a
  clean-up at `Background` dispatcher priority once more than two pages of extra containers are realized, as in WPF.
  `VirtualizationMode.Recycling`: containers outside the estimated new range are recycled at the start of the measure and reused,
  prepared again, for the new items; recycled containers left over are taken out of the panel at the end of the measure. The mode
  cannot change after the first measure (`InvalidOperationException`, as in WPF).
- A container is never cleaned up when it has keyboard focus within, is being brought into view, is its own item, has
  `VirtualizingPanel.IsContainerVirtualizable` false, or when a handler of `VirtualizingStackPanel.CleanUpVirtualizedItem` sets
  `Cancel`.
- `IScrollInfo`: extent, viewport, offsets, line, page and wheel scrolling, `MakeVisible`, `BringIndexIntoView` (realizes the
  container and scrolls it into view), `GetItemOffset`; the panel tells its `ScrollOwner` when these change.
- `ListBox.ScrollIntoView` realizes an unrealized item through the panel. `ListBox` selection is kept by item, so
  `SelectedIndex`, `SelectedItem` and `SelectedItems` work for unrealized items, and a container shows its selection when it is
  realized. Home, End, Up, Down, Page Up and Page Down realize and focus their target; Page Down goes to the last item in view and
  then a page further, as in WPF.
- Every item is realized when `VirtualizingPanel.IsVirtualizing` is false, or when the panel has no scroll owner (an items control
  that is not in a scroll viewer gets an unlimited length).

## Default panels

As in WPF, the default items panel and the virtualization properties depend on the control:

- `ListBox` and `ListView` (which derives from it) host their items in a `VirtualizingStackPanel` (the `ItemsPanel` metadata of
  `ListBox`). They virtualize as soon as their template shows the items presenter in a scroll viewer whose `CanContentScroll` is
  true; without a scroll owner every item is realized.
- `DataGrid` hosts its rows in a `DataGridRowsPresenter` in `Recycling` mode. `VirtualizingPanel.IsVirtualizing` follows
  `EnableRowVirtualization` once that is set.
- `TreeView` and `TreeViewItem` do not virtualize by default (`IsVirtualizing` is false, the `TreeView` scroll unit is pixels).
  As in WPF, the trigger of the theme styles of both controls puts a `VirtualizingStackPanel` into the items panel while `IsVirtualizing` is
  true, and the trigger of the template of the tree view lets its scroll viewer scroll by content then. A tree view that is not in a tree has no
  theme style, and so keeps the stack panel. A tree view passes `IsVirtualizing`,
  `IsVirtualizingWhenGrouping`, `VirtualizationMode` and `ScrollUnit` on to its items at every level.
- `ComboBox` keeps the `StackPanel` of `ItemsControl`, as WPF does; set `ItemsPanel` to a `VirtualizingStackPanel` to virtualize
  the drop-down. The drop-down shows the host in the items presenter of the popup of the theme template, inside the scroll viewer `DropDownScrollViewer` with `CanContentScroll`, as in WPF (a template without `PART_Popup` gets a popup and a scroll viewer of the combo box), so the same on-demand path realizes only the items in view. Opening the
  drop-down scrolls the selected item into view, and selecting an item while it is open realizes its container. Closing it
  releases the containers.
- While the items are grouped the default `ScrollUnit` is `Pixel` (as the WPF items control coerces it), unless it was set.

A virtualizing items panel generates containers while it is measured. As in WPF, `ItemContainerGenerator.ContainerFromIndex`
of a list that was not laid out yet returns null.

## Differences from WPF

- The cache is realized in the same measure as the viewport. WPF realizes the viewport first and the cache in a second measure at
  `Background` priority.
- The standard clean-up is not time-sliced (WPF stops after 50 ms and continues later) and does not wait while the left mouse
  button is pressed.
- A reset of the items keeps the containers of items that are still present (the existing RPF matching); WPF clears every
  container on a reset. The panel then cleans up the ones outside the viewport as usual.
- A removal of several items at once is reported with `ItemUICount` 0.
- `VirtualizingPanel.GetCacheLengthUnit` on a flat items control still returns `Page` when the unit was not set; the panel uses
  the item unit then, which is the value WPF coerces the property to.
- Only `VirtualizingStackPanel` (and derived panels) realize on demand. Another `VirtualizingPanel` subclass gets every container
  from the items control, as a non-virtualizing panel does, so that existing custom panels keep working. The ribbon menu panel
  (`RibbonMenuItemsPanel`) opts out the same way, because its star layout measures every item.

## Grouping and hierarchy

- A grouped items control virtualizes while `VirtualizingPanel.IsVirtualizingWhenGrouping` is true (WPF default is false, as in the
  theme triggers that turn content scrolling off); with false every group and item is realized. The scroll unit is `Pixel` while grouped.
- The panel of the items control realizes the group items it needs and measures each with `HierarchicalVirtualizationConstraints`
  (the part of the viewport and the cache that fall on the group). `GroupItem` and `TreeViewItem` implement
  `IHierarchicalVirtualizationAndScrollInfo`: they report `HeaderDesiredSizes` (taken from the `PART_Header` element of the group
  template), `ItemDesiredSizes`, `ItemsHost`, `MustDisableVirtualization` and `InBackgroundLayout`. The nested
  `VirtualizingStackPanel` of a group realizes only the leaf items (or subgroups) its part of the viewport reaches.
- `TreeView` virtualizes when `VirtualizingPanel.IsVirtualizing` is true; its items virtualize recursively and expanding or collapsing
  an item realizes or removes its children.

## Not implemented yet

- Type-ahead: the RPF `ListBox` has no text search yet.

Verified on Linux. Not verified on Windows or macOS.
