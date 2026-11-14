# Items panels

`ItemsControl.ItemsPanel` describes the panel that hosts the item containers. RPF creates that panel from the template and generates the containers into it; without a template, or with the default one, the containers stay in the built-in vertical `StackPanel`.

- The template is sealed and loaded the first time the containers are generated, and again whenever `ItemsPanel` changes. Its root must be a `Panel`, otherwise an `InvalidOperationException` is thrown, as in WPF.
- When the panel changes, the containers of the previous host are released and generated again into the new one. An item that is its own container moves with it.
- The panel takes the place of the previous host: below the `ItemsPresenter` of the control template, or directly below the control when it has no template.
- A default set through `ItemsPanelProperty.OverrideMetadata` for a derived control is honoured like a value that was set.

## Not yet covered

The controls of RPF that lay out, reparent or virtualize the built-in host themselves keep it, whatever `ItemsPanel` says: `HeaderedItemsControl` (and so `MenuItem`, `TreeViewItem` and `ToolBar`), `MenuBase`, `StatusBar`, `TreeView`, `Selector` (and so `ListBox`, `ListView`, `ComboBox`, `TabControl` and `DataGrid`) and the cell and column header presenters of the data grid. They will follow as each of them is moved to the host panel.

In a Native AOT application the root type of a `FrameworkElementFactory` template has to be registered with `RPF.FrameworkElementFactoryTypeRegistry.Register`.
