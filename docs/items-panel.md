# Items panels

`ItemsControl.ItemsPanel` describes the panel that hosts the item containers. RPF creates that panel from the template and generates the containers into it; without a template, or with the default one, the containers stay in the built-in vertical `StackPanel`.

- The template is sealed and loaded the first time the containers are generated, and again whenever `ItemsPanel` changes. Its root must be a `Panel`, otherwise an `InvalidOperationException` is thrown, as in WPF.
- When the panel changes, the containers of the previous host are released and generated again into the new one. An item that is its own container moves with it.
- The panel takes the place of the previous host: below the `ItemsPresenter` of the control template, or directly below the control when it has no template.
- A default set through `ItemsPanelProperty.OverrideMetadata` for a derived control is honoured like a value that was set.

## Built-in controls

The items controls of RPF host their containers in the template panel as well:

- `ListBox`, `ListView`, `DataGrid`, `Menu`, `ContextMenu`, `StatusBar`, `TreeView`, `HeaderedItemsControl` and `ToolBar` place the panel where their built-in host was, and keep scrolling, keyboard navigation and selection working over it.
- `MenuItem` keeps the panel as the child of its submenu, with the data context of the menu item.
- `TreeViewItem` shows the panel only while it is expanded.
- `Menu` and `StatusBar` have the default panels of WPF: the items of a menu are in a `WrapPanel` and continue on a further row
  when one row is too narrow, and the items of a status bar are in a `DockPanel`, docked from the left, with the last one filling
  the room that is left.
- `ComboBox` hosts the items of its drop-down in the panel. The panel is created when the drop-down opens; changing `ItemsPanel`
  while it is open moves the items to the new panel and keeps the drop-down open. The panel keeps the background its template
  gave it and is white otherwise. While the drop-down is open, `ItemContainerGenerator` reports the containers shown in it.

## Not yet covered

- `TabControl` ignores `ItemsPanel`. So does WPF with its default template, whose tab strip is a `TabPanel` marked as the items host; RPF has no tab control template with an `ItemsPresenter` yet.

In a Native AOT application the root type of a `FrameworkElementFactory` template has to be registered with `RPF.FrameworkElementFactoryTypeRegistry.Register`.
