// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how the row commands of the rich text box treat the cells that span several rows, as WPF does with the spanned cells of a row.</summary>
[NotInParallel]
public sealed class RichTextBoxTableSpanTests
{
    /// <summary>The number of rows of the tables of the tests.</summary>
    private const int Rows = 4;

    /// <summary>The number of columns of the tables of the tests.</summary>
    private const int Columns = 3;

    /// <summary>The number of rows that the tall cell spans.</summary>
    private const int TallSpan = 2;

    /// <summary>The row span of the tall cell after one row was inserted into it.</summary>
    private const int GrownSpan = 3;

    /// <summary>The number of cells of a row that lacks the column of a tall cell.</summary>
    private const int CellsBesideTall = 2;

    /// <summary>The modifier keys of the gestures of the table commands.</summary>
    private const ModifierKeys Gesture = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Rows inserted after the last row of a cell that spans two rows are part of that cell, because WPF grows every spanned cell of the row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowInsertedAfterTheLastRowOfASpanIsSpanned()
    {
        var box = CreateSpannedTable();
        Place(box, "e");

        Press(box, Key.R);

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Rows + 1);
        await Assert.That(rows[0].Cells[0].RowSpan).IsEqualTo(GrownSpan);
        await Assert.That(rows[TallSpan].Cells.Count).IsEqualTo(CellsBesideTall);
        await Assert.That(rows[GrownSpan].Cells.Count).IsEqualTo(Columns);
        _ = box.Undo();
        await Assert.That(GetTable(box).RowGroups[0].Rows[0].Cells[0].RowSpan).IsEqualTo(TallSpan);
    }

    /// <summary>Rows inserted after the row that holds a spanning cell grow that cell and are not given a copy of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowInsertedInsideASpanGrowsIt()
    {
        var box = CreateSpannedTable();
        Place(box, "b");

        Press(box, Key.R);

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows[0].Cells[0].RowSpan).IsEqualTo(GrownSpan);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(CellsBesideTall);
    }

    /// <summary>Deleting the rows that a cell starts in carries the rest of the cell to the row after them with a shorter span.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingTheFirstRowOfASpanCarriesTheCellToTheNextRow()
    {
        var box = CreateSpannedTable();
        Place(box, "b");

        Execute(box, "DeleteRows");

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Rows - 1);
        await Assert.That(rows[0].Cells[0].RowSpan).IsEqualTo(1);
        await Assert.That(rows[0].Cells.Count).IsEqualTo(CellsBesideTall + 1);
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo("d");
    }

    /// <summary>Creates a table whose first cell spans the first two rows, so the second row has no cell for the first column.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateSpannedTable()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        Table table = new();
        for (var column = 0; column < Columns; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        var letter = 'a';
        for (var row = 0; row < Rows; row++)
        {
            var tableRow = new TableRow();
            var first = row == 1 ? 1 : 0;
            for (var cell = first; cell < Columns; cell++)
            {
                tableRow.Cells.Add(new(new Paragraph(new Run(letter.ToString()))));
                letter++;
            }

            group.Rows.Add(tableRow);
        }

        group.Rows[0].Cells[0].RowSpan = TallSpan;
        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        return box;
    }

    /// <summary>Gets the first table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The table.</returns>
    private static Table GetTable(RichTextBox box)
    {
        foreach (var block in box.Document.Blocks)
        {
            if (block is Table table)
            {
                return table;
            }
        }

        throw new InvalidOperationException("The document has no table.");
    }

    /// <summary>Gets the text of the first paragraph of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The text.</returns>
    private static string CellText(TableCell cell) =>
        cell.Blocks.FirstBlock is Paragraph paragraph ? new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text : string.Empty;

    /// <summary>Puts the caret in front of a letter of the table.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="letter">The letter.</param>
    private static void Place(RichTextBox box, string letter)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(letter, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        box.Selection.Select(position!, position!);
    }

    /// <summary>Presses a key with the modifier keys of the table commands.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    private static void Press(RichTextBox box, Key key) =>
        box.RaiseEvent(new KeyEventArgs(key, Gesture) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Runs an internal editing command.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="name">The name of the command.</param>
    private static void Execute(RichTextBox box, string name) =>
        ((RoutedUICommand)typeof(EditingCommands).GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!).Execute(null, box);
}
