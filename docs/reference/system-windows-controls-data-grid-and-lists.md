# System.Windows.Controls: lists, data grid and virtualization

[Docs](../README.md) > [API reference](README.md) > Lists, data grid and virtualization

These `System.Windows.Controls` types show many items: lists, tabs, trees, tables and the parts that keep them quick. Start with [ItemsControl](../controls/items-control.md) and [DataGrid](../controls/data-grid.md). Other types in the namespace are on [the main page](system-windows-controls.md). Members that follow a naming pattern are explained once in [member conventions](member-conventions.md).

## How to read the member tables

Each table gives the type or signature, the default value and the exceptions of a member. Two rules apply to every element, so the rows do not repeat them:

- Setting a value that a property does not accept throws `ArgumentException`.
- Reading or setting a property from another thread than the element's UI thread throws `InvalidOperationException`.

## Items controls

These types build on the [items control](../controls/items-control.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ItemsControl` | class | Shows a collection and is the base of list controls. See [ItemsControl](../controls/items-control.md). | `Items`, `ItemsSource`, `ItemTemplate`, `ItemsPanel`, `DisplayMemberPath`, `GroupStyle` |
| `HeaderedItemsControl` | class | Shows a header and a set of child items. See [headered controls](../controls/headered-controls.md). | `Header`, `HeaderTemplate`, `HasHeader`, `Items` |
| `ItemCollection` | class | Holds the items of an items control, and can sort, filter and group them. | `Add`, `Remove`, `Clear`, `SortDescriptions`, `Filter`, `GroupDescriptions`, indexer by position |
| `ItemsPresenter` | class | Marks where the items appear inside a control template. | None of its own |
| `ItemsPanelTemplate` | class | Chooses the panel that lays out the items. | Constructor that takes a `FrameworkElementFactory` |
| `ItemContainerGenerator` | class | Creates item containers and finds them again. | `ContainerFromItem`, `ContainerFromIndex`, `IndexFromContainer`, `ItemFromContainer`, `Status`, `StatusChanged` and `ItemsChanged` (events for progress and changes), `GenerateBatches` (returns a scope that holds back status events until you dispose it) |
| `ItemContainerTemplate` | class | Is a template that creates the container of an item. | `ItemContainerTemplateKey` |
| `ItemContainerTemplateKey` | class | Names an item container template in resources by data type. | Constructor that takes the data type |
| `ItemContainerTemplateSelector` | abstract class | Picks the container template for each item. | `SelectTemplate` |

`ItemsPanelTemplate` uses a [`FrameworkElementFactory`](../fundamentals/templates.md).

<details>
<summary><code>ItemsControl</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Items` | property | `ItemCollection`, read-only | The items. Add to it, or set `ItemsSource` instead. |
| `ItemsSource` | property | `IEnumerable` | A collection to show. Default: `null`. While it is set, changing `Items` throws `InvalidOperationException`. |
| `HasItems` | property | `bool`, read-only | Whether there are items. Default: `false`. |
| `ItemTemplate`, `ItemTemplateSelector` | property | `ItemTemplate`: `DataTemplate?`<br>`ItemTemplateSelector`: `DataTemplateSelector?` | The data template for every item, or a rule that picks one. Default: `null`. |
| `DisplayMemberPath` | property | `string` | The property of each item to show as text. Default: empty. Using it with a template throws `InvalidOperationException`. |
| `ItemStringFormat` | property | `string?` | A format for items shown as text. Default: `null`. |
| `ItemsPanel` | property | `ItemsPanelTemplate` | The panel that lays out the items. A template whose root is not a `Panel` throws `InvalidOperationException`. |
| `ItemContainerStyle`, `ItemContainerStyleSelector` | property | `ItemContainerStyle`: `Style?`<br>`ItemContainerStyleSelector`: `StyleSelector?` | The style of every item container, or a rule that picks one. Default: `null`. |
| `ItemBindingGroup` | property | `BindingGroup?` | A binding group copied to each item container. Default: `null`. |
| `AlternationCount` | property | `int` | How many alternate looks the items cycle through. Default: `0`. A negative value throws `ArgumentException`. |
| `GetAlternationIndex` | method | `(DependencyObject element)` returns `int` | The position of a container in that cycle. Default: `0`. A `null` element throws `ArgumentNullException`. |
| `AlternationIndexProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `GroupStyle`, `GroupStyleSelector` | property | `GroupStyle`: `ObservableCollection<GroupStyle>`, read-only<br>`GroupStyleSelector`: `GroupStyleSelector?` | How groups look, or a rule that picks a look. |
| `IsGrouping` | property | `bool`, read-only | Whether the items are grouped. Default: `false`. |
| `IsTextSearchEnabled` | property | `bool` | Typing selects a matching item. Default: `false`. |
| `IsTextSearchCaseSensitive` | property | `bool` | Makes that search match letter case. Default: `false`. |
| `ItemContainerGenerator` | property | `ItemContainerGenerator`, read-only | The object that creates and finds item containers. |
| `ContainerFromElement` | method | `(DependencyObject element)` returns `DependencyObject?`<br>`(ItemsControl itemsControl, DependencyObject element)` returns `DependencyObject?` | The item container that holds a given element, or `null`. A `null` argument throws `ArgumentNullException`. |
| `ItemsControlFromItemContainer` | method | `(DependencyObject container)` returns `ItemsControl?` | The items control that owns a container. `null` throws `ArgumentNullException`. |
| `GetItemsOwner` | method | `(DependencyObject element)` returns `ItemsControl` | The items control whose items a panel shows. |
| `IsItemItsOwnContainer` | method | `(object item)` returns `bool` | Whether an item needs no wrapper. |
| `AddChild`, `AddText` | method | `AddChild`: `(object value)`<br>`AddText`: `(string text)` | Protected. XAML calls them to add an item. |
| `GetContainerForItemOverride` | method | `()` returns `DependencyObject` | Protected. Creates the container for an item. Override it for your own item type. |
| `IsItemItsOwnContainerOverride` | method | `(object item)` returns `bool` | Protected. Override it to say which items are already containers. |
| `PrepareContainerForItemOverride`, `ClearContainerForItemOverride` | method | `(DependencyObject element, object item)` | Protected. Set up a container for an item, and clear it again. |
| `ShouldApplyItemContainerStyle` | method | `(DependencyObject container, object item)` returns `bool` | Protected. Whether the container style applies to a container. |

</details>

<details>
<summary><code>ItemCollection</code> members</summary>

Changing the collection throws `InvalidOperationException` while `ItemsSource` is set or a view refresh is deferred.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add` | method | `(object newItem)` returns `int` | Adds an item and returns its position. An element that already has a parent throws `InvalidOperationException`. |
| `Insert` | method | `(int insertIndex, object insertItem)` | Puts an item at a position. An element that already has a parent throws `InvalidOperationException`. |
| `Remove`, `RemoveAt` | method | `Remove`: `(object removeItem)`<br>`RemoveAt`: `(int removeIndex)` | Remove an item by value or position. Throws `InvalidOperationException` while `ItemsSource` is set or a refresh is deferred. |
| `Clear` | method | `()` | Removes every item. Throws `InvalidOperationException` while `ItemsSource` is set or a refresh is deferred. |
| `this[int]` | property | `object` | Reads or replaces the item at a position. A negative position throws `ArgumentOutOfRangeException`. |
| `CopyTo` | method | `(Array array, int index)` | Copies the items into an array. Throws `ArgumentException` for a multi-dimension array, and `ArgumentOutOfRangeException` for a negative index. |
| `CanChangeLiveSorting`, `CanChangeLiveFiltering`, `CanChangeLiveGrouping` | property | `bool`, read-only | Whether the view lets you switch live updating of that kind. |
| `IsLiveSorting`, `IsLiveFiltering`, `IsLiveGrouping` | property | `bool?` | Keeps sorting, filtering or grouping correct as item values change. |
| `LiveSortingProperties`, `LiveFilteringProperties`, `LiveGroupingProperties` | property | `ObservableCollection<string>`, read-only | Names of the item properties to watch. |

</details>

## Lists, drop-downs, tabs and trees

The user picks items in these [selectors](../controls/selector.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ListBox` | class | Shows a list the user picks from. See [ListBox](../controls/list-box.md). | `SelectedItem`, `SelectedItems`, `SelectionMode`, `ScrollIntoView`, `AnchorItem` (protected, where a Shift selection starts), `SetSelectedItems` (protected, replaces the selection and returns `false` if an item is not in the list) |
| `ListBoxItem` | class | Holds one item of a list box. | `IsSelected`, `Selected`, `Unselected` |
| `SelectionMode` | enum | Says how many list items the user can pick. | Values: `Single`, `Multiple`, `Extended` |
| `ComboBox` | class | Shows a drop-down list. See [ComboBox](../controls/combo-box.md). | `SelectedItem`, `IsEditable`, `Text`, `IsDropDownOpen`, `DropDownClosed` |
| `ComboBoxItem` | class | Holds one item of a drop-down. | `IsHighlighted` |
| `ListView` | class | Shows a list through a view, such as columns. See [ListView](../controls/list-view.md). | `View` |
| `ListViewItem` | class | Holds one item of a list view. | `IsSelected` |
| `TabControl` | class | Shows several pages that share one space. See [TabControl](../controls/tab-control.md). | `SelectedIndex`, `SelectedContent`, `TabStripPlacement`, `ContentTemplate` |
| `TabItem` | class | Is one tab with its header and content. | `Header`, `Content`, `IsSelected` |
| `TreeView` | class | Shows items that contain other items. See [TreeView](../controls/tree-view.md). | `SelectedItem`, `SelectedValue`, `SelectedItemChanged` |
| `TreeViewItem` | class | Is one node of a tree. | `IsExpanded`, `IsSelected`, `ExpandSubtree`, `Expanded`, `IsSelectionActive` (whether the tree has the selection the user is working with) |
| `SelectionChangedEventArgs` | class | Lists the items added to and removed from a selection. | `AddedItems`, `RemovedItems` |
| `SelectionChangedEventHandler` | delegate | Handles a selection change. | Takes `object` and `SelectionChangedEventArgs` |

> [!WARNING]
> **Watch out: `SelectAll()` needs multiple selection.** A `ListBox` with `SelectionMode.Single` throws `InvalidOperationException`. Set `Multiple` or `Extended` first.

<details>
<summary><code>ListBox</code> and tree members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SetSelectedItems` | method | `(IEnumerable selectedItems)` returns `bool` | Protected, on `ListBox`. Throws `InvalidOperationException` when `SelectionMode` is `Single`. |
| `SelectedValuePath` | property | `string` | On `TreeView`, the property of the chosen item that gives `SelectedValue`. The default is empty. |
| `IsExpanded` | property | `bool` | On `TreeViewItem`, whether the child items show. The default is `false`. |

</details>

<details>
<summary><code>ComboBox</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsDropDownOpen` | property | `bool` | Whether the list is showing. Default: `false`. Binds two ways. |
| `MaxDropDownHeight` | property | `double` | The tallest the list can be. Default: `360`. A negative value or `NaN` throws `ArgumentException`. |
| `IsEditable` | property | `bool` | Lets the user type in the box. Default: `false`. |
| `IsReadOnly` | property | `bool` | Stops typing in an editable box. Default: `false`. |
| `Text` | property | `string` | The text in the box. Default: empty. Binds two ways. |
| `StaysOpenOnEdit` | property | `bool` | Keeps the list open while the user types. Default: `false`. |
| `ShouldPreserveUserEnteredPrefix` | property | `bool` | Keeps the letters as typed when the match completes them. Default: `false`. |
| `SelectionBoxItem` | property | `object?`, read-only | What the closed box shows. Default: empty string. |
| `SelectionBoxItemTemplate`, `SelectionBoxItemStringFormat` | property | `SelectionBoxItemTemplate`: `DataTemplate?`, read-only<br>`SelectionBoxItemStringFormat`: `string?`, read-only | The template and format used to show it. Default: `null`. |
| `IsSelectionBoxHighlighted` | property | `bool`, read-only | Whether the closed box is drawn highlighted. |
| `DropDownOpened`, `DropDownClosed` | event | `EventHandler?` | The list opened or closed. |

</details>

<details>
<summary><code>TabControl</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TabStripPlacement` | property | `Dock` | The side where the tabs sit. Default: `Top`. An undefined value throws `ArgumentException`. |
| `ContentTemplate`, `ContentTemplateSelector`, `ContentStringFormat` | property | `ContentTemplate`: `DataTemplate?`<br>`ContentTemplateSelector`: `DataTemplateSelector?`<br>`ContentStringFormat`: `string?` | How to show the content of a tab that has no setting of its own. |
| `SelectedContent` | property | `object?`, read-only | The content of the selected tab. Default: `null`. |
| `SelectedContentTemplate`, `SelectedContentTemplateSelector`, `SelectedContentStringFormat` | property | `SelectedContentTemplate`: `DataTemplate?`, read-only<br>`SelectedContentTemplateSelector`: `DataTemplateSelector?`, read-only<br>`SelectedContentStringFormat`: `string?`, read-only | The template and format in use for the selected tab. |
| `RetainsContent` | property | `bool` | Keeps the drawn content of visited tabs when you switch. Default: `false`. |

</details>

## Grouping

A group is a set of items shown under one heading.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `GroupStyle` | class | Says how groups look. | `HeaderTemplate`, `ContainerStyle`, `Panel`, `HidesIfEmpty`, `Default` |
| `GroupStyleSelector` | delegate | Picks a group style for a group. | Takes the group and its depth, and returns a `GroupStyle` |
| `GroupItem` | class | Holds one group, its heading and its items. | `Content` |

<details>
<summary><code>GroupStyle</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HeaderTemplate`, `HeaderTemplateSelector`, `HeaderStringFormat` | property | `HeaderTemplate`: `DataTemplate?`<br>`HeaderTemplateSelector`: `DataTemplateSelector?`<br>`HeaderStringFormat`: `string?` | How the group heading looks. Default: `null`. |
| `ContainerStyle`, `ContainerStyleSelector` | property | `ContainerStyle`: `Style?`<br>`ContainerStyleSelector`: `StyleSelector?` | The style of the group container. Default: `null`. |
| `Panel` | property | `ItemsPanelTemplate?` | The panel that holds the groups. |
| `HidesIfEmpty` | property | `bool` | Hides a group with no items. Default: `false`. |
| `AlternationCount` | property | `int` | How many alternate group looks to cycle through. |
| `Default` | property | `GroupStyle`, read-only | The built-in group style. |
| `DefaultGroupPanel` | field | `ItemsPanelTemplate` | The panel template used when you set none. |
| `PropertyChanged` | event | `PropertyChangedEventHandler?` | Protected. A property of the style changed. |

</details>

## Columns in a ListView

A view tells a `ListView` how to present its items.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ViewBase` | abstract class | Is the base of a `ListView` view. | Derive from it for your own view |
| `GridView` | class | Shows list items in columns. | `Columns`, `AllowsColumnReorder`, `ColumnHeaderTemplate` |
| `GridViewColumn` | class | Describes one column. | `Header`, `Width`, `DisplayMemberBinding`, `CellTemplate`, `ActualWidth` (the drawn width), `HeaderStringFormat`, `HeaderTemplateSelector` |
| `GridViewColumnCollection` | class | Holds the columns of a grid view. | `Add`, `Remove`, `Move` |
| `GridViewColumnHeader` | class | Is the header of a column, and can be clicked. | `Column`, `Role`, `Click` |
| `GridViewColumnHeaderRole` | enum | Says what a column header is doing. | Values: `Normal`, `Floating`, `Padding` |
| `GridViewRowPresenter` | class | Lays out the cells of one row. | `Columns`, `Content` |
| `GridViewHeaderRowPresenter` | class | Lays out the headers and lets the user drag them. | `Columns`, `AllowsColumnReorder`, and the header options of `GridView`: `ColumnHeaderContainerStyle`, `ColumnHeaderTemplate`, `ColumnHeaderTemplateSelector`, `ColumnHeaderStringFormat`, `ColumnHeaderContextMenu`, `ColumnHeaderToolTip` |

<details>
<summary><code>ListView</code> and <code>GridViewRowPresenter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ListView.View` | property | `ViewBase?` | The view that lays out the items. The default for `View` is `null`. |
| `GridViewRowPresenter.Content` | property | `object?` | The data item whose cells show. The default for `Content` is `null`. |

</details>

<details>
<summary><code>ViewBase</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DefaultStyleKey` | property | `object`, read-only | Protected. The resource key of the list view style for this view. |
| `ItemContainerDefaultStyleKey` | property | `object`, read-only | Protected. The resource key of the item style for this view. |
| `PrepareItem`, `ClearItem` | method | `(ListViewItem item)` | Protected. Set up a list view item for this view, and undo it. |
| `GetAutomationPeer` | method | `(ListView parent)` returns `IViewAutomationPeer?` | Protected. The accessibility object for the view. |

</details>

<details>
<summary><code>GridViewColumn</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CellTemplate`, `CellTemplateSelector` | property | `DataTemplate`, `DataTemplateSelector` | The template of each cell, or a rule that picks one. The default of each is `null`. |
| `HeaderContainerStyle` | property | `Style` | The style of this column's header. The default is `null`. |

</details>

<details>
<summary><code>GridView</code> members</summary>

The column collection methods throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Columns` | property | `GridViewColumnCollection`, read-only | The columns, from left to right. |
| `AllowsColumnReorder` | property | `bool` | Lets the user drag column headers. Default: `true`. |
| `ColumnHeaderContainerStyle` | property | `Style?` | The style of each header. Default: `null`. |
| `ColumnHeaderTemplate`, `ColumnHeaderTemplateSelector`, `ColumnHeaderStringFormat` | property | `ColumnHeaderTemplate`: `DataTemplate?`<br>`ColumnHeaderTemplateSelector`: `DataTemplateSelector?`<br>`ColumnHeaderStringFormat`: `string?` | How header text looks. Default: `null`. |
| `ColumnHeaderContextMenu`, `ColumnHeaderToolTip` | property | `ColumnHeaderContextMenu`: `ContextMenu?`<br>`ColumnHeaderToolTip`: `object?` | A right-click menu and a hint for headers. Default: `null`. |
| `GetColumnCollection`, `SetColumnCollection` | method | `GetColumnCollection`: `(DependencyObject element)` returns `GridViewColumnCollection?`<br>`SetColumnCollection`: `(DependencyObject element, GridViewColumnCollection? collection)` | Read or set the columns as an attached property. |
| `ColumnCollectionProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `GridViewStyleKey`, `GridViewScrollViewerStyleKey`, `GridViewItemContainerStyleKey` | property | `ResourceKey`, read-only | Resource keys of the styles the view uses. |
| `AddChild`, `AddText` | method | `AddChild`: `(object column)`<br>`AddText`: `(string text)` | Protected. Add a column from XAML. Anything but a `GridViewColumn` throws `InvalidOperationException`. |

</details>

## Data grid

`DataGrid` is a table the user can sort and edit. See [DataGrid](../controls/data-grid.md).

> [!IMPORTANT]
> **Limit: C# only.** The portable XAML compiler does not accept `DataGrid` or its columns yet. Create them in C#.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataGrid` | class | Shows rows and columns that the user can edit. | `ItemsSource`, `Columns`, `AutoGenerateColumns`, `SelectionUnit`, `BeginEdit`, `CommitEdit` |
| `DataGridRow` | class | Is one row on screen. | `Item`, `IsSelected`, `IsEditing`, `DetailsVisibility`, `GetIndex` |
| `DataGridCell` | class | Is one cell on screen. | `Column`, `IsEditing`, `IsSelected`, `IsReadOnly` |
| `DataGridCellsPanel` | class | Places the cells of a row side by side. | None of its own |
| `DataGridCellInfo` | struct | Names a cell by its data item and column, even when it is off screen. | `Item`, `Column`, `IsValid` |

<details>
<summary><code>DataGrid</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Columns` | property | `ObservableCollection<DataGridColumn>`, read-only | The columns, from left to right. |
| `AutoGenerateColumns` | property | `bool` | Creates columns from the item properties. Default: `true`. |
| `GenerateColumns` | method | `(IItemProperties itemProperties)` returns `Collection<DataGridColumn>` | Returns columns for a set of item properties. `null` throws `ArgumentNullException`. |
| `AutoGeneratingColumn`, `AutoGeneratedColumns` | event | `AutoGeneratingColumn`: `EventHandler<DataGridAutoGeneratingColumnEventArgs>?`<br>`AutoGeneratedColumns`: `EventHandler?` | One automatic column is being made, or all are done. |
| `ColumnWidth` | property | `DataGridLength` | The width for columns that set none. Default: `SizeToHeader`. |
| `MinColumnWidth`, `MaxColumnWidth` | property | `double` | Limits for every column. Defaults: `20` and no limit. |
| `ColumnFromDisplayIndex` | method | `(int displayIndex)` returns `DataGridColumn` | The column at a screen position. A bad position throws `ArgumentOutOfRangeException`. |
| `FrozenColumnCount` | property | `int` | How many left columns stay still while scrolling. Default: `0`. A negative value throws `ArgumentException`. |
| `CanUserReorderColumns`, `CanUserResizeColumns`, `CanUserSortColumns` | property | `bool` | What the user may do with columns. Default: `true`. |
| `CanUserAddRows`, `CanUserDeleteRows`, `CanUserResizeRows` | property | `bool` | What the user may do with rows. Default: `true`. |
| `RowHeight` | property | `double` | The height of every row. Default: `NaN`, which fits the content. |
| `MinRowHeight` | property | `double` | The smallest row height. Default: `0`. |
| `RowStyle`, `RowStyleSelector` | property | `RowStyle`: `Style?`<br>`RowStyleSelector`: `StyleSelector?` | The style of rows, or a rule that picks one. Default: `null`. |
| `CellStyle`, `ColumnHeaderStyle`, `RowHeaderStyle` | property | `Style?` | Styles for cells and headers. Default: `null`. |
| `RowBackground`, `AlternatingRowBackground` | property | `Brush?` | The row brush, and the brush for every second row. Default: `null`. |
| `ColumnHeaderHeight`, `RowHeaderWidth` | property | `double` | Header sizes. Default: `NaN`, which fits the content. |
| `RowHeaderTemplate`, `RowHeaderTemplateSelector` | property | `RowHeaderTemplate`: `DataTemplate?`<br>`RowHeaderTemplateSelector`: `DataTemplateSelector?` | What the row header shows. Default: `null`. |
| `HeadersVisibility` | property | `DataGridHeadersVisibility` | Which headers show. Default: `All`. |
| `GridLinesVisibility` | property | `DataGridGridLinesVisibility` | Which grid lines show. Default: `All`. |
| `HorizontalGridLinesBrush`, `VerticalGridLinesBrush` | property | `Brush?` | The line brushes. Default: black. |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | property | `ScrollBarVisibility` | When the scroll bars show. Default: `Auto`. |
| `EnableRowVirtualization` | property | `bool` | Creates rows only when visible. Default: `true`. |
| `EnableColumnVirtualization` | property | `bool` | Creates cells only for visible columns. Default: `false`. |
| `IsReadOnly` | property | `bool` | Stops all editing. Default: `false`. |
| `SelectionMode` | property | `DataGridSelectionMode` | One item or many. Default: `Extended`. |
| `SelectionUnit` | property | `DataGridSelectionUnit` | Cells, rows or both. Default: `FullRow`. |
| `SelectedCells` | property | `IList<DataGridCellInfo>`, read-only | The selected cells. |
| `SelectAllCells`, `UnselectAllCells` | method | `()` | Select or clear every cell. |
| `CurrentCell`, `CurrentColumn`, `CurrentItem` | property | `CurrentCell`: `DataGridCellInfo`<br>`CurrentColumn`: `DataGridColumn?`<br>`CurrentItem`: `object?` | The cell, column and data item the user is on. |
| `CurrentCellChanged`, `SelectedCellsChanged` | event | `CurrentCellChanged`: `EventHandler<EventArgs>?`<br>`SelectedCellsChanged`: `SelectedCellsChangedEventHandler?` | The current cell or the cell selection changed. |
| `BeginEdit` | method | `()` returns `bool`<br>`(RoutedEventArgs? editingEventArgs)` returns `bool` | Starts editing the current cell. Returns `false` if it cannot. Throws `ArgumentException` if `CurrentCell` names a column of another grid while column virtualization is on. |
| `OnExecutedBeginEdit` | method | `(ExecutedRoutedEventArgs e)` | Protected. Runs `BeginEdit` for `BeginEditCommand`. `OnExecutedBeginEdit` throws `ArgumentException` in the same case as `BeginEdit`. |
| `CommitEdit` | method | `()` returns `bool`<br>`(DataGridEditingUnit editingUnit, bool exitEditingMode)` returns `bool` | Saves the edit of a cell or row. Returns `false` if a check fails. |
| `CancelEdit` | method | `()` returns `bool`<br>`(DataGridEditingUnit editingUnit)` returns `bool` | Throws the edit away. Returns `false` if it cannot. |
| `BeginEditCommand`, `CommitEditCommand`, `CancelEditCommand` | field | `RoutedCommand` | Commands for the same three actions. |
| `DeleteCommand`, `SelectAllCommand` | property | `RoutedUICommand`, read-only | Commands that delete the selected rows or select everything. |
| `BeginningEdit`, `PreparingCellForEdit`, `CellEditEnding`, `RowEditEnding` | event | `BeginningEdit`: `EventHandler<DataGridBeginningEditEventArgs>?`<br>`PreparingCellForEdit`: `EventHandler<DataGridPreparingCellForEditEventArgs>?`<br>`CellEditEnding`: `EventHandler<DataGridCellEditEndingEventArgs>?`<br>`RowEditEnding`: `EventHandler<DataGridRowEditEndingEventArgs>?` | The steps of an edit, where you can check or stop it. |
| `AddingNewItem`, `InitializingNewItem` | event | `AddingNewItem`: `EventHandler<AddingNewItemEventArgs>?`<br>`InitializingNewItem`: `InitializingNewItemEventHandler?` | A new row needs an item, or a new item needs values. |
| `RowValidationRules` | property | `ObservableCollection<ValidationRule>`, read-only | Rules that check a whole row. |
| `RowValidationErrorTemplate` | property | `ControlTemplate?` | What shows when a row fails a rule. |
| `Sorting` | event | `DataGridSortingEventHandler?` | A header was clicked to sort. |
| `RowDetailsTemplate`, `RowDetailsTemplateSelector` | property | `RowDetailsTemplate`: `DataTemplate?`<br>`RowDetailsTemplateSelector`: `DataTemplateSelector?` | What shows under a row. Default: `null`. |
| `RowDetailsVisibilityMode` | property | `DataGridRowDetailsVisibilityMode` | When the area under rows shows. Default: `VisibleWhenSelected`. |
| `GetDetailsVisibilityForItem`, `SetDetailsVisibilityForItem`, `ClearDetailsVisibilityForItem` | method | `GetDetailsVisibilityForItem`: `(object item)` returns `Visibility`<br>`SetDetailsVisibilityForItem`: `(object item, Visibility detailsVisibility)`<br>`ClearDetailsVisibilityForItem`: `(object item)` | Read, set or reset the details area of one item. `null` throws `ArgumentNullException`. |
| `RowDetailsVisibilityChanged`, `LoadingRowDetails`, `UnloadingRowDetails` | event | `EventHandler<DataGridRowDetailsEventArgs>?` | A details area changed, appeared or went away. |
| `AreRowDetailsFrozen` | property | `bool` | Limit: stored only, it has no effect. Default: `false`. |
| `ScrollIntoView` | method | `(object item)`<br>`(object item, DataGridColumn column)` | Scrolls to an item, and to a column if given. `null`, or a column of another grid, throws `ArgumentException` or `ArgumentNullException`. |
| `LoadingRow`, `UnloadingRow` | event | `EventHandler<DataGridRowEventArgs>?` | A row control was created for an item, or released. |
| `ClipboardCopyMode` | property | `DataGridClipboardCopyMode` | What copying includes. Default: `ExcludeHeader`. |
| `CopyingRowClipboardContent` | event | `EventHandler<DataGridRowClipboardEventArgs>?` | A row is being copied. |
| `ColumnDisplayIndexChanged`, `ColumnReordering`, `ColumnReordered` | event | `ColumnDisplayIndexChanged`, `ColumnReordered`: `EventHandler<DataGridColumnEventArgs>?`<br>`ColumnReordering`: `EventHandler<DataGridColumnReorderingEventArgs>?` | A column moved, is being dragged, or was dropped. |
| `ColumnHeaderDragStarted`, `ColumnHeaderDragDelta`, `ColumnHeaderDragCompleted` | event | `ColumnHeaderDragStarted`: `EventHandler<DragStartedEventArgs>?`<br>`ColumnHeaderDragDelta`: `EventHandler<DragDeltaEventArgs>?`<br>`ColumnHeaderDragCompleted`: `EventHandler<DragCompletedEventArgs>?` | The stages of a header drag. |
| `DragIndicatorStyle`, `DropLocationIndicatorStyle` | property | `Style?` | Styles of the two markers shown during a column drag. Default: `null`. |
| `CellsPanelHorizontalOffset` | property | `double`, protected set | Protected set. The width taken before the cells, by row headers. |
| `NonFrozenColumnsViewportHorizontalOffset` | property | `double`, protected set | Protected set. Where the scrolling columns start. |
| `NewItemMargin` | property | `Thickness`, protected set | Protected set. The margin of the new-row line. |
| `RowHeaderActualWidth` | property | `double`, protected set | Protected set. The drawn row header width. |
| `FocusBorderBrushKey` | property | `ComponentResourceKey`, read-only | Resource key of the brush that outlines the focused cell. |
| `HeadersVisibilityConverter`, `RowDetailsScrollingConverter` | property | `IValueConverter`, read-only | Converters that the built-in templates use. |

</details>

<details>
<summary><code>DataGridRow</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Item` | property | `object?` | The data item of the row. |
| `Header`, `HeaderStyle`, `HeaderTemplate`, `HeaderTemplateSelector` | property | `Header`: `object?`<br>`HeaderStyle`: `Style?`<br>`HeaderTemplate`: `DataTemplate?`<br>`HeaderTemplateSelector`: `DataTemplateSelector?` | What the row header shows and how. |
| `IsSelected` | property | `bool` | Whether the row is selected. Default: `false`. |
| `Selected`, `Unselected` | event | `RoutedEventHandler` | The row was selected or deselected. |
| `IsEditing`, `IsNewItem` | property | `bool`, protected set | Whether the row is being edited, or is for a new item. Default: `false`. |
| `AlternationIndex` | property | `int`, read-only | The position in the alternating row cycle. Default: `0`. |
| `DetailsVisibility` | property | `Visibility` | Whether the area under the row shows. Default: `Collapsed`. |
| `DetailsTemplate`, `DetailsTemplateSelector` | property | `DetailsTemplate`: `DataTemplate?`<br>`DetailsTemplateSelector`: `DataTemplateSelector?` | What that area shows. The default of each is `null`. |
| `ItemsPanel` | property | `ItemsPanelTemplate?` | The panel that lays out the cells. The default for `ItemsPanel` is the built-in cells panel. |
| `ValidationErrorTemplate` | property | `ControlTemplate?` | What shows when the row fails a rule. Default: `null`. |
| `GetIndex` | method | `()` returns `int` | The position of the row in the items. |
| `GetRowContainingElement` | method | `(FrameworkElement element)` returns `DataGridRow?` | The row that holds an element, or `null`. A `null` argument throws `ArgumentNullException`. |

</details>

The column classes share `Header`, `Width`, `MinWidth`, `MaxWidth`, `DisplayIndex`, `IsReadOnly`, `CanUserSort`, `SortMemberPath` and `Visibility`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataGridColumn` | abstract class | Is the base of all columns. | `GetCellContent`, `CellStyle`, `HeaderStyle`, `SortDirection` |
| `DataGridBoundColumn` | abstract class | Is the base of columns that show one bound value. | `Binding`, `ElementStyle`, `EditingElementStyle` |
| `DataGridTextColumn` | class | Shows and edits text. | `FontSize`, `Foreground` |
| `DataGridCheckBoxColumn` | class | Shows a check box for a `bool`. | `IsThreeState`, `DefaultElementStyle` and `DefaultEditingElementStyle` (the built-in styles of the box) |
| `DataGridComboBoxColumn` | class | Offers a drop-down list in each cell. | `ItemsSource`, `SelectedItemBinding`, `SelectedValueBinding`, `DisplayMemberPath` |
| `DataGridHyperlinkColumn` | class | Shows links. | `ContentBinding`, `TargetName`, `DefaultElementStyle` and `DefaultEditingElementStyle` (the built-in styles) |
| `DataGridTemplateColumn` | class | Shows controls you define in templates. | `CellTemplate`, `CellEditingTemplate`, `CellTemplateSelector`, `CellEditingTemplateSelector` |
| `DataGridLength` | struct | Holds a column or row size: pixels, fit to content or a share of space. | `Auto`, `SizeToCells`, `SizeToHeader`, `Value`, `UnitType`, `IsStar` |
| `DataGridLengthUnitType` | enum | Says what kind of size a `DataGridLength` is. | Values: `Auto`, `Pixel`, `SizeToCells`, `SizeToHeader`, `Star` |
| `DataGridLengthConverter` | class | Turns text into a `DataGridLength`. | Used by XAML and styles |

A `Star` size takes a share of the space that is left. You can assign a `double` to a `DataGridLength` property to set pixels.

<details>
<summary><code>DataGridColumn</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Header`, `HeaderStringFormat` | property | `Header`: `object?`<br>`HeaderStringFormat`: `string?` | The header content and its format. Default: `null`. |
| `HeaderStyle`, `HeaderTemplate`, `HeaderTemplateSelector` | property | `HeaderStyle`: `Style?`<br>`HeaderTemplate`: `DataTemplate?`<br>`HeaderTemplateSelector`: `DataTemplateSelector?` | How the header looks. Default: `null`. |
| `CellStyle` | property | `Style?` | The style of this column's cells. Default: `null`. |
| `Width` | property | `DataGridLength` | The column width. Default: `Auto`. |
| `MinWidth`, `MaxWidth` | property | `double` | Width limits. The default for `MinWidth` is `20`. The default for `MaxWidth` is no limit. |
| `ActualWidth` | property | `double`, protected set | The drawn width. Protected set. The default is `0`. |
| `Visibility` | property | `Visibility` | Shows or hides the column. Default: `Visible`. |
| `DisplayIndex` | property | `int` | The screen position. Default: `-1` until the grid places it. |
| `IsReadOnly` | property | `bool` | Stops editing in this column. Default: `false`. |
| `CanUserSort`, `CanUserReorder`, `CanUserResize` | property | `bool` | What the user may do. Default: `true`. |
| `SortMemberPath` | property | `string` | The item property used to sort. Default: empty. |
| `SortDirection` | property | `ListSortDirection?` | The current sort direction, or `null`. Default: `null`. |
| `IsFrozen` | property | `bool`, protected set | Whether the column stays still while scrolling. Protected set. The default is `false`. |
| `IsAutoGenerated` | property | `bool`, protected set | Whether the grid created the column. Protected set. The default is `false`. |
| `DragIndicatorStyle` | property | `Style?` | The style of the marker while dragging. Default: `null`. |
| `ClipboardContentBinding` | property | `BindingBase?` | The binding that gives the copied value. |
| `CopyingCellClipboardContent` | event | `EventHandler<DataGridCellClipboardEventArgs>?` | A cell is being copied. |
| `PastingCellClipboardContent` | event | `EventHandler<DataGridCellClipboardEventArgs>?` | Limit: the grid never raises it, because it does not paste. |
| `GetCellContent` | method | `(DataGridRow dataGridRow)` returns `FrameworkElement?`<br>`(object dataItem)` returns `FrameworkElement?` | The control inside a cell, found by row or item. `null` throws `ArgumentNullException`. |
| `DataGridOwner` | property | `DataGrid?` | Protected. The grid that owns the column. |
| `GenerateElement` | method | `(DataGridCell cell, object dataItem)` returns `FrameworkElement` | Protected. Creates the display control of a cell. |
| `GenerateEditingElement` | method | `(DataGridCell cell, object dataItem)` returns `FrameworkElement` | Protected. Creates the editing control of a cell. |
| `PrepareCellForEdit` | method | `(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)` returns `object?` | Protected. Prepares the editing control and returns the value before the edit. |
| `CommitCellEdit` | method | `(FrameworkElement editingElement)` returns `bool` | Protected. Saves the value. Returns `false` if it cannot. |
| `CancelCellEdit` | method | `(FrameworkElement editingElement, object? uneditedValue)` | Protected. Puts the old value back. |
| `RefreshCellContent` | method | `(FrameworkElement element, string propertyName)` | Protected. Updates a cell after a column property changes. |
| `NotifyPropertyChanged` | method | `(string propertyName)` | Protected. Tells the grid that a column property changed. |

</details>

<details>
<summary>Bound, check box and link column members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DataGridBoundColumn.ElementStyle` | property | `Style` | The style of the display control. The default for `ElementStyle` is `null`. |
| `DataGridBoundColumn.EditingElementStyle` | property | `Style` | The style of the edit control. The default for `EditingElementStyle` is `null`. |
| `DataGridCheckBoxColumn.IsThreeState` | property | `bool` | Allows a third, unknown state. The default for `IsThreeState` is `false`. |
| `DataGridHyperlinkColumn.TargetName` | property | `string` | The frame or window that opens the link. The default for `TargetName` is an empty string. |

</details>

<details>
<summary><code>DataGridTextColumn</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FontFamily`, `FontSize`, `FontStyle`, `FontWeight`, `Foreground` | property | `FontFamily`: `FontFamily`<br>`FontSize`: `double`<br>`FontStyle`: `FontStyle`<br>`FontWeight`: `FontWeight`<br>`Foreground`: `Brush` | The text look of the cells. |
| `DefaultElementStyle`, `DefaultEditingElementStyle` | property | `Style`, read-only | The built-in styles of the text and the edit box. |

</details>

<details>
<summary><code>DataGridComboBoxColumn</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | property | `IEnumerable?` | The choices in the list. Default: `null`. |
| `DisplayMemberPath`, `SelectedValuePath` | property | `string` | The property of a choice to show, and the property to store. |
| `SelectedItemBinding` | property | `BindingBase?` | Binds the chosen object. |
| `SelectedValueBinding` | property | `BindingBase?` | Binds the value named by `SelectedValuePath`. |
| `TextBinding` | property | `BindingBase?` | Binds the typed or shown text. |
| `ElementStyle`, `EditingElementStyle` | property | `Style?` | Styles of the display and edit controls. The default for `ElementStyle` is `DefaultElementStyle`. The default for `EditingElementStyle` is `DefaultEditingElementStyle`. |
| `DefaultElementStyle`, `DefaultEditingElementStyle` | property | `Style`, read-only | The built-in values of those two styles. |
| `TextBlockComboBoxStyleKey` | property | `ComponentResourceKey`, read-only | Resource key of the style that draws the box as plain text. |

</details>

<details>
<summary><code>DataGridTemplateColumn</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CellTemplate`, `CellEditingTemplate` | property | `DataTemplate` | What a cell shows, and what it shows while edited. The default of each is `null`. |
| `CellTemplateSelector`, `CellEditingTemplateSelector` | property | `DataTemplateSelector` | Rules that pick those templates. The default of each is `null`. |

</details>

<details>
<summary><code>DataGridLength</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DataGridLength` | constructor | `(double pixels)`<br>`(double value, DataGridLengthUnitType type)`<br>`(double value, DataGridLengthUnitType type, double desiredValue, double displayValue)` | Throws `ArgumentException` for a `value` that is `NaN` or infinite, an unknown `type`, or an infinite `desiredValue` or `displayValue`. |
| `Auto`, `SizeToCells`, `SizeToHeader` | property | `DataGridLength`, read-only | Ready-made sizes that fit the content, the cells or the header. |
| `Value` | property | `double`, read-only | The number: pixels or a star share. |
| `UnitType` | property | `DataGridLengthUnitType`, read-only | What the number means. |
| `IsAbsolute`, `IsAuto`, `IsSizeToCells`, `IsSizeToHeader`, `IsStar` | property | `bool`, read-only | Test which kind of size it is. |
| `DesiredValue` | property | `double`, read-only | The pixel size the content asked for. |
| `DisplayValue` | property | `double`, read-only | The pixel size in use. |

</details>

### Data grid choices

These enums set options on the grid.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataGridSelectionMode` | enum | Says whether the user can pick one item or several. | Values: `Single`, `Extended` |
| `DataGridSelectionUnit` | enum | Says whether the user picks cells, whole rows or both. | Values: `Cell`, `FullRow`, `CellOrRowHeader` |
| `DataGridEditAction` | enum | Says whether an edit is saved or thrown away. | Values: `Cancel`, `Commit` |
| `DataGridEditingUnit` | enum | Says whether an edit covers a cell or a row. | Values: `Cell`, `Row` |
| `DataGridGridLinesVisibility` | enum | Picks which grid lines show. | Values: `All`, `Horizontal`, `None`, `Vertical` |
| `DataGridHeadersVisibility` | enum | Picks which headers show. | Values: `None`, `Column`, `Row`, `All` |
| `DataGridRowDetailsVisibilityMode` | enum | Says when the extra area under a row shows. | Values: `Collapsed`, `Visible`, `VisibleWhenSelected` |
| `DataGridClipboardCopyMode` | enum | Says whether copy works and includes column headers. | Values: `None`, `ExcludeHeader`, `IncludeHeader` |

### Data grid event data

An event data class holds the details of one event. Set `Cancel` to `true` to stop the action where the type has it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AddingNewItemEventArgs` | class | Lets you supply the new item when a row is added. | `NewItem` |
| `InitializingNewItemEventArgs` | class | Lets you fill in a new item before the user edits it. | `NewItem` |
| `InitializingNewItemEventHandler` | delegate | Handles `InitializingNewItem`. | Takes `object` and `InitializingNewItemEventArgs` |
| `DataGridAutoGeneratingColumnEventArgs` | class | Lets you change or skip an automatic column. | `Column`, `PropertyName`, `PropertyType`, `PropertyDescriptor`, `Cancel` |
| `DataGridBeginningEditEventArgs` | class | Lets you stop an edit from starting. | `Column`, `Row`, `Cancel`, `EditingEventArgs` (the input that started the edit) |
| `DataGridPreparingCellForEditEventArgs` | class | Gives the editing control just created. | `EditingElement`, `Column`, `Row`, `EditingEventArgs` |
| `DataGridCellEditEndingEventArgs` | class | Lets you check a cell before it is saved. | `EditAction`, `EditingElement`, `Cancel` |
| `DataGridRowEditEndingEventArgs` | class | Lets you check a row before it is saved. | `EditAction`, `Row`, `Cancel` |
| `DataGridRowEventArgs` | class | Gives the row for loading and unloading events. | `Row` |
| `DataGridRowDetailsEventArgs` | class | Gives the row and its details area. | `Row`, `DetailsElement` |
| `DataGridColumnEventArgs` | class | Gives the column for column events. | `Column` |
| `DataGridColumnReorderingEventArgs` | class | Lets you stop a column drag. | `Column`, `Cancel`, `DragIndicator`, `DropLocationIndicator` |
| `DataGridSortingEventArgs` | class | Lets you replace the sort. Set `Handled` to do so. | `Column`, `Handled` |
| `DataGridSortingEventHandler` | delegate | Handles `Sorting`. | Takes `object` and `DataGridSortingEventArgs` |
| `SelectedCellsChangedEventArgs` | class | Lists cells added to and removed from the selection. | `AddedCells`, `RemovedCells` |
| `SelectedCellsChangedEventHandler` | delegate | Handles `SelectedCellsChanged`. | Takes `object` and `SelectedCellsChangedEventArgs` |
| `DataGridRowClipboardEventArgs` | class | Lets you change what a copied row contains. | `Item`, `ClipboardRowContent`, `IsColumnHeadersRow`, `StartColumnDisplayIndex`, `EndColumnDisplayIndex`, `FormatClipboardCellValues` (turns the cell values into text in a clipboard format) |
| `DataGridCellClipboardEventArgs` | class | Gives the value of one copied or pasted cell. | `Item`, `Column`, `Content` |
| `DataGridClipboardCellContent` | struct | Holds the clipboard value of one cell. | `Item`, `Column`, `Content` |

> [!IMPORTANT]
> **Limit: no paste.** The grid copies to the clipboard. It does not paste from it.

## Virtualization

[UI virtualization](../controls/virtualization.md) is what these types provide. See also [VirtualizingStackPanel](../controls/virtualizing-stack-panel.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `VirtualizingPanel` | abstract class | Is the base of virtualizing panels and holds their settings. | `SetIsVirtualizing`, `SetVirtualizationMode`, `SetScrollUnit`, `SetCacheLength` |
| `VirtualizingStackPanel` | class | Stacks items and creates only the visible ones. | `Orientation`, `AddCleanUpVirtualizedItemHandler` |
| `VirtualizationMode` | enum | Says whether containers are thrown away or reused. | Values: `Standard`, `Recycling` |
| `ScrollUnit` | enum | Says whether scrolling moves by items or pixels. | Values: `Pixel`, `Item` |
| `VirtualizationCacheLength` | struct | Sets how much extra is prepared before and after the view. | `CacheBeforeViewport`, `CacheAfterViewport` |
| `VirtualizationCacheLengthUnit` | enum | Says what the cache length counts. | Values: `Pixel`, `Item`, `Page` |
| `VirtualizationCacheLengthConverter` | class | Turns text into a `VirtualizationCacheLength`. | Used by XAML and styles |
| `CleanUpVirtualizedItemEventArgs` | class | Lets you keep a container that is about to be removed. | `Value`, `UIElement`, `Cancel` |
| `CleanUpVirtualizedItemEventHandler` | delegate | Handles container cleanup. | Takes `object` and `CleanUpVirtualizedItemEventArgs` |

> [!IMPORTANT]
> **Limit: custom panels.** Only `VirtualizingStackPanel` and classes derived from it create items on demand. Other `VirtualizingPanel` subclasses receive every container.

<details>
<summary><code>VirtualizingPanel</code> members</summary>

Each `Get` and `Set` method throws `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetIsVirtualizing`, `SetIsVirtualizing` | method | `GetIsVirtualizing`: `(DependencyObject element)` returns `bool`<br>`SetIsVirtualizing`: `(DependencyObject element, bool value)` | Create controls only for visible items. Default: `true`. |
| `GetVirtualizationMode`, `SetVirtualizationMode` | method | `GetVirtualizationMode`: `(DependencyObject element)` returns `VirtualizationMode`<br>`SetVirtualizationMode`: `(DependencyObject element, VirtualizationMode value)` | Discard or reuse containers. Default: `Standard`. |
| `GetIsVirtualizingWhenGrouping`, `SetIsVirtualizingWhenGrouping` | method | `GetIsVirtualizingWhenGrouping`: `(DependencyObject element)` returns `bool`<br>`SetIsVirtualizingWhenGrouping`: `(DependencyObject element, bool value)` | Also virtualize grouped items. Default: `false`. |
| `GetScrollUnit`, `SetScrollUnit` | method | `GetScrollUnit`: `(DependencyObject element)` returns `ScrollUnit`<br>`SetScrollUnit`: `(DependencyObject element, ScrollUnit value)` | Scroll by items or pixels. Default: `Item`. |
| `GetCacheLength`, `SetCacheLength` | method | `GetCacheLength`: `(DependencyObject element)` returns `VirtualizationCacheLength`<br>`SetCacheLength`: `(DependencyObject element, VirtualizationCacheLength value)` | Extra area prepared around the view. Default: `1`. |
| `GetCacheLengthUnit`, `SetCacheLengthUnit` | method | `GetCacheLengthUnit`: `(DependencyObject element)` returns `VirtualizationCacheLengthUnit`<br>`SetCacheLengthUnit`: `(DependencyObject element, VirtualizationCacheLengthUnit value)` | What the length counts. Default: `Page`. |
| `GetIsContainerVirtualizable`, `SetIsContainerVirtualizable` | method | `GetIsContainerVirtualizable`: `(DependencyObject element)` returns `bool`<br>`SetIsContainerVirtualizable`: `(DependencyObject element, bool value)` | Whether one container may be released. Default: `true`. |
| `IsVirtualizingProperty`, `VirtualizationModeProperty`, `IsVirtualizingWhenGroupingProperty`, `ScrollUnitProperty` | field | `DependencyProperty` | Identifiers of the attached properties. |
| `CacheLengthProperty`, `CacheLengthUnitProperty`, `IsContainerVirtualizableProperty` | field | `DependencyProperty` | Identifiers of the other attached properties. |
| `ItemContainerGenerator` | property | `IItemContainerGenerator`, read-only | The generator the panel uses. |
| `CanHierarchicallyScrollAndVirtualize` | property | `bool`, read-only | Whether the panel can virtualize nested lists. |
| `CanHierarchicallyScrollAndVirtualizeCore` | property | `bool`, read-only | Protected. The override point for it. Default: `false`. |
| `GetItemOffset` | method | `(UIElement child)` returns `double` | The scroll position of a child. |
| `GetItemOffsetCore` | method | `(UIElement child)` returns `double` | Protected. The override point for it. |
| `BringIndexIntoViewPublic` | method | `(int index)` | Scrolls to the item at a position. |
| `BringIndexIntoView` | method | `(int index)` | Protected. The override point for it. |
| `ShouldItemsChangeAffectLayout` | method | `(bool areItemChangesLocal, ItemsChangedEventArgs args)` returns `bool` | Whether an item change needs a new layout. |
| `ShouldItemsChangeAffectLayoutCore` | method | `(bool areItemChangesLocal, ItemsChangedEventArgs args)` returns `bool` | Protected. The override point for it. |
| `AddInternalChild`, `InsertInternalChild`, `RemoveInternalChildRange` | method | `AddInternalChild`: `(UIElement child)`<br>`InsertInternalChild`: `(int index, UIElement child)`<br>`RemoveInternalChildRange`: `(int index, int range)` | Protected. Add or remove generated containers. |

</details>

<details>
<summary><code>VirtualizingStackPanel</code> members</summary>

The scrolling members work like those of [`StackPanel`](system-windows-controls.md#layout-panels-and-sizing).

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Orientation` | property | `Orientation` | Stacks items down or across. Default: `Vertical`. |
| `ScrollOwner` | property | `ScrollViewer` | The scroll viewer that the panel reports to. |
| `CanHorizontallyScroll`, `CanVerticallyScroll` | property | `bool` | Which directions may scroll. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | The current scroll position. |
| `SetHorizontalOffset`, `SetVerticalOffset` | method | `(double offset)` | Scroll to a position. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one small step. Throw `ArgumentOutOfRangeException` when child sizes add up to infinity and the scroll position is no longer a number. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. Throw `ArgumentOutOfRangeException` when child sizes add up to infinity and the scroll position is no longer a number. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` | Scroll as far as one mouse wheel notch. Throw `ArgumentOutOfRangeException` when child sizes add up to infinity and the scroll position is no longer a number. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` returns `Rect` | Scrolls until a child is in view. Throws `ArgumentOutOfRangeException` when child sizes add up to infinity and the scroll position is no longer a number. |
| `IsVirtualizingProperty`, `VirtualizationModeProperty` | field | `DependencyProperty` | Identifiers of the two settings shared with `VirtualizingPanel`. |
| `AddCleanUpVirtualizedItemHandler`, `RemoveCleanUpVirtualizedItemHandler` | method | `(DependencyObject element, CleanUpVirtualizedItemEventHandler handler)` | Add or remove a handler for container cleanup. A `null` argument throws `ArgumentNullException`. |
| `CleanUpVirtualizedItemEvent` | field | `RoutedEvent` | Identifier of the cleanup event. |

</details>

These structs pass sizes between a virtualizing panel and a nested list, such as a tree. You rarely use them unless you write your own panel.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HierarchicalVirtualizationConstraints` | struct | Tells a child list the visible area and cache size. | `Viewport`, `CacheLength`, `CacheLengthUnit` |
| `HierarchicalVirtualizationHeaderDesiredSizes` | struct | Reports the size of a node header. | `LogicalSize`, `PixelSize` |
| `HierarchicalVirtualizationItemDesiredSizes` | struct | Reports the total size of child items. | `LogicalSize`, `PixelSize`, `LogicalSizeInViewport`, `PixelSizeInViewport`, `LogicalSizeBeforeViewport`, `LogicalSizeAfterViewport`, `PixelSizeBeforeViewport`, `PixelSizeAfterViewport` |

## See also

- [System.Windows.Controls](system-windows-controls.md)
- [System.Windows.Controls.Primitives](system-windows-controls-primitives.md)
- [Collection views](../data/collection-views.md)
