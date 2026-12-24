# DataGrid

[Docs](../README.md) > [Controls](README.md) > DataGrid

**In one line:** a `DataGrid` shows data as a table that the user can sort, edit and change.

The user can also add and delete rows. It is the usual WPF control for a table that the user works with.

![A table with column headers Name, Year and House. A narrow row header starts each row. The selected row is highlighted, and a row details panel sits under it. One cell is labeled.](../images/controls/data-grid-parts.jpg)

> [!IMPORTANT]
> **Limit: create the grid in C#.** The portable XAML compiler does not accept `DataGrid` or its columns yet.

## Show a table

Put an empty layout panel in your window to hold the grid:

```xml
<Grid x:Name="Root" />
```

```csharp
using System.Collections.ObjectModel;

public sealed class Pupil
{
    public string Name { get; set; } = string.Empty;

    public int Year { get; set; }

    public bool IsPresent { get; set; }
}
```

```csharp
using System.Windows.Controls;

ObservableCollection<Pupil> pupils = [new() { Name = "Ari", Year = 8 }];

var grid = new DataGrid { ItemsSource = pupils };
Root.Children.Add(grid);
```

The grid makes one column for each public property. The `ObservableCollection<T>` tells the grid when rows are added or removed.

These examples set `ItemsSource` directly to stay short. In an app, bind it to a property of your view model:

```csharp
using System.Windows.Controls;
using System.Windows.Data;

grid.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Pupils"));
```

## Define your own columns

Turn off automatic columns and add the ones you want:

```csharp
using System.Windows.Controls;
using System.Windows.Data;

var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = pupils };
grid.Columns.Add(new DataGridTextColumn
{
    Header = "Name",
    Binding = new Binding(nameof(Pupil.Name)),
    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
});
grid.Columns.Add(new DataGridTextColumn { Header = "Year", Binding = new Binding(nameof(Pupil.Year)) });
grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Present", Binding = new Binding(nameof(Pupil.IsPresent)) });
```

| Column type | Shows |
| --- | --- |
| `DataGridTextColumn` | Text. |
| `DataGridCheckBoxColumn` | A check box for `bool` values. |
| `DataGridComboBoxColumn` | A drop-down list. |
| `DataGridHyperlinkColumn` | A link. |
| `DataGridTemplateColumn` | Controls you choose. |

A `Star` width gives the column the space that is left. `DataGridLength.Auto` fits the content. A number sets a fixed width.

## Draw your own cells

A template column takes a data template for viewing and another for editing.

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

var bar = new FrameworkElementFactory(typeof(ProgressBar));
bar.SetBinding(RangeBase.ValueProperty, new Binding("Score") { Mode = BindingMode.OneWay });

var slider = new FrameworkElementFactory(typeof(Slider));
slider.SetValue(RangeBase.MaximumProperty, 100.0);
slider.SetBinding(RangeBase.ValueProperty, new Binding("Score") { Mode = BindingMode.TwoWay });

grid.Columns.Add(new DataGridTemplateColumn
{
    Header = "Score",
    SortMemberPath = "Score",
    CellTemplate = new DataTemplate { VisualTree = bar },
    CellEditingTemplate = new DataTemplate { VisualTree = slider },
});
```

The templates here are built with [`FrameworkElementFactory`](../fundamentals/templates.md).

## Offer a list in a cell

```csharp
grid.Columns.Add(new DataGridComboBoxColumn
{
    Header = "House",
    ItemsSource = new[] { "Red", "Blue", "Green" },
    SelectedItemBinding = new Binding("House"),
});
```

## Change the automatic columns

Keep automatic columns and adjust each one as the grid makes it. Add the handler before you set `ItemsSource`:

```csharp
grid.AutoGeneratingColumn += OnAutoGeneratingColumn;

private static void OnAutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
{
    if (e.PropertyName == nameof(Pupil.IsPresent))
    {
        e.Column.Header = "Here today";
    }
    else if (e.PropertyName == "Id")
    {
        e.Cancel = true;
    }
}
```

The grid picks the column type from the property type:

| Property type | Column |
| --- | --- |
| `bool` or `bool?` | Check box |
| `Uri` | Hyperlink |
| `enum` | Combo box |
| Anything else | Text |

A `[Browsable(false)]` property gets no column. A `[DisplayName]` attribute sets the header.

## Edit cells

The user starts an edit with F2 or by typing. A click selects a cell but does not edit it. Then:

| Key | Result |
| --- | --- |
| Enter | Commit and move down. |
| Tab or Shift+Tab | Move to the next or previous cell. |
| Escape | Cancel the cell. Press again to cancel the row. |

To commit means to keep the new value. A finished cell does not finish the row. Until the row is committed, you can still cancel its changes.

Set `IsReadOnly` to `true` to block editing on the grid or on one column. Call `BeginEdit()`, `CommitEdit()` or `CancelEdit()` to control editing from code.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    direction LR
    state "Viewing" as Viewing
    state "Editing a cell" as Cell
    state "Row still in edit" as Row
    [*] --> Viewing
    Viewing --> Cell: Begin edit
    Cell --> Cell: Commit refused
    Cell --> Row: Commit or cancel the cell
    Row --> Cell: Edit another cell in the row
    Cell --> Viewing: Enter commits cell and row
    Row --> Viewing: Commit or cancel the row
```

## React to editing

`CellEditEnding` and `RowEditEnding` are raised before the edit is committed. Set `e.Cancel = true` to keep the user in the cell.

```csharp
grid.CellEditEnding += OnCellEditEnding;

private static void OnCellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
{
    if (e.EditAction == DataGridEditAction.Commit
        && e.EditingElement is TextBox { Text.Length: 0 })
    {
        e.Cancel = true;
    }
}
```

## Check values with rules

A validation rule accepts or rejects a value. See [validation](../data/validation.md). Add rules to `RowValidationRules`, or to a column binding.

A rejected value keeps the cell in edit mode. `RowValidationErrorTemplate` changes the error mark on the row.

> [!TIP]
> For new code, put the checks in your data object with **`INotifyDataErrorInfo`**. The same checks then work in every control.

Validation rules suit checks that belong to one column.

## Add and delete rows

`CanUserAddRows` is `true` by default. It adds an empty row at the bottom. The user edits it to create an item.

> [!WARNING]
> **Watch out: adding rows needs the right list.** The list must support adding, and the item type needs a parameterless constructor. It does not work on an array.

To set up a new item, handle `InitializingNewItem`:

```csharp
grid.InitializingNewItem += OnInitializingNewItem;

private static void OnInitializingNewItem(object sender, InitializingNewItemEventArgs e)
{
    if (e.NewItem is Pupil pupil)
    {
        pupil.Year = 8;
    }
}
```

`CanUserDeleteRows` lets the user press Delete to remove selected rows.

## Select rows or cells

| Property | Values |
| --- | --- |
| `SelectionMode` | `Single`, `Extended` (default) |
| `SelectionUnit` | `FullRow` (default), `Cell`, `CellOrRowHeader` |

For whole rows, use `SelectedItem`, `SelectedItems` and `SelectionChanged`, as on any [selector](selector.md). For cells, use `SelectedCells`, `CurrentCell` and `SelectedCellsChanged`.

`SelectAllCells()` and `UnselectAllCells()` change the cell selection. `ScrollIntoView(item)` scrolls to a row.

## Sort the rows

The user clicks a header to sort, and clicks again to reverse. Set `CanUserSortColumns` to `false` to stop this, or `CanUserSort` on one column.

A template column needs `SortMemberPath` to say which property to sort by.

To sort from code:

```csharp
using System.ComponentModel;

grid.Items.SortDescriptions.Add(
    new SortDescription(nameof(Pupil.Name), ListSortDirection.Ascending));
```

To replace the sort behavior, handle `Sorting` and set `e.Handled = true`.

## Group the rows

Add a group description to the [collection view](../data/collection-views.md).

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

var view = CollectionViewSource.GetDefaultView(pupils);
view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Pupil.Year)));

var heading = new FrameworkElementFactory(typeof(TextBlock));
heading.SetBinding(TextBlock.TextProperty, new Binding("Name") { StringFormat = "Year {0}" });
grid.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = heading } });
```

## Show details under a row

```csharp
var notes = new FrameworkElementFactory(typeof(TextBlock));
notes.SetBinding(TextBlock.TextProperty, new Binding("Notes"));

grid.RowDetailsTemplate = new DataTemplate { VisualTree = notes };
```

`RowDetailsVisibilityMode` can be `Collapsed`, `Visible` or `VisibleWhenSelected` (default). Use `SetDetailsVisibilityForItem(item, Visibility.Visible)` for one row.

## Copy to the clipboard

The user presses Ctrl+C to copy the selected cells as text. `ClipboardCopyMode` is `ExcludeHeader` (default), `IncludeHeader` or `None`. Handle `CopyingRowClipboardContent` to change what a row copies.

## Freeze and arrange columns

`FrozenColumnCount` keeps the first columns in place while the others scroll sideways:

```csharp
grid.FrozenColumnCount = 1;
```

By default the user can drag headers to reorder columns and drag edges to resize them. Turn these off with `CanUserReorderColumns` and `CanUserResizeColumns`. `DisplayIndex` sets the order from code.

## Most used members

| Member | What it does |
| --- | --- |
| `AutoGenerateColumns` | Makes columns from the item type. |
| `Columns` | Your columns. |
| `IsReadOnly` | Blocks editing. |
| `HeadersVisibility` | Shows column headers, row headers, both or neither. |
| `GridLinesVisibility` | Which lines to draw. |
| `AlternatingRowBackground` | The color of every second row. |
| `RowHeight`, `ColumnWidth` | Default sizes. |
| `RowStyle`, `CellStyle` | Styles for rows and cells. |
| `LoadingRow` | Raised when a row is prepared. |

> [!IMPORTANT]
> **Limit: some grid-wide settings have no effect yet.** This applies to `CellStyle`, `ColumnHeaderStyle`, `ColumnWidth`, `MinColumnWidth` and `MaxColumnWidth`. Set `CellStyle`, `HeaderStyle`, `Width`, `MinWidth` and `MaxWidth` on each column.

## Observe it reactively

This example reports each sort and each move of the current cell.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

var sorting = grid.ObserveSorting()
    .Subscribe(static e => Debug.WriteLine($"Sorting {e.Column.Header}"));
var cell = grid.ObserveCurrentCellChanged()
    .Subscribe(static _ => Debug.WriteLine("Current cell moved"));
```

Others include `ObserveSelectedCellsChanged()`, `ObserveCellEditEnding()`, `ObserveRowEditEnding()`, `ObserveAutoGeneratingColumn()`, `ObserveAddingNewItem()` and `ObserveLoadingRow()`.

## Handle large data

The grid creates controls only for rows on screen. This is row [virtualization](virtualization.md), and `EnableRowVirtualization` is `true` by default. For tables with many columns, virtualize the columns too:

```csharp
grid.EnableColumnVirtualization = true;
```

> [!WARNING]
> **Watch out: rows are reused.** The grid reuses row controls, so do not keep state in one. Keep it in your data object.

## Know the limits

- Clicking a second header replaces the sort. You cannot sort by two columns from the headers. Add more sort descriptions in code instead.
- The grid copies to the clipboard. It does not paste from it.

## Go deeper

[`DataGrid`](../reference/system-windows-controls-data-grid-and-lists.md) derives from `MultiSelector`.

### How it works

The grid makes one `DataGridRow` for each item and one `DataGridCell` for each visible column. Rows come from a `DataGridRowsPresenter` in recycling mode. With column virtualization on, only frozen columns and columns in view have cells.

Columns are generated from the item properties when `ItemsSource` changes, or at the first measure. Changing `ItemsSource` removes generated columns and keeps yours. A read-only property gives a read-only column.

An `Auto` column grows to the widest header or cell measured so far. It does not shrink. Rows that were never shown do not count. `Star` columns share the width that other columns leave.

The grid edits items through `IEditableCollectionView`. Each row has a binding group, so bound values reach the object when the row is committed.

### Events in order

| Step | Events |
| --- | --- |
| Start on the new item row | `AddingNewItem`, `InitializingNewItem` |
| Start an edit | `BeginningEdit`, then `PreparingCellForEdit` |
| Commit | `CellEditEnding`, then `RowEditEnding` when the row ends |
| Cancel | `CellEditEnding`, then `RowEditEnding`, each with `Cancel` as the action |
| Sort | `Sorting` |
| Generate columns | `AutoGeneratingColumn` for each, then `AutoGeneratedColumns` |

`LoadingRow` is raised each time a row is prepared for an item, including reused rows. `UnloadingRow` is raised when the row is cleared.

### Every option

| Property | Default | Effect |
| --- | --- | --- |
| `AutoGenerateColumns` | `true` | Creates columns from the item type. |
| `CanUserAddRows` | `true` | Shows the new item row. |
| `CanUserDeleteRows` | `true` | Delete removes selected rows, with no question. |
| `CanUserReorderColumns`, `CanUserResizeColumns`, `CanUserResizeRows`, `CanUserSortColumns` | `true` | What the user can change. |
| `SelectionMode` | `Extended` | One or many. |
| `SelectionUnit` | `FullRow` | Rows, cells or both. |
| `EnableRowVirtualization` | `true` | Creates only the rows on screen. |
| `EnableColumnVirtualization` | `false` | Creates only the cells on screen. |
| `FrozenColumnCount` | `0` | Columns that do not scroll. |
| `GridLinesVisibility`, `HeadersVisibility` | `All` | Lines and headers on show. |
| `HorizontalGridLinesBrush`, `VerticalGridLinesBrush` | Black | Line colors. |
| `RowHeight`, `RowHeaderWidth`, `ColumnHeaderHeight` | `NaN` | Sized to fit. The row header is 16 units wide. |
| `RowDetailsVisibilityMode` | `VisibleWhenSelected` | When details show. |
| `ClipboardCopyMode` | `ExcludeHeader` | What Ctrl+C copies. |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | `Auto` | Scroll bars. |

A column has `Width` `Auto`, `MinWidth` 20, no maximum, and `DisplayIndex` `-1` until it is placed.

`CanUserAddRows` reads as `false` when the grid is read-only or disabled, or the list cannot add.

### Keyboard, mouse and automation

| Input | Result |
| --- | --- |
| Arrow keys | Move the current cell and select it. |
| Shift+arrow | The same. It does not extend the selection. |
| F2, or typing | Starts an edit. |
| Ctrl+click | Adds or removes a row or cell. |
| Shift+click | Selects a range of rows. It does not work on cells. |
| Tab past the last cell | Leaves the grid. |
| Escape while dragging a header | Cancels the drag. |

UI Automation sees a `DataGrid` with the grid, table and selection patterns. Cells offer grid item, table item, value and scroll item patterns.

### Exceptions and edge cases

| Exception | Call | Condition |
| --- | --- | --- |
| `ArgumentOutOfRangeException` | `ColumnFromDisplayIndex` | The index is not a column. |
| `ArgumentException` | `ScrollIntoView(item, column)` | The column belongs to another grid. |
| `ArgumentException` | `FrozenColumnCount` | The value is negative. |
| `InvalidOperationException` | Generating an `enum` column | Dynamic code is off and the type is not registered. |

A `FrozenColumnCount` above the number of columns is lowered to that number. A column with no `SortMemberPath` does not sort on a header click. Bound columns take the path from their binding.

`SelectedCells` is read-only. Change it with `SelectAllCells()`, `UnselectAllCells()` or the selected items.

### Performance

- Keep row virtualization on for long lists.
- Turn on column virtualization for wide tables.
- The grid keeps one entry for every selected cell, also in row selection. Selecting all of a large table costs memory and time.
- Fixed or `Star` widths avoid re-measuring columns as new content appears.

### Extend or replace it

- Derive from `DataGridBoundColumn` or `DataGridColumn` to make a column type. Override `GenerateElement` and `GenerateEditingElement`.
- A column header template needs `Thumb` parts named `PART_LeftHeaderGripper` and `PART_RightHeaderGripper` for resizing.
- A row header uses `PART_TopHeaderGripper` and `PART_BottomHeaderGripper`.
- In a [Native AOT](../platform/native-aot-and-trimming.md) app, an automatic `enum` column may be unable to list the values. Register the type once at startup:

```csharp
RPF.DataGridEnumValuesRegistration<House>.Register();
```

This is an RPF addition. The `AppContext` switch `RPF.DataGridEnumDynamicCodeFallbackEnabled` set to `false` also requires registration.

> [!IMPORTANT]
> **Limit: this prepares for the future.** A `Portable` app cannot be published as Native AOT yet.

### Differences from WPF

- A click on the current cell does not start an edit.
- The key you type to start an edit is not entered into the cell.
- Shift does not extend a selection from the keyboard, or across cells.
- Copy puts plain tab-separated text on the clipboard.
- Double-clicking a column edge does not fit the column.

### Source

- `src/RPF.PresentationFramework/Controls/DataGrid.cs` and the `DataGrid.*.cs` files
- `src/RPF.PresentationFramework/Controls/DataGridColumn.cs`
- `src/RPF.PresentationFramework/Controls/DataGridCell.cs`
- `src/RPF.PresentationFramework/DataGridEnumValuesRegistry.cs`

## See also

- [ListView](list-view.md)
- [Validation](../data/validation.md)
- [Collection views](../data/collection-views.md)
- [Virtualization](virtualization.md)
