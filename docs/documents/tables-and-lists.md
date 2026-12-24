# Tables and lists

[Docs](../README.md) > [Documents](README.md) > Tables and lists

**In one line:** use `Table` for rows and columns of text, and `List` for bullets or numbers.

Both are [blocks](flow-documents.md) in a [flow document](README.md).

## Make a list

Put this inside a `FlowDocument`:

```xml
<List>
  <ListItem><Paragraph>Boil the water</Paragraph></ListItem>
  <ListItem><Paragraph>Add the pasta</Paragraph></ListItem>
  <ListItem>
    <Paragraph>Stir</Paragraph>
    <List>
      <ListItem><Paragraph>Every two minutes</Paragraph></ListItem>
    </List>
  </ListItem>
</List>
```

Each `ListItem` holds blocks, so a list can hold another list.

## Choose a marker

A marker is the bullet or number before an item. Set it with `MarkerStyle`.

> [!IMPORTANT]
> **Limit: set `MarkerStyle` in C#.** The portable XAML compiler does not accept it yet.

```csharp
using System.Windows;
using System.Windows.Documents;

var steps = new List { MarkerStyle = TextMarkerStyle.Decimal, StartIndex = 1 };
steps.ListItems.Add(new ListItem(new Paragraph(new Run("Boil the water"))));
```

| `TextMarkerStyle` | Looks like |
|---|---|
| `Disc`, `Circle`, `Square`, `Box` | Bullet shapes |
| `Decimal` | 1, 2, 3 |
| `LowerRoman`, `UpperRoman` | i, ii, iii or I, II, III |
| `LowerLatin`, `UpperLatin` | a, b, c or A, B, C |
| `None` | No marker |

`MarkerOffset` sets the gap between the marker and the text. `StartIndex` sets the first number.

## Make a table

> [!TIP]
> **A `Table` is for documents.** For a data grid that users sort and edit, use [DataGrid](../controls/data-grid.md).

A table has columns, then row groups, then rows, then cells.

| Type | Holds |
|---|---|
| `TableColumn` | The width of one column |
| `TableRowGroup` | Rows that belong together, such as a header or a body |
| `TableRow` | One row of cells |
| `TableCell` | Blocks, such as paragraphs |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Table(["Table"]):::view
    Columns(["TableColumn: one width"]):::view
    Group(["TableRowGroup"]):::view
    Row(["TableRow"]):::view
    Cell(["TableCell"]):::view
    Blocks(["Blocks, such as Paragraph"]):::neutral

    Table -->|"Columns"| Columns
    Table -->|"RowGroups"| Group
    Group -->|"Rows"| Row
    Row -->|"Cells"| Cell
    Cell --> Blocks

    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

```xml
<Table>
  <TableRowGroup FontWeight="Bold" Background="LightGray">
    <TableRow>
      <TableCell><Paragraph>Item</Paragraph></TableCell>
      <TableCell><Paragraph>Price</Paragraph></TableCell>
    </TableRow>
  </TableRowGroup>
  <TableRowGroup>
    <TableRow>
      <TableCell BorderBrush="Gray" BorderThickness="0,0,0,1"><Paragraph>Torch</Paragraph></TableCell>
      <TableCell BorderBrush="Gray" BorderThickness="0,0,0,1"><Paragraph>$12</Paragraph></TableCell>
    </TableRow>
  </TableRowGroup>
</Table>
```

## Set column widths and merge cells

> [!IMPORTANT]
> **Limit: set widths and merged cells in C#.** The portable XAML compiler does not accept `TableColumn`, `CellSpacing`, `ColumnSpan` or `RowSpan` yet.

```csharp
using System.Windows;
using System.Windows.Documents;

static Table BuildScores(IReadOnlyList<(string Name, int Score)> scores)
{
    var table = new Table { CellSpacing = 0 };
    table.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
    table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });

    var body = new TableRowGroup();
    table.RowGroups.Add(body);

    foreach (var (name, score) in scores)
    {
        var row = new TableRow();
        row.Cells.Add(new TableCell(new Paragraph(new Run(name))));
        row.Cells.Add(new TableCell(new Paragraph(new Run(score.ToString()))));
        body.Rows.Add(row);
    }

    var note = new TableCell(new Paragraph(new Run("Scores are out of 100."))) { ColumnSpan = 2 };
    var noteRow = new TableRow();
    noteRow.Cells.Add(note);
    body.Rows.Add(noteRow);

    return table;
}
```

Widths can use [star sizing](../fundamentals/layout.md), so a `2*` column gets twice the space of a `1*` column. `ColumnSpan` makes a cell cover several columns. `RowSpan` makes it cover several rows.

## Change lists while the user types

In a [`RichTextBox`](rich-text-editing.md), the commands `EditingCommands.ToggleBullets` and `ToggleNumbering` start and stop lists. `IncreaseIndentation` and `DecreaseIndentation` move items between levels. The Tab key moves between table cells.

## Style cells and rows

Set `Background`, `Padding`, `BorderBrush` and `BorderThickness` on cells. Text properties set on a row or row group apply to every cell inside it.

## Limits

- A table row does not split across pages unless the row is taller than a page.
- List markers are not text. You cannot select or click them.

## Go deeper

The types are [`Table` and `List`](../reference/system-windows-documents.md).

### How it works

Column widths are solved from the `TableColumn` settings and the space available. Cell content does not change them.

| Columns in the table | Result |
|---|---|
| Only fixed widths | Each keeps its width, shrunk if the table does not fit |
| `Auto`, with or without fixed widths | `Auto` columns share the space left equally |
| Only `n*` | They share the whole width in proportion to `n` |
| `n*` mixed with other kinds | Each `n*` column takes about `n` percent. The others take the rest |

In the last case, fixed columns can grow wider than you set. Columns that you do not declare are `Auto`.

### Every option

| Property | Default | Effect |
|---|---|---|
| `Table.CellSpacing` | `2` | Gap between cells |
| `TableColumn.Width` | `Auto` | Column width |
| `TableColumn.Background` | `null` | Color behind the column |
| `TableCell.Padding`, `BorderThickness` | `0` | Space and border inside a cell |
| `TableCell.ColumnSpan`, `RowSpan` | `1` | Cells covered |
| `List.MarkerStyle` | `Disc` | Marker shape or number style |
| `List.MarkerOffset` | `NaN`, half a line height | Gap after the marker |
| `List.StartIndex` | `1` | First number |

### Exceptions and edge cases

| Case | Result |
|---|---|
| `StartIndex` of `0` or less | `ArgumentException` |
| `MarkerOffset` beyond 1,000,000 either way | `ArgumentException` |
| Star values that add up to more than 100 | Values past 100 count as zero |

> [!WARNING]
> **Watch out: large star values collapse columns.** With `100*` and `100*`, the second column gets no share. Use small numbers, such as `1*` and `2*`.

### Extend or replace it

In a `RichTextBox` that allows editing, the user can drag a column border. RPF then writes fixed widths to all columns, and undo reverses it.

### Source

- `src/RPF.PresentationFramework/Documents/Table.cs`
- `src/RPF.PresentationFramework/Documents/FlowTableColumns.cs`
- `src/RPF.PresentationFramework/Documents/List.cs`
- `src/RPF.PresentationFramework/RichTextBox.BlockLayout.Tables.cs`
- `src/RPF.PresentationFramework/RichTextBox.TableColumnResize.cs`

## See also

- [Edit rich text](rich-text-editing.md)
- [Flow documents](flow-documents.md)
