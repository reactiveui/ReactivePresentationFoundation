# TabControl

[Docs](../README.md) > [Controls](README.md) > TabControl

**In one line:** A `TabControl` shows several pages in one space, and the user picks one by its tab.

## Show two tabs

```xml
<TabControl>
    <TabItem Header="General">
        <CheckBox Content="Start with the computer" />
    </TabItem>
    <TabItem Header="About">
        <TextBlock Text="My app" />
    </TabItem>
</TabControl>
```

Each `TabItem` has a `Header` for its tab and `Content` for its page.

![A tab control with two tab headers, General and About. General is selected, and the content area below shows its check box.](../images/controls/tab-control-parts.jpg)

## Move the tabs

```xml
<TabControl TabStripPlacement="Left">
```

The values are `Top` (default), `Bottom`, `Left` and `Right`. At the top or bottom, tabs that do not fit use more rows.

## Select a tab from code

```csharp
settingsTabs.SelectedIndex = 1;
```

## Make tabs from data

`ItemTemplate` draws each tab and `ContentTemplate` draws the selected page.

```xml
<TabControl ItemsSource="{Binding Documents}">
    <TabControl.ItemTemplate>
        <DataTemplate>
            <TextBlock Text="{Binding Name}" />
        </DataTemplate>
    </TabControl.ItemTemplate>
    <TabControl.ContentTemplate>
        <DataTemplate>
            <TextBox Text="{Binding Text}" AcceptsReturn="True" />
        </DataTemplate>
    </TabControl.ContentTemplate>
</TabControl>
```

See [data templates](../data/data-templates.md).

## Keep each page's state

By default, one presenter shows the selected page. Pages built from a data template get new data when you switch.

Set `RetainsContent="True"` to keep the elements of each page that you have visited. The scroll position and [caret](../documents/rich-text-editing.md) then stay where the user left them. This uses more memory.

> [!IMPORTANT]
> **Limit: Portable backend only.** `RetainsContent` is an RPF addition that WPF does not have. It works only with the `Portable` backend.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `SelectedIndex`, `SelectedItem` | The selected tab. |
| `SelectedContent` | The content of the selected tab. |
| `TabStripPlacement` | Edge that holds the tabs. |
| `ContentTemplate` | How to draw page data. |
| `RetainsContent` | Keeps page elements. |
| `SelectionChanged` | Raised when the selection changes. |

## Observe it reactively

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = settingsTabs.ObserveSelectedIndex()
    .Subscribe(static index => Console.WriteLine($"Tab {index}"));
```

> [!WARNING]
> **Watch out: events from inner lists.** `SelectionChanged` also travels up from lists inside a page. Observing `SelectedIndex` avoids that confusion.

See [the reactive guide](../reactive/README.md).

## Replace the look

> [!NOTE]
> A replacement [template](../fundamentals/templates.md) for `TabControl` needs a `ContentPresenter` named **`PART_SelectedContentHost`** to show the selected page.

## Go deeper

See the [reference row](../reference/system-windows-controls-data-grid-and-lists.md) for `TabControl`.

### How it works

`TabControl` is a [selector](selector.md). It builds a `TabItem` for each item and puts the headers in the template's `TabPanel`. One presenter shows the content of the selected tab.

When items exist and none is selected, the first enabled tab is selected. When you remove the selected tab, the tab before it is selected.

A selection change runs in this order:

1. `SelectedContent` and its template are updated.
2. Each `TabItem.IsSelected` is updated, and `Selected` or `Unselected` is raised.
3. `SelectionChanged` is raised.

With `RetainsContent`, each visited page keeps its own `ContentPresenter`. The presenters you leave are collapsed, not destroyed. A page is rebuilt when its content, template, selector or string format changes.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `TabStripPlacement` | `Dock` | `Top` | Edge that holds the headers. |
| `ContentTemplate`, `ContentTemplateSelector`, `ContentStringFormat` | template, selector, `string` | `null` | How page content shows. |
| `SelectedContent`, `SelectedContentTemplate`, `SelectedContentTemplateSelector`, `SelectedContentStringFormat` | read-only | `null` | What the presenter shows now. |
| `RetainsContent` | `bool` | `false` | Keeps visited pages. |
| `TabItem.IsSelected` | `bool` | `false` | Selects one tab. |

A `TabItem` with its own content template, selector or format replaces all three from the control.

### Keyboard and accessibility

| Input | Effect |
| --- | --- |
| Left and Right, on a header of a top or bottom strip | Previous or next tab. Wraps around. |
| Up and Down, on a header of a left or right strip | Previous or next tab. Wraps around. |
| Home, End | First or last tab. |
| Ctrl+Tab, Ctrl+Shift+Tab | Next or previous tab, from inside a page too. |
| Space or Enter on a header | Selects it. |
| Left press or keyboard focus on a header | Selects it. |
| Access key in a header | Focuses and selects it. |

Keys skip disabled and hidden tabs. The automation peers report the `Tab` and `TabItem` control types.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A `TabItem` already in another `TabControl` | `InvalidOperationException`. |
| A `TabItem` that already has a visual parent | `InvalidOperationException`. |
| An item container that is not a `TabItem` | `InvalidOperationException`. |
| `TabStripPlacement` set to an undefined value | `ArgumentException`. |

### Performance

`RetainsContent` trades memory for speed: each visited page stays alive. Without it, only the selected page has elements.

### Extend or replace it

The template needs a `ContentPresenter` named `PART_SelectedContentHost`. Its `ContentSource` is `SelectedContent`. Put a `TabPanel` with `IsItemsHost="True"` where the headers go.

`TabPanel` lays a top or bottom strip in rows. The row with the selected tab sits next to the page. A left or right strip is always one column.

### Differences from WPF

- `RetainsContent` is new in RPF.
- Arrow keys do not mirror in right-to-left layouts. Left always goes to the previous tab.

### Source

- `src/RPF.PresentationFramework/TabControl.cs`
- `src/RPF.PresentationFramework/TabItem.cs`
- `src/RPF.PresentationFramework/TabPanel.cs`
- `src/RPF.PresentationFramework/RetainedTabPresentation.cs`

## See also

- [Selection](selector.md)
- [Expander](expander.md)
- [Frame and Page](frame-and-page.md)
