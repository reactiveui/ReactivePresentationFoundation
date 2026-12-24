# TreeView

[Docs](../README.md) > [Controls](README.md) > TreeView

**In one line:** A `TreeView` shows items that contain other items, such as folders and files.

The user can open and close each branch.

## Show a small tree

Put an empty layout panel in your window to hold the tree:

```xml
<Grid x:Name="Root" />
```

Then create the tree in C#.

> [!IMPORTANT]
> **Limit: create `TreeView` in C#.** The portable XAML compiler does not accept `TreeView`, `TreeViewItem` or `HierarchicalDataTemplate` yet.

```csharp
using System.Windows.Controls;

var year8 = new TreeViewItem { Header = "Year 8", IsExpanded = true };
year8.Items.Add(new TreeViewItem { Header = "8 Red" });
year8.Items.Add(new TreeViewItem { Header = "8 Blue" });

var year9 = new TreeViewItem { Header = "Year 9" };
year9.Items.Add(new TreeViewItem { Header = "9 Red" });

var school = new TreeViewItem { Header = "School", IsExpanded = true };
school.Items.Add(year8);
school.Items.Add(year9);

var tree = new TreeView();
tree.Items.Add(school);
Root.Children.Add(tree);
```

A `TreeViewItem` is one branch. `Header` is its label. The items inside it are its children. A collapsed branch keeps its children but does not show them.

![A tree view with the expanded Year 8 branch showing two child items and the collapsed Year 9 branch.](../images/controls/tree-view-expanded-and-collapsed.jpg)

## Build the tree from data

Adding `TreeViewItem` objects by hand suits a small, fixed tree. For your own data, a `HierarchicalDataTemplate` is the usual WPF way.

A `HierarchicalDataTemplate` is a [data template](../data/data-templates.md) that also says where to find the children.

```csharp
using System.Collections.ObjectModel;

public sealed class Folder
{
    public required string Name { get; init; }

    public ObservableCollection<Folder> Children { get; } = [];
}
```

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

var label = new FrameworkElementFactory(typeof(TextBlock));
label.SetBinding(TextBlock.TextProperty, new Binding(nameof(Folder.Name)));

tree.ItemTemplate = new HierarchicalDataTemplate
{
    ItemsSource = new Binding(nameof(Folder.Children)),
    VisualTree = label,
};
tree.ItemsSource = folders;
```

This example builds the label with a [`FrameworkElementFactory`](../fundamentals/templates.md). Each child uses the same template, so the tree can be any depth. In an app, bind `ItemsSource` to a property of your data instead of setting it.

## Read the selected item

`TreeView` selects one item.

> [!WARNING]
> **Watch out: you cannot bind `SelectedItem`.** It is read-only. Handle `SelectedItemChanged` instead.

```csharp
tree.SelectedItemChanged += OnSelectedItemChanged;

private void OnSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
{
    if (e.NewValue is Folder folder)
    {
        TitleText.Text = folder.Name;
    }
}
```

`SelectedValuePath` names a property of the selected object. `SelectedValue` then gives that property.

## Control selection and opening from your data

The tree builds one `TreeViewItem`, its [item container](items-control.md), for each data object. Bind `IsSelected` and `IsExpanded` on each container with a style.

```csharp
var style = new Style(typeof(TreeViewItem));
style.Setters.Add(new Setter(TreeViewItem.IsExpandedProperty, new Binding("IsExpanded") { Mode = BindingMode.TwoWay }));
style.Setters.Add(new Setter(TreeViewItem.IsSelectedProperty, new Binding("IsSelected") { Mode = BindingMode.TwoWay }));
tree.ItemContainerStyle = style;
```

Add `IsExpanded` and `IsSelected` properties to your class. Raise `INotifyPropertyChanged` when they change.

## Use the keyboard

| Key | Result |
| --- | --- |
| Up, Down | Move between visible items. |
| Right | Open a branch, or move to its first child. |
| Left | Close a branch, or move to its parent. |
| Home, End | Go to the first or last visible item. |

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `TreeView.ItemsSource` | The top level items. |
| `TreeView.SelectedItem` | The selected object. Read-only. |
| `TreeView.SelectedValue`, `SelectedValuePath` | One property of the selection. |
| `TreeView.SelectedItemChanged` | Raised when the selection moves. |
| `TreeViewItem.Header` | The label. |
| `TreeViewItem.IsExpanded` | Whether the branch is open. |
| `TreeViewItem.IsSelected` | Whether the item is selected. |
| `TreeViewItem.Expanded`, `Collapsed` | Raised when a branch opens or closes. |
| `TreeViewItem.ExpandSubtree()` | Opens the item and everything below it. |

`Expanded`, `Collapsed`, `Selected` and `Unselected` are routed events, so one handler on the `TreeView` hears every item.

## Observe it reactively

This example writes the selected item each time it changes.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

var subscription = tree.ObserveSelectedItem()
    .Subscribe(static item => Debug.WriteLine($"Folder: {item}"));
```

`ObserveSelectedItemChanged()` gives the old and new values. On a `TreeViewItem`, use `ObserveExpanded()`, `ObserveCollapsed()` and `ObserveIsExpanded()`.

## Load children when a branch opens

```csharp
tree.AddHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(OnBranchExpanded));

private static void OnBranchExpanded(object sender, RoutedEventArgs e)
{
    if (e.OriginalSource is TreeViewItem { DataContext: Folder folder })
    {
        folder.LoadChildren();
    }
}
```

`LoadChildren` is a method you write. Never block the UI thread while it loads. See [threading](../fundamentals/threading.md).

## Speed up very large trees

A tree creates every visible branch by default. Turn on [virtualization](virtualization.md) for large trees:

```csharp
VirtualizingPanel.SetIsVirtualizing(tree, true);
VirtualizingPanel.SetVirtualizationMode(tree, VirtualizationMode.Recycling);
```

> [!NOTE]
> Set both **before the tree first shows**.

## Know what the tree does not do

- Double-clicking a branch does not open or close it. Use the expander arrow or the arrow keys.
- Typing letters does not jump to a matching item.

## Go deeper

The types are [`TreeView`](../reference/system-windows-controls-data-grid-and-lists.md) and [`TreeViewItem`](../reference/system-windows-controls-data-grid-and-lists.md).

### How it works

`TreeView` derives from `ItemsControl`. `TreeViewItem` derives from `HeaderedItemsControl`, so each branch is an items control of its own. An item that is already a `TreeViewItem` is its own container.

A change of selection runs in this order:

1. The new item's `IsSelected` becomes `true`.
2. The tree sets `SelectedItem`, then `SelectedValue`.
3. The tree clears `IsSelected` on the old item, which raises `Unselected`.
4. The tree raises `SelectedItemChanged`.
5. The new item raises `Selected`.

A change of `IsExpanded` shows or hides the items panel, raises `Expanded` or `Collapsed`, and asks for a new measure. A mouse press or keyboard focus on an item selects it. When the tree itself gets focus, it moves focus to the selected item, or to the first item.

If the selected item is removed, the selection moves to its parent. A removed top-level item passes the selection to the first item. An empty tree has a `null` selection.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `TreeView.SelectedValuePath` | `string` | empty | A property path on the selected object, such as `Owner.Name`. |
| `TreeViewItem.IsExpanded` | `bool` | `false` | Shows the children. |
| `TreeViewItem.IsSelected` | `bool` | `false` | Binds two-way by default. |
| `TreeViewItem.IsSelectionActive` | `bool`, read-only | `false` | `true` while keyboard focus is in the tree. |

The tree also changes three inherited defaults. `VirtualizingPanel.IsVirtualizing` is `false`. `VirtualizingPanel.ScrollUnit` is `Pixel`. `TreeViewItem.IsTabStop` is `false`.

These keys work as well as the ones in the table above:

| Key | Result |
| --- | --- |
| PageUp, PageDown | Go to the edge of the visible page, then move a page. |
| `*` on the number pad | Expand the selected item and its subtree. |
| `+` and `-` on the number pad | Expand or collapse the selected item. |
| Ctrl with arrows, Home, End or a page key | Scroll without moving the selection. |

Left and Right swap when `FlowDirection` is `RightToLeft`. Navigation skips disabled and hidden items.

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| `SelectedValuePath` names a missing property | `SelectedValue` is `null`. No exception. |
| The object in the path is a dictionary | RPF reads the name as a key. |
| `ExpandSubtree` on a virtualizing tree | It expands only the children that have a container now. |
| Change `VirtualizationMode` after the first layout | `InvalidOperationException` at the next layout. |
| A screen reader tool expands or selects a disabled item | `ElementNotEnabledException`. |

### Performance

A tree without virtualization creates a container for each item of each open branch. `ExpandSubtree` creates containers as it walks down, so a large subtree costs time and memory. PageUp and PageDown build a list of the visible containers on each press.

The tree copies `IsVirtualizing`, `IsVirtualizingWhenGrouping`, `VirtualizationMode` and `ScrollUnit` to each item, so set them on the tree only.

### Extend or replace it

A `TreeViewItem` template uses these names:

| Name | Type in the theme | Use |
| --- | --- | --- |
| `PART_Header` | `ContentPresenter` | Shows `Header`. RPF measures it for page keys and virtualization. |
| `ItemsHost` | `ItemsPresenter` | Holds the children. RPF reads its position when it virtualizes. |

The theme templates use triggers, not visual states. When `IsVirtualizing` is `true`, a theme trigger swaps the items panel to a `VirtualizingStackPanel`. It also sets `ScrollViewer.CanContentScroll` to `True`. Keep both triggers in your own template.

Override `OnSelectedItemChanged`, `ExpandSubtree`, `OnExpanded`, `OnCollapsed`, `OnSelected` and `OnUnselected` in a subclass.

Screen reader tools see a `Tree` with `TreeItem` children. The tree supports the selection pattern, with one selection at most. An item supports selection, scroll into view and, when it has children, expand and collapse.

### Source

- `src/RPF.PresentationFramework/TreeView.cs`
- `src/RPF.PresentationFramework/TreeView.Keys.cs`
- `src/RPF.PresentationFramework/TreeViewItem.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/TreeViewStyles.cs`

## See also

- [Data templates](../data/data-templates.md)
- [Headered controls](headered-controls.md)
- [ItemsControl](items-control.md)
