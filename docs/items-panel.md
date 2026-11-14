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

## Not yet covered

- `TabControl` and `ComboBox` present their items without a host panel (the tab strip and the drop-down list are drawn by the control), so they ignore `ItemsPanel`.
- The default styles of WPF give `Menu` a `WrapPanel` and `StatusBar` a `DockPanel`. RPF hosts both in a horizontal `StackPanel` until an `ItemsPanel` is set.

In a Native AOT application the root type of a `FrameworkElementFactory` template has to be registered with `RPF.FrameworkElementFactoryTypeRegistry.Register`.
