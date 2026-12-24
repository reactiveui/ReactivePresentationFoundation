# ListView and GridView

[Docs](../README.md) > [Controls](README.md) > ListView and GridView

**In one line:** a `ListView` with a `GridView` shows items as rows of columns.

`ListView` is a [ListBox](list-box.md). Use it for tables that the user mostly reads. Use a [DataGrid](data-grid.md) when the user must edit cells.

## Show a table

Put an empty layout panel in your window to hold the list:

```xml
<Grid x:Name="Root" />
```

Then create the list in C#.

> [!IMPORTANT]
> **Limit: create the list in C#.** The portable XAML compiler does not accept `ListView` or `GridView` yet.

```csharp
using System.Windows.Controls;
using System.Windows.Data;

var view = new GridView();
view.Columns.Add(new GridViewColumn
{
    Header = "Name",
    DisplayMemberBinding = new Binding(nameof(Pupil.Name)),
    Width = 160,
});
view.Columns.Add(new GridViewColumn
{
    Header = "Year",
    DisplayMemberBinding = new Binding(nameof(Pupil.Year)),
});

var pupilList = new ListView { View = view };
pupilList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Pupils"));
Root.Children.Add(pupilList);
```

A view is the object that decides how a `ListView` draws its items. `GridView` is the view that draws columns. `DisplayMemberBinding` binds each cell to a property of the item.

A column with no `Width` sizes itself to fit its header and the cells you can see.

![A list view with the column headers Name and Year above three rows of pupils. The second row, Ben in year 9, is selected.](../images/controls/list-view-columns-and-rows.jpg)

> [!TIP]
> **`DataGrid`** is the simpler choice when the user must sort by clicking a header. It does this without extra code.

```csharp
using System.Windows.Controls;
using System.Windows.Data;

var table = new DataGrid();
table.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Pupils"));
```

## Draw a cell your own way

Set `CellTemplate` to a data template.

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

var box = new FrameworkElementFactory(typeof(CheckBox));
box.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(Pupil.IsPresent)));

view.Columns.Add(new GridViewColumn
{
    Header = "Present",
    CellTemplate = new DataTemplate { VisualTree = box },
});
```

The code builds the template with a [`FrameworkElementFactory`](../fundamentals/templates.md).

> [!WARNING]
> **Watch out: `CellTemplate` ignored.** `DisplayMemberBinding` wins over `CellTemplate`. Set only one of them on a column.

## Read the selection

`ListView` selection is `ListBox` selection. Use `SelectedItem`, `SelectedItems`, `SelectionMode` and `SelectionChanged`.

```csharp
pupilList.SetBinding(Selector.SelectedItemProperty, new Binding("CurrentPupil") { Mode = BindingMode.TwoWay });
```

## Resize and reorder columns

The user can:

- drag the edge of a header to resize the column
- double-click that edge to size the column to fit
- drag a header to move the column

Press Escape to cancel a drag. To stop column moves, set `AllowsColumnReorder = false` on the `GridView`.

## Sort when a header is clicked

A `ListView` does not sort by itself. Handle the header click and add a sort description. A sort description names a property and a direction.

```csharp
using System.ComponentModel;
using System.Windows.Controls.Primitives;

pupilList.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnHeaderClick));

private static void OnHeaderClick(object sender, RoutedEventArgs e)
{
    if (sender is not ListView list || e.OriginalSource is not GridViewColumnHeader { Column.Header: "Name" })
    {
        return;
    }

    list.Items.SortDescriptions.Clear();
    list.Items.SortDescriptions.Add(new SortDescription(nameof(Pupil.Name), ListSortDirection.Ascending));
}
```

See [collection views](../data/collection-views.md).

## Most used members

| Member | What it does |
| --- | --- |
| `ListView.View` | The view, usually a `GridView`. |
| `GridView.Columns` | The columns, in display order. |
| `GridView.AllowsColumnReorder` | Lets the user drag headers. |
| `GridViewColumn.Header` | The heading. |
| `GridViewColumn.DisplayMemberBinding` | The property shown in each cell. |
| `GridViewColumn.CellTemplate` | Draws a cell your own way. |
| `GridViewColumn.Width` | A fixed width. Leave it unset for automatic. |
| `GridViewColumn.HeaderTemplate` | Draws the heading your own way. |

## Observe it reactively

This example writes each selected row.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ReactiveUI.Primitives;

var subscription = pupilList.ObserveSelectedItem()
    .Subscribe(static item => Debug.WriteLine($"Row: {item}"));
```

`ObserveView()` reports the current view. `ObserveSelectionChanged()` reports each selection change.

> [!IMPORTANT]
> **Limit: no cell editing or sorting.** A `GridView` shows and selects rows. It has no built-in cell editing or sorting.

## Style the headers

The `GridView` has `ColumnHeaderContainerStyle`, `ColumnHeaderTemplate`, `ColumnHeaderContextMenu` and `ColumnHeaderToolTip` for all headers. A column can override them with `HeaderContainerStyle` and `HeaderTemplate`.

```csharp
var headerStyle = new Style(typeof(GridViewColumnHeader));
headerStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
view.ColumnHeaderContainerStyle = headerStyle;
```

## Go deeper

Type rows: [`ListView`](../reference/system-windows-controls-data-grid-and-lists.md#lists-drop-downs-tabs-and-trees), [`GridView` and `GridViewColumn`](../reference/system-windows-controls-data-grid-and-lists.md#columns-in-a-listview).

### How it works

`ListView` derives from `ListBox`, and its containers are `ListViewItem`. When `View` is set, the view supplies the style key of the list and of each item. Changing `View` on a loaded list rebuilds the containers.

A `GridView` row draws one child for each column:

- With `DisplayMemberBinding`, the child is a `TextBlock` with that binding.
- Otherwise it is a `ContentPresenter` with `CellTemplate` and `CellTemplateSelector`.

A column with no `Width` takes the widest header or cell that has been measured. Its width grows as wider cells appear. Double-clicking the header edge fits the column again.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `ListView.SelectionMode` | `SelectionMode` | `Extended` | `ListView` changes the `ListBox` default. |
| `ListView.View` | `ViewBase` | `null` | With no view, items look like list items. |
| `GridView.AllowsColumnReorder` | `bool` | `true` | Allows header drags. |
| `GridView.ColumnHeaderStringFormat` | `string` | `null` | Formats header text. |
| `GridView.ColumnHeaderTemplateSelector` | `DataTemplateSelector` | `null` | Picks a header template. |
| `GridViewColumn.Width` | `double` | `NaN` | `NaN` sizes to content. |
| `GridViewColumn.ActualWidth` | `double` | | Read-only. The width in use. |
| `GridViewColumn.HeaderStringFormat` | `string` | `null` | Formats one header. |

`DisplayMemberBinding` is a plain property, not a dependency property. `GridViewColumn` raises `PropertyChanged` when its settings change.

The headers are `GridViewColumnHeader` buttons, so they raise `Click`. The keyboard, selection and event rules are those of [ListBox](list-box.md).

The automation peer reports a `DataGrid` with grid and table patterns when the view is a `GridView`.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| One view object given to two lists | `InvalidOperationException`. |
| One column in two column collections | `InvalidOperationException`. |
| Something other than a column added to a `GridView` | `InvalidOperationException`. |
| `Columns` changed while a header is dragged | `InvalidOperationException`. |

### Performance

Rows are virtualized as in a `ListBox`. A column with no `Width` measures the cells that are built, not every item. Set `Width` to skip that measurement.

### Extend or replace it

Derive from `ViewBase` to write your own view. The header template uses `PART_HeaderGripper` for resizing. The header row template uses `PART_FloatingHeaderCanvas` for the dragged header.

#### Keep a custom header class in a trimmed app

This matters for [trimming and Native AOT](../platform/native-aot-and-trimming.md). A `Portable` app cannot be published either way yet. You need this today only if your project sets `RPF.ReflectionFallbackEnabled` to `false`.

You can derive your own class from `GridViewColumnHeader`. With that switch off, register the class once:

```csharp
RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(MyHeader));
```

> [!WARNING]
> **Watch out: unregistered header class.** Without this, a dragged header shows as a plain `GridViewColumnHeader`.

The registry is an RPF addition. WPF does not have it. `Register` throws `ArgumentException` for a type that is not a header class.

### Source

- `src/RPF.PresentationFramework/ListView.cs`
- `src/RPF.PresentationFramework/GridView.cs`
- `src/RPF.PresentationFramework/GridViewColumn.cs`
- `src/RPF.PresentationFramework/GridViewRowPresenter.cs`
- `src/RPF.PresentationFramework/GridViewColumnHeader.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ListViewStyles.cs`

## See also

- [DataGrid](data-grid.md)
- [ListBox](list-box.md)
- [Virtualization](virtualization.md)
