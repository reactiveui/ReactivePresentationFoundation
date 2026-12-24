# UniformGrid

[Docs](../README.md) > [Controls](README.md) > UniformGrid

**In one line:** A `UniformGrid` places children in a grid where every cell has the same size.

Use it for keypads, game boards and calendars.

## Lay out a keypad

```xml
<UniformGrid Columns="3">
    <Button Content="1" />
    <Button Content="2" />
    <Button Content="3" />
    <Button Content="4" />
    <Button Content="5" />
    <Button Content="6" />
</UniformGrid>
```

You do not set a cell for each child. They fill the grid from left to right, then top to bottom.

![Six buttons numbered 1 to 6 in equal cells, in 3 columns and 2 rows.](../images/controls/uniform-grid-six-cells.jpg)

## Let the panel count rows and columns

Set `Rows`, `Columns`, both or neither. A value of `0` means the panel works it out. With neither set, the panel makes a square. Nine children give three rows of three.

## Start the first row part way along

```xml
<UniformGrid Columns="7" FirstColumn="2">
```

The first two cells of the first row stay empty. A month that starts on a Wednesday (with weeks starting on Monday) uses this.

> [!NOTE]
> A child with `Visibility="Collapsed"` **takes no cell**. A child with `Visibility="Hidden"` keeps its cell empty.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Rows`, `Columns` | Grid size. `0` means automatic. |
| `FirstColumn` | Empty cells at the start of the first row. |

`UniformGrid` is in the `System.Windows.Controls.Primitives` namespace in C#. In XAML you use it like any other panel.

## Observe it reactively

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = board.ObserveColumns()
    .Subscribe(static columns => Console.WriteLine($"Columns: {columns}"));
```

This example writes the column count when it changes. See [the reactive guide](../reactive/README.md).

## Go deeper

The type is [`UniformGrid`](../reference/system-windows-controls-primitives.md).

### How it works

The panel first works out the grid size from the children that are not collapsed:

| You set | Result |
| --- | --- |
| Neither | Rows and columns are the square root of the child count, rounded up. |
| `Rows` | Columns are the child count divided by `Rows`, rounded up. |
| `Columns` | Rows are the child count plus `FirstColumn`, divided by `Columns`, rounded up. |
| Both | The values are used as they are. |

Measure offers each child one cell, which is the available size divided by the columns and rows. The panel then asks for the widest child times the columns, and the tallest child times the rows. Arrange divides the final size into equal cells.

All three properties default to `0`, and a change asks for a new measure.

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| A negative `Rows`, `Columns` or `FirstColumn` | `ArgumentException` |
| `FirstColumn` is `Columns` or more | Measure sets `FirstColumn` to `0`. |
| `Columns` is `0` | `FirstColumn` is always set to `0`. |
| More children than `Rows` times `Columns` | The extra children go in rows below the panel's area. |

> [!WARNING]
> **Watch out: measure can overwrite `FirstColumn`.** Set `Columns` when you use `FirstColumn`. Without it, your value is lost.

### Source

- `src/RPF.PresentationFramework/UniformGrid.cs`

## See also

- [Grid](grid.md), for cells of different sizes
- [WrapPanel](wrap-panel.md)
