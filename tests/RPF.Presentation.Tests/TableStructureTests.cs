// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the table structure: its defaults, the owned row group, row, column and cell collections, and the cell defaults.</summary>
[NotInParallel]
public sealed class TableStructureTests
{
    /// <summary>The default number of columns or rows a cell spans.</summary>
    private const int DefaultSpan = 1;

    /// <summary>The default space between cells.</summary>
    private const double DefaultCellSpacing = 2;

    /// <summary>A new table has the default cell spacing and no columns or row groups.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewTableHasDefaultSpacingAndNoStructure()
    {
        var table = new Table();
        await Assert.That(table.CellSpacing).IsEqualTo(DefaultCellSpacing);
        await Assert.That(table.Columns.Count).IsEqualTo(0);
        await Assert.That(table.RowGroups.Count).IsEqualTo(0);
    }

    /// <summary>A row group holds the rows added to it, and rejects a null row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowGroupHoldsItsRows()
    {
        var group = new TableRowGroup();
        var row = new TableRow();
        group.Rows.Add(row);
        await Assert.That(group.Rows.Count).IsEqualTo(1);
        await Assert.That(group.Rows[0]).IsSameReferenceAs(row);
        await Assert.That(group.ShouldSerializeRows()).IsTrue();
        await Assert.That(() => group.Rows.Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A row holds the cells added to it, and the list interface adds to the same collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowHoldsItsCellsThroughTheListInterface()
    {
        var row = new TableRow();
        var index = ((IList)row.Cells).Add(new TableCell());
        await Assert.That(index).IsEqualTo(0);
        await Assert.That(row.Cells.Count).IsEqualTo(1);
        await Assert.That(row.ShouldSerializeCells()).IsTrue();
    }

    /// <summary>A table's columns and row groups are owned collections that the table keeps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableOwnsItsColumnsAndRowGroups()
    {
        var table = new Table();
        table.Columns.Add(new());
        table.RowGroups.Add(new());
        await Assert.That(table.Columns.Count).IsEqualTo(1);
        await Assert.That(table.RowGroups.Count).IsEqualTo(1);
        await Assert.That(table.ShouldSerializeColumns()).IsTrue();
    }

    /// <summary>A column has no background and an automatic width until they are set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnHasAutomaticWidthAndNoBackground()
    {
        var column = new TableColumn();
        await Assert.That(column.Background).IsNull();
        await Assert.That(column.Width).IsEqualTo(GridLength.Auto);
    }

    /// <summary>A cell spans one column and one row by default, and holds a block passed to its constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CellSpansOneCellByDefaultAndHoldsItsBlock()
    {
        var empty = new TableCell();
        await Assert.That(empty.ColumnSpan).IsEqualTo(DefaultSpan);
        await Assert.That(empty.RowSpan).IsEqualTo(DefaultSpan);
        await Assert.That(empty.Blocks.Count).IsEqualTo(0);

        var cell = new TableCell(new Paragraph());
        await Assert.That(cell.Blocks.Count).IsEqualTo(1);
    }
}
