// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the grid automation peers for tables and table cells.</summary>
public sealed class TableAutomationPeerTests
{
    /// <summary>The number of columns in the test table.</summary>
    private const int ColumnTotal = 2;

    /// <summary>The number of rows in the test table.</summary>
    private const int RowTotal = 2;

    /// <summary>A table peer reports the table identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TablePeerReportsTableIdentity()
    {
        var peer = new TableAutomationPeer(new Table());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Table);
        await Assert.That(peer.GetClassName()).IsEqualTo("Table");
    }

    /// <summary>A table peer reports the row and column counts of its table.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TablePeerReportsRowAndColumnCounts()
    {
        var grid = (IGridProvider)new TableAutomationPeer(CreateTable());

        await Assert.That(grid.ColumnCount).IsEqualTo(ColumnTotal);
        await Assert.That(grid.RowCount).IsEqualTo(RowTotal);
    }

    /// <summary>A table peer returns cell providers inside the grid and null outside it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TablePeerReturnsCellsInsideTheGridOnly()
    {
        var grid = (IGridProvider)new TableAutomationPeer(CreateTable());

        await Assert.That(grid.GetItem(0, 0)).IsNotNull();
        await Assert.That(grid.GetItem(RowTotal, 0)).IsNull();
        await Assert.That(grid.GetItem(0, ColumnTotal)).IsNull();
    }

    /// <summary>A table peer exposes itself for the grid pattern.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TablePeerExposesTheGridPattern()
    {
        var peer = new TableAutomationPeer(new Table());

        await Assert.That(peer.GetPattern(PatternInterface.Grid)).IsSameReferenceAs(peer);
    }

    /// <summary>A table cell peer reports its row and column position.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TableCellPeerReportsItsRowAndColumn()
    {
        var cell = CreateTable().RowGroups[0].Rows[1].Cells[1];
        var grid = (IGridItemProvider)new TableCellAutomationPeer(cell);

        await Assert.That(grid.Row).IsEqualTo(1);
        await Assert.That(grid.Column).IsEqualTo(1);
        await Assert.That(grid.ColumnSpan).IsEqualTo(1);
        await Assert.That(grid.RowSpan).IsEqualTo(1);
        await Assert.That(grid.ContainingGrid).IsNotNull();
    }

    /// <summary>A table cell peer exposes itself for the grid item pattern and reports the data item identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TableCellPeerExposesTheGridItemPattern()
    {
        var peer = new TableCellAutomationPeer(new TableCell());

        await Assert.That(peer.GetPattern(PatternInterface.GridItem)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.DataItem);
    }

    /// <summary>Creates a table with the test row and column counts and a cell in every position.</summary>
    /// <returns>The table.</returns>
    private static Table CreateTable()
    {
        var table = new Table();
        for (var column = 0; column < ColumnTotal; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        for (var row = 0; row < RowTotal; row++)
        {
            var tableRow = new TableRow();
            group.Rows.Add(tableRow);
            for (var column = 0; column < ColumnTotal; column++)
            {
                tableRow.Cells.Add(new());
            }
        }

        return table;
    }
}
