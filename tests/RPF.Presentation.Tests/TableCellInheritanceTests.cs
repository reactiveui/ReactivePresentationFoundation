// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the text alignment, flow direction and line properties of a table cell reach its blocks through property inheritance, as in WPF.</summary>
public sealed class TableCellInheritanceTests
{
    /// <summary>The line height that the tests set.</summary>
    private const double Height = 24;

    /// <summary>A paragraph in a cell takes the text alignment of the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AParagraphInheritsTheTextAlignmentOfItsCell()
    {
        var (cell, paragraph) = Create();

        cell.TextAlignment = TextAlignment.Right;

        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Right);
    }

    /// <summary>A paragraph keeps a text alignment that it sets itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AParagraphKeepsItsOwnTextAlignment()
    {
        var (cell, paragraph) = Create();
        cell.TextAlignment = TextAlignment.Right;

        paragraph.TextAlignment = TextAlignment.Center;

        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
    }

    /// <summary>A paragraph in a cell takes the flow direction of the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AParagraphInheritsTheFlowDirectionOfItsCell()
    {
        var (cell, paragraph) = Create();

        cell.FlowDirection = FlowDirection.RightToLeft;

        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
    }

    /// <summary>A paragraph in a cell takes the line height and the line stacking strategy of the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AParagraphInheritsTheLineProperties()
    {
        var (cell, paragraph) = Create();

        cell.LineHeight = Height;
        cell.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;

        await Assert.That(paragraph.LineHeight).IsEqualTo(Height);
        await Assert.That(paragraph.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
    }

    /// <summary>The properties of a cell have the defaults of the block properties they share.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCellHasTheDefaultsOfTheBlockProperties()
    {
        var cell = new TableCell();

        await Assert.That(cell.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(cell.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(double.IsNaN(cell.LineHeight)).IsTrue();
        await Assert.That(cell.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
    }

    /// <summary>Creates a cell with one paragraph.</summary>
    /// <returns>The cell and its paragraph.</returns>
    private static (TableCell Cell, Paragraph Paragraph) Create()
    {
        var paragraph = new Paragraph(new Run("a"));
        var cell = new TableCell(paragraph);
        var table = new Table();
        var group = new TableRowGroup();
        var row = new TableRow();
        row.Cells.Add(cell);
        group.Rows.Add(row);
        table.RowGroups.Add(group);
        return (cell, paragraph);
    }
}
