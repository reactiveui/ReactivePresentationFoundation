# Hierarchical data templates and container preparation

Verified on Linux. Not verified on Windows or macOS.

## What works

A `TreeView`, a `TreeViewItem`, a `Menu`, a `MenuItem`, a `ToolBar` or any other `HeaderedItemsControl` that is the container of a data item
prepares itself as WPF does (`HeaderedItemsControl.PrepareHeaderedItemsControl`, `PrepareHierarchy`):

- The data item becomes the `Header`, unless the application set a header on the container (for example with an item container style). The
  `DisplayMemberPath` of the parent gives the header value instead of the item.
- `HeaderTemplate`, `HeaderTemplateSelector` and `HeaderStringFormat` come from the `ItemTemplate`, `ItemTemplateSelector` and
  `ItemStringFormat` of the parent. A value that was assigned from the parent is cleared again when the container is cleared; a value that
  the application set is not cleared.
- The container also takes `ItemTemplate`, `ItemTemplateSelector`, `ItemStringFormat`, `ItemContainerStyle`, `ItemContainerStyleSelector`,
  `AlternationCount` and `ItemBindingGroup` from the parent unless it has values of its own, so nested levels inherit the settings.
- When the effective header template (explicit `HeaderTemplate`, the result of `HeaderTemplateSelector`, or the implicit data template found in the
  resources by the type of the item, including base types) is a `HierarchicalDataTemplate`, the container binds its `ItemsSource` to the
  `ItemsSource` of the template (unless it has items of its own) and takes the item template, item template selector, item string format,
  item container style, item container style selector, alternation count and item binding group that the template sets. A template property that
  was assigned (even to null) replaces the value inherited from the parent, as in WPF. A container that is prepared before it is attached to its
  parent looks the implicit template up through the control that generates it.
- Changes to the source collections at every level update the tree: the children of a node are the items of its container. A container that is
  given another item loses the items source of the former item's template.
- `ItemsControl.PrepareContainerForItemOverride` and `ClearContainerForItemOverride` handle `HeaderedContentControl` (the item is the content and,
  unless it is a visual, the header; `HeaderTemplate`, `HeaderTemplateSelector`, `HeaderStringFormat` come from the parent), `ContentControl` and
  `ContentPresenter` (as before), `HeaderedItemsControl` and nested `ItemsControl` containers.
- The item container style (and its selector) and the alternation index of the parent now apply to `TreeViewItem` and `MenuItem` containers,
  including items that are their own containers. A `MenuItem` does not apply it to a `Separator`, as in WPF.
- `MenuBase` and `MenuItem` use `UsesItemContainerTemplate`, `ItemContainerTemplateSelector` and `ItemContainerTemplate` (`ItemContainerTemplateKey`
  in the resources): with `UsesItemContainerTemplate` set, a data item gets the `MenuItem` or `Separator` that the selected template builds; any
  other container raises `InvalidOperationException`. The default selector (an internal class, as in WPF) looks up an `ItemContainerTemplate` in
  the resources by the type of the item or its base types; the property now has that selector as its default value, as in WPF.
- `HierarchicalDataTemplate` setters throw once the template is sealed, as in WPF.

## What does not work

- `DisplayMemberPath` of a tree view or menu is not forwarded to the nested levels (WPF does it through an internal template selector). Use a
  `HierarchicalDataTemplate` or an `ItemTemplate` for nested levels.
- `ItemBindingGroup` is forwarded to nested items controls but is not applied as the `BindingGroup` of each generated container.
- The Ribbon keeps its own save-and-restore code (`RibbonHelper.RestoreItemPropertiesTakenFromParent`) around the base preparation. It undoes
  properties that the base takes from the parent for containers whose items are no items of the parent (tabs, groups, categories). It is an undo
  step around the shared logic, not a copy of it, so it was not replaced.
- `GroupItem` preparation and virtualized tree views are not changed by this work.
