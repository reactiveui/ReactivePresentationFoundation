# WrapPanel

[Docs](../README.md) > [Controls](README.md) > WrapPanel

**In one line:** A `WrapPanel` places child elements in a row and starts a new row when space runs out.

Use it for tags, toolbars and picture tiles.

## Wrap a row of buttons

```xml
<WrapPanel>
    <Button Content="Red" Margin="4" />
    <Button Content="Green" Margin="4" />
    <Button Content="Blue" Margin="4" />
</WrapPanel>
```

Make the window narrow and the buttons move to new rows.

![A WrapPanel with six equal items. Items 1 to 4 fill the first row. The space left is too small for another, so items 5 and 6 start a second row.](../images/controls/wrap-panel-second-row.jpg)

## Give every item the same size

```xml
<WrapPanel ItemWidth="120" ItemHeight="80">
    <Border Background="LightSteelBlue" Margin="4" />
    <Border Background="LightSteelBlue" Margin="4" />
</WrapPanel>
```

## Wrap into columns

```xml
<WrapPanel Orientation="Vertical" Height="200">
```

The panel fills a column from top to bottom, then starts the next column.

## Use it as the layout of a list

You can choose the panel that an [items control](items-control.md) uses.

> [!IMPORTANT]
> **Limit: create `ItemsPanelTemplate` in C#.** The portable XAML compiler does not accept `ItemsPanelTemplate` yet.

```xml
<ListBox x:Name="Tags" ScrollViewer.HorizontalScrollBarVisibility="Disabled" />
```

```csharp
Tags.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
```

See [templates](../fundamentals/templates.md) for `FrameworkElementFactory`.

Disabling the horizontal scroll bar gives the panel a fixed width, so it can wrap.

> [!WARNING]
> **Watch out: every item is created.** A `WrapPanel` does not [virtualize](virtualization.md), so keep such lists short.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Orientation` | `Horizontal` fills rows. `Vertical` fills columns. |
| `ItemWidth`, `ItemHeight` | A fixed size for every child. |

## Observe it reactively

```csharp
using ReactiveUI.Primitives;

var subscription = tiles.ObserveItemWidth()
    .Subscribe(static width => Console.WriteLine($"Tile width: {width}"));
```

This example writes the item width when it changes. See [the reactive guide](../reactive/README.md).

## Go deeper

The type is [`WrapPanel`](../reference/system-windows-controls.md).

### How it works

Measure offers each child `ItemWidth` and `ItemHeight`, or the available size where those are not set. It adds children to a line until the next one does not fit. A line always takes at least one child, even one that is too big.

The panel asks for the length of its longest line, and the sum of the line thicknesses. Arrange builds the lines again from the final size. Each child gets its own length along the line and the full thickness of the line.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Horizontal` | A change asks for a new measure. |
| `ItemWidth` | `double` | `NaN` | `NaN` means each child's own width. |
| `ItemHeight` | `double` | `NaN` | `NaN` means each child's own height. |

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| A negative or infinite `ItemWidth` or `ItemHeight` | `ArgumentException` |
| A collapsed child with a fixed item size along the line | It still takes a slot. |
| Item sizes that add up to a tiny rounding amount over the space | The last item moves to a new line. |

### Performance

Both passes visit each child a fixed number of times. The panel creates no lists for its lines. As the panel of an items control, it gets every container.

### Source

- `src/RPF.PresentationFramework/WrapPanel.cs`

## See also

- [StackPanel](stack-panel.md)
- [UniformGrid](uniform-grid.md)
