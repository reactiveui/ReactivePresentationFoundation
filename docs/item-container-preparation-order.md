# Item container preparation order

WPF links an item container to its item and adds it to the items host before it prepares it. RPF now does the same, for the
base `ItemsControl` path and for every control that shares `ItemContainerCoordinator` (`ListBox`, `ComboBox` drop-down,
`TabControl`, `MenuItem`, `TreeViewItem`, `DataGrid` and the others).

## What a container sees in `PrepareContainerForItemOverride`

- It is a visual child of the items host panel, so it finds its ancestors and its inherited values.
- `ItemsControl.ItemsControlFromItemContainer(container)` returns the items control.
- `ItemContainerGenerator.IndexFromContainer(container)` and `ItemFromContainer(container)` return its index and item.

This holds for the first generation, for items inserted in the middle of the source and for a replaced items source.
`ClearContainerForItemOverride` still receives the item and still sees the item context of the container.

## How the coordinator does it

`ItemContainerCoordinator.Update` stages the containers, then `AttachEntries` links every new entry (it joins the entries the
generator answers from) and inserts its container into the host at its index. `PrepareEntries` prepares the new containers (and
the reused ones when the presentation is refreshed). `CommitEntries` clears the entries that no longer have an item, removes their
containers and puts the containers in their final order.

If a preparation hook fails, the new containers are cleared and taken out of the host and of the entries again, so the committed
host is as it was before the update, as before.

## Consequences for ported code

A control no longer needs to prepare its containers a second time when `ItemContainerGenerator.StatusChanged` reports
`ContainersGenerated`. The ribbon still has such workarounds (`RibbonTabHeaderItemsControl`, `RibbonContextualTabGroupItemsControl`);
they are harmless and can be removed.
