# Grid

[Docs](../README.md) > [Controls](README.md) > Grid

**In one line:** a `Grid` places elements in rows and columns, for forms and main window layouts.

It is the usual first choice in WPF, because it adjusts to the window size.

## Build a first grid

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto" />
        <RowDefinition Height="*" />
    </Grid.RowDefinitions>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="Auto" />
        <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>

    <Label Grid.Row="0" Grid.Column="0" Content="Name" />
    <TextBox Grid.Row="0" Grid.Column="1" />
    <Button Grid.Row="1" Grid.Column="1" Content="Save" />
</Grid>
```

`Grid.Row` and `Grid.Column` are attached properties. Rows and columns count from zero.

> [!NOTE]
> A child with no `Grid.Row` or `Grid.Column` goes in **row 0, column 0**. Two such children draw on top of each other.

## Choose row and column sizes

| Size | Meaning |
| --- | --- |
| `Auto` | As large as the content needs. |
| `120` | A fixed size in device-independent units. |
| `*` | A [star size](../fundamentals/layout.md): a share of the space that is left. |
| `2*` | Twice the share of a `*` row or column. |

`MinWidth`, `MaxWidth`, `MinHeight` and `MaxHeight` on a definition limit its size.

## Make an element cover several cells

```xml
<TextBlock Grid.Row="0" Grid.Column="0" Grid.ColumnSpan="2" Text="Account details" />
```

`Grid.RowSpan` does the same for rows. Several elements can share one cell. Later elements draw on top of earlier ones.

![A grid with columns sized Auto, 120, * and 2*, and rows sized Auto and *. The 2* column is twice as wide as the * column. One child with Grid.ColumnSpan set to 2 covers both star columns.](../images/controls/grid-rows-and-columns.jpg)

## See the cell borders while you work

Give the grid a name, such as `x:Name="Form"`. Then turn the lines on in C#.

> [!IMPORTANT]
> **Limit: some grid settings need C#.** The portable XAML compiler does not accept `ShowGridLines`, `SharedSizeGroup` or `Grid.IsSharedSizeScope` yet.

```csharp
Form.ShowGridLines = true;
```

## Add rows from code

```csharp
var row = new RowDefinition { Height = GridLength.Auto };
Form.RowDefinitions.Add(row);

var button = new Button { Content = "Delete" };
Grid.SetRow(button, Form.RowDefinitions.Count - 1);
Form.Children.Add(button);
```

`GridLength` is the type of a row height and a column width. `new GridLength(2, GridUnitType.Star)` is the same as `2*`.

## Most used members

| Member | What it does |
| --- | --- |
| `RowDefinitions`, `ColumnDefinitions` | The rows and columns. |
| `Grid.Row`, `Grid.Column` | The cell of a child. |
| `Grid.RowSpan`, `Grid.ColumnSpan` | How many cells a child covers. |
| `ShowGridLines` | Draws the cell borders. |
| `Grid.IsSharedSizeScope` | Starts an area where grids can share sizes. |

## Observe it reactively

This example writes the row of a button and the width of a column.

```csharp
using ReactiveUI.Primitives;

var rowSubscription = Grid.ObserveRow(button).Subscribe(static row => Console.WriteLine($"Row {row}"));
var widthSubscription = nameColumn.ObserveWidth().Subscribe(static width => Console.WriteLine(width));
```

## Line up columns across several grids

Give the columns the same `SharedSizeGroup` name. Then set `Grid.IsSharedSizeScope` on a parent of both grids. The grouped columns get the same width.

```xml
<StackPanel x:Name="Forms">
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition x:Name="NameLabels" Width="Auto" />
            <ColumnDefinition Width="*" />
        </Grid.ColumnDefinitions>
        <Label Content="Name" />
        <TextBox Grid.Column="1" />
    </Grid>
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition x:Name="EmailLabels" Width="Auto" />
            <ColumnDefinition Width="*" />
        </Grid.ColumnDefinitions>
        <Label Content="Email address" />
        <TextBox Grid.Column="1" />
    </Grid>
</StackPanel>
```

```csharp
Grid.SetIsSharedSizeScope(Forms, true);
NameLabels.SharedSizeGroup = "Labels";
EmailLabels.SharedSizeGroup = "Labels";
```

## Let the user resize rows and columns

Use a [GridSplitter](grid-splitter.md).

## Go deeper

The types are [`Grid`, `RowDefinition` and `ColumnDefinition`](../reference/system-windows-controls.md), and [`GridLength`](../reference/system-windows-framework.md).

### How it works

A grid that never touched `RowDefinitions` or `ColumnDefinitions` takes a short path. It gives each child the whole constraint. It reports the largest desired width and height.

Otherwise, `MeasureOverride` gives each child a cell. Indexes past the last row or column move to the last one. Spans stop at the edge. It then sorts the cells into four groups.

| Group | Rows of the cell | Columns of the cell |
| --- | --- | --- |
| 1 | No star | No star |
| 2 | Star | `Auto`, and no star |
| 3 | No star | Star |
| 4 | Star | Fixed or star |

The grid measures the groups in an order that sizes star tracks before the cells that need them.

| Condition | Order after group 1 |
| --- | --- |
| No group 3 cell is in an `Auto` row | Size star rows, measure group 2, size star columns, measure group 3 |
| Such a cell exists and group 2 is empty | Size star columns, measure group 3, size star rows |
| Both kinds exist | Repeat groups 2 and 3 until widths stop changing, with a limit of five repeats |

Group 4 comes last. The desired size is the sum of the size each row and column needed.

A cell in an `Auto` column, with no star column, is measured with infinite width. The same applies to height. Other cells get the sum of the tracks they cover.

A child that spans tracks grows them after its group is measured. `Auto` tracks take the extra space only when the others cannot.

### Star sizing

1. Add up the fixed sizes and the `Auto` sizes. Star tracks share what is left.
2. Find star tracks whose share would be below `MinWidth` or above `MaxWidth`.
3. Fix the worst of those at its limit, and repeat with the space that remains.
4. Share the rest by weight. A `2*` track gets twice the space of a `*` track.

A star track acts as `Auto` while the grid is measured with infinite space. That happens inside a [ScrollViewer](scroll-viewer.md) or a horizontal [StackPanel](stack-panel.md). `ArrangeOverride` then shares the final size between the star tracks.

When `UseLayoutRounding` is on, the grid rounds each track to whole device pixels. It moves single pixels between tracks so the total still matches.

### Shared size groups

`Grid.IsSharedSizeScope` gives an element a private scope that its descendants inherit. After a layout pass, each group takes the largest size any member needed. A grid that used another size is measured again.

A star track in a group does not share space by weight. It acts as `Auto`. If one member has a fixed size, the group uses the largest fixed size.

A group name holds letters, digits and `_`. It cannot be empty or start with a digit.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Grid.Row`, `Grid.Column` | `int` | `0` | The first cell of a child. |
| `Grid.RowSpan`, `Grid.ColumnSpan` | `int` | `1` | The number of tracks a child covers. |
| `Height`, `Width` on a definition | `GridLength` | `1*` | The requested size. |
| `MinHeight`, `MinWidth` | `double` | `0` | The smallest size. It wins over a smaller maximum. |
| `MaxHeight`, `MaxWidth` | `double` | Infinity | The largest size. |
| `SharedSizeGroup` | `string` | `null` | The group that shares a size. |
| `ActualHeight`, `ActualWidth` | `double` | Read-only | The arranged size. |
| `Offset` | `double` | Read-only | The distance from the top or left edge of the grid. |
| `ShowGridLines` | `bool` | `false` | Draws one-unit dashed lines in blue and yellow. |
| `Grid.IsSharedSizeScope` | `bool` | `false` | Starts a shared size scope. |

`ActualHeight` and `ActualWidth` are `0` after you change the definitions, until the next measure.

### Exceptions and edge cases

| Exception | Call | Condition |
| --- | --- | --- |
| `ArgumentException` | `SetRow`, `SetColumn` | The value is negative. |
| `ArgumentException` | `SetRowSpan`, `SetColumnSpan` | The value is less than 1. |
| `ArgumentException` | `new GridLength` | The value is `NaN` or infinite. |
| `ArgumentException` | `Height`, `Width` | The `GridLength` value is negative. |
| `ArgumentException` | `MinHeight`, `MinWidth` | The value is negative, `NaN` or infinite. |
| `ArgumentException` | `MaxHeight`, `MaxWidth` | The value is negative or `NaN`. |
| `ArgumentException` | `Add`, `Insert` | The definition already belongs to a collection. |
| `InvalidOperationException` | Changing a definition collection | The grid is measuring or arranging. |
| `InvalidOperationException` | Enumerating a collection | The collection changed during the loop. |

Fixed tracks that are larger than the grid overflow it. Star tracks then get only their minimum size.

### Performance

- A change to `Grid.Row`, `Grid.Column` or a span rebuilds the cell list at the next measure.
- A change from one size kind to another, such as `Auto` to `*`, also rebuilds it. A new value of the same kind only measures again.
- Each measure of a grid with spanning children allocates a lookup table. Avoid spans in grids that measure very often.
- The layout that needs repeated passes can measure some children more than once. Fixed and star tracks without `Auto` avoid it.

### Differences from WPF

- The `StarDefinitionsCanExceedAvailableSpace` application switch has no effect. RPF always uses the current star algorithm.
- Replacing a definition by index, such as `grid.RowDefinitions[0] = row`, lays the grid out again. WPF keeps the old track until another change.

### Source

- `src/RPF.PresentationFramework/Grid.cs`
- `src/RPF.PresentationFramework/Grid.Measure.cs`
- `src/RPF.PresentationFramework/Grid.Cells.cs`
- `src/RPF.PresentationFramework/Grid.Stars.cs`
- `src/RPF.PresentationFramework/Grid.Arrange.cs`
- `src/RPF.PresentationFramework/DefinitionBase.SharedSize.cs`

## See also

- [Layout](../fundamentals/layout.md)
- [StackPanel](stack-panel.md)
- [UniformGrid](uniform-grid.md)
