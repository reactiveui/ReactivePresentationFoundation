# GridSplitter

[Docs](../README.md) > [Controls](README.md) > GridSplitter

**In one line:** a `GridSplitter` is a bar that the user drags to resize grid rows or columns.

It works inside a [Grid](grid.md). Use it for side panels that the user can make wider or narrower.

## Split two columns

Give the splitter its own `Auto` column between the two areas.

```xml
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="200" MinWidth="100" />
        <ColumnDefinition Width="Auto" />
        <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>

    <ListBox Grid.Column="0" />
    <GridSplitter Grid.Column="1" Width="5"
                  HorizontalAlignment="Center"
                  VerticalAlignment="Stretch" />
    <TextBox Grid.Column="2" />
</Grid>
```

![A window area with a list in the left column and a text box in the right column. A GridSplitter bar runs between them, with a two-way arrow showing that you drag it to resize.](../images/controls/grid-splitter-two-columns.jpg)

> [!NOTE]
> The splitter must be a **direct child** of the `Grid`. It must cover only one row or column in the direction it resizes.

## Split two rows

```xml
<GridSplitter Grid.Row="1" Height="5"
              HorizontalAlignment="Stretch"
              VerticalAlignment="Center" />
```

## Resize only when the user lets go

```xml
<GridSplitter Grid.Column="1" Width="5" ShowsPreview="True" />
```

A preview line follows the pointer. The grid changes size when the user releases the button.

## Resize with the keyboard

The splitter can take focus. The arrow keys move it by `KeyboardIncrement` units. Escape cancels a drag.

## Most used members

| Member | What it does |
| --- | --- |
| `ResizeDirection` | `Auto`, `Columns` or `Rows`. |
| `ResizeBehavior` | Which neighboring rows or columns change. |
| `ShowsPreview` | Waits until release before it resizes. |
| `PreviewStyle` | The look of the preview line. |
| `KeyboardIncrement` | Distance for one arrow key press. |
| `DragIncrement` | Step size while dragging. |
| `DragStarted`, `DragDelta`, `DragCompleted` | Events from [Thumb](thumb.md), the base class. |

## Observe it reactively

This example saves the sidebar width when the user finishes resizing.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = splitter.ObserveDragCompleted()
    .Subscribe(_ => SaveSidebarWidth(sidebarColumn.ActualWidth));
```

## Go deeper

[`GridSplitter`](../reference/system-windows-controls.md) derives from [`Thumb`](thumb.md), which reports the drag events.

### How it works

With `ResizeDirection="Auto"`, the splitter picks the axis in this order:

1. If `HorizontalAlignment` is not `Stretch`, it resizes columns.
2. Else, if `VerticalAlignment` is `Stretch` and the splitter is not wider than it is tall, it resizes columns.
3. Else it resizes rows.

With `ResizeBehavior="BasedOnAlignment"`, the alignment on that axis picks the two tracks:

| Alignment | Tracks that change |
| --- | --- |
| `Left` or `Top` | The previous one and the splitter's own |
| `Right` or `Bottom` | The splitter's own and the next one |
| `Center` or `Stretch` | The previous one and the next one |

At the start of a drag, the splitter records every track. It then writes new lengths with `SetCurrentValue`, so a binding on `Width` or `Height` stays in place.

| The two tracks | What the drag writes |
| --- | --- |
| Both star | New star weights for every star track. The weights equal the sizes in units. |
| First is not star | A fixed size for the first track. |
| Other cases | A fixed size for the second track. |

The move stops at each track's minimum and maximum. A track that holds the splitter cannot shrink below the splitter's size. With layout rounding, the distance snaps to whole device pixels.

> [!WARNING]
> **Watch out: star weights change after a drag.** A `2*` column can become `340*`. Save `ActualWidth`, or save both weights together.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `ResizeDirection` | `GridResizeDirection` | `Auto` | The axis to resize. |
| `ResizeBehavior` | `GridResizeBehavior` | `BasedOnAlignment` | The pair of tracks. |
| `ShowsPreview` | `bool` | `false` | Waits for release before it resizes. |
| `PreviewStyle` | `Style` | Theme style, a see-through black rectangle | The preview control's style. |
| `KeyboardIncrement` | `double` | `10` | The distance for one arrow key press. |
| `DragIncrement` | `double` | `1` | The step size of a drag. |
| `Focusable` | `bool` | `true` | Lets the keyboard reach the splitter. |

The cursor is `SizeWE` for columns and `SizeNS` for rows, unless you set `Cursor`.

### Keyboard and drag behavior

- Left and Right move a column splitter. Up and Down move a row splitter.
- In a right-to-left layout, Left and Right swap.
- Escape cancels a drag and restores the lengths.
- The drag also cancels if you change the splitter's cell or span, `ResizeDirection`, `ResizeBehavior` or `ShowsPreview`.
- It cancels if rows or columns are added or removed during the drag.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `KeyboardIncrement` or `DragIncrement` is zero, negative, `NaN` or infinite | `ArgumentException`. |
| The splitter is not a direct child of a `Grid` | Dragging does nothing. |
| The splitter spans more than one track on the resize axis | Dragging does nothing. |
| A needed neighbor track does not exist | Dragging does nothing. |

### Differences from WPF

- The default `HorizontalAlignment` is `Stretch`. WPF uses `Right`. A splitter with no alignment can pick other tracks than it does in WPF. Set both alignments.
- RPF draws the preview as part of the splitter, not in an adorner layer. Elements written after the splitter can cover it.
- UI Automation sees a `GridSplitter` as a plain `Thumb`. RPF has a `GridSplitterAutomationPeer`, but the control does not create it.

### Source

- `src/RPF.PresentationFramework/GridSplitter.cs`
- `src/RPF.PresentationFramework/GridResizeSession.cs`
- `src/RPF.PresentationFramework/Thumb.cs`

## See also

- [Grid](grid.md)
- [Thumb](thumb.md)
