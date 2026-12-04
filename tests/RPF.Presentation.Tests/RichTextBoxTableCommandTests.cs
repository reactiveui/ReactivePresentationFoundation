// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the table commands of the rich text box: inserting tables, rows and columns, deleting rows and columns, merging and splitting cells.</summary>
[NotInParallel]
public sealed class RichTextBoxTableCommandTests
{
    /// <summary>The number of columns and of rows that the merged cell of the tests spans.</summary>
    private const int MergedSpan = 2;

    /// <summary>The number of rows of the tables that the tests build.</summary>
    private const int Rows = 3;

    /// <summary>The number of cells of a row.</summary>
    private const int Columns = 3;

    /// <summary>The number of blocks of a document after a table was inserted into its only paragraph.</summary>
    private const int ThreeBlocks = 3;

    /// <summary>The number of rows and columns that the InsertTable command makes.</summary>
    private const int InsertedSize = 4;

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

    /// <summary>The InsertTable gesture splits the paragraph at the caret and puts a table of four rows and four columns between the halves, with the caret in its first cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertTableSplitsTheParagraphAndPutsTheCaretInTheFirstCell()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new Paragraph(new Run("ab")));
        box.ClearUndo();
        var paragraph = (Paragraph)box.Document.Blocks.FirstBlock;
        var position = paragraph.ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(position, position);

        Press(box, Key.T);

        var table = (Table)box.Document.Blocks.FirstBlock.NextBlock;
        await Assert.That(box.Document.Blocks.Count).IsEqualTo(ThreeBlocks);
        await Assert.That(table.RowGroups[0].Rows.Count).IsEqualTo(InsertedSize);
        await Assert.That(table.RowGroups[0].Rows[0].Cells.Count).IsEqualTo(InsertedSize);
        await Assert.That(box.Selection.Start.Paragraph).IsSameReferenceAs(table.RowGroups[0].Rows[0].Cells[0].Blocks.FirstBlock);
        await Assert.That(CellText(table.RowGroups[0].Rows[0].Cells[0])).IsEqualTo(string.Empty);
    }

    /// <summary>The InsertTable gesture in a list does nothing, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertTableInAListDoesNothing()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new List(new ListItem(new Paragraph(new Run("a")))));
        var paragraph = ((List)box.Document.Blocks.FirstBlock).ListItems.FirstListItem.Blocks.FirstBlock;
        box.Selection.Select(paragraph.ContentStart, paragraph.ContentStart);

        Press(box, Key.T);

        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>The InsertRows gesture adds a row with the cells of the row of the caret after it, keeps the caret where it was and is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertRowsAddsARowAfterTheRowOfTheCaret()
    {
        var box = CreateTable(Rows, Columns);
        Place(box, "d");

        Press(box, Key.R);

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Rows + 1);
        await Assert.That(rows[2].Cells.Count).IsEqualTo(Columns);
        await Assert.That(CellText(rows[2].Cells[0])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[3].Cells[0])).IsEqualTo("g");
        await Assert.That(box.Selection.Start.Paragraph).IsSameReferenceAs(rows[1].Cells[0].Blocks.FirstBlock);
        _ = box.Undo();
        await Assert.That(GetTable(box).RowGroups[0].Rows.Count).IsEqualTo(Rows);
    }

    /// <summary>The InsertColumns gesture adds a cell after the cell of the caret to every row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertColumnsAddsACellToEveryRow()
    {
        var box = CreateTable(Rows, Columns);
        Place(box, "b");

        Press(box, Key.C);

        var rows = GetTable(box).RowGroups[0].Rows;
        foreach (var row in rows)
        {
            await Assert.That(row.Cells.Count).IsEqualTo(Columns + 1);
        }

        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo("b");
        await Assert.That(CellText(rows[0].Cells[2])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[0].Cells[3])).IsEqualTo("c");
        _ = box.Undo();
        await Assert.That(GetTable(box).RowGroups[0].Rows[0].Cells.Count).IsEqualTo(Columns);
    }

    /// <summary>The DeleteRows command removes the row of the caret and puts the caret in the row after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteRowsRemovesTheRowOfTheCaret()
    {
        var box = CreateTable(Rows, Columns);
        Place(box, "e");

        Execute(box, "DeleteRows");

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Rows - 1);
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("a");
        await Assert.That(CellText(rows[1].Cells[0])).IsEqualTo("g");
        await Assert.That(box.Selection.Start.Paragraph).IsSameReferenceAs(rows[1].Cells[0].Blocks.FirstBlock);
        _ = box.Undo();
        await Assert.That(GetTable(box).RowGroups[0].Rows.Count).IsEqualTo(Rows);
    }

    /// <summary>The DeleteRows command on all rows of the table removes the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteRowsOfAllRowsRemovesTheTable()
    {
        var box = CreateTable(Rows, Columns);
        Select(box, "a", "i");

        Execute(box, "DeleteRows");

        await Assert.That(FindTable(box) is not null).IsFalse();
        await Assert.That(box.Document.Blocks.Count).IsGreaterThan(0);
    }

    /// <summary>The DeleteColumns gesture removes the columns of the selected cells, and leaves a table whose cells are all selected alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteColumnsRemovesTheColumnsOfTheSelectedCells()
    {
        var box = CreateTable(Rows, Columns);
        Select(box, "b", "e");

        Press(box, Key.D);

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(rows[0].Cells.Count).IsEqualTo(Columns - 1);
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("a");
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo("c");
        await Assert.That(CellText(rows[2].Cells[1])).IsEqualTo("i");
    }

    /// <summary>The DeleteColumns gesture does nothing when the caret is in one cell, as in WPF, and when all columns are selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteColumnsNeedsASelectionOfCellsAndKeepsOneColumn()
    {
        var box = CreateTable(Rows, Columns);
        Place(box, "b");
        Press(box, Key.D);
        var afterCaret = GetTable(box).RowGroups[0].Rows[0].Cells.Count;
        Select(box, "a", "f");
        Press(box, Key.D);
        var afterAll = GetTable(box).RowGroups[0].Rows[0].Cells.Count;

        await Assert.That(afterCaret).IsEqualTo(Columns);
        await Assert.That(afterAll).IsEqualTo(Columns);
    }

    /// <summary>The MergeCells gesture merges the selected cells into one that spans their rows and columns and drops the others.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MergeCellsMakesOneCellThatSpansTheSelection()
    {
        var box = CreateTable(Rows, Columns);
        Select(box, "a", "e");

        Press(box, Key.M);

        var rows = GetTable(box).RowGroups[0].Rows;
        var merged = rows[0].Cells[0];
        await Assert.That(merged.ColumnSpan).IsEqualTo(MergedSpan);
        await Assert.That(merged.RowSpan).IsEqualTo(MergedSpan);
        await Assert.That(CellText(merged)).IsEqualTo("a");
        await Assert.That(rows[0].Cells.Count).IsEqualTo(MergedSpan);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(Columns - MergedSpan);
        await Assert.That(CellText(rows[1].Cells[0])).IsEqualTo("f");
        _ = box.Undo();
        await Assert.That(GetTable(box).RowGroups[0].Rows[0].Cells.Count).IsEqualTo(Columns);
    }

    /// <summary>The SplitCell gesture splits a cell that spans columns into cells of one column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplitCellSplitsAMergedCellAlongItsColumns()
    {
        var box = CreateTable(1, Columns);
        Select(box, "a", "b");
        Press(box, Key.M);
        Place(box, "a");

        Press(box, Key.S);

        var cells = GetTable(box).RowGroups[0].Rows[0].Cells;
        await Assert.That(cells.Count).IsEqualTo(Columns);
        await Assert.That(cells[0].ColumnSpan).IsEqualTo(1);
        await Assert.That(CellText(cells[0])).IsEqualTo("a");
        await Assert.That(CellText(cells[1])).IsEqualTo(string.Empty);
    }

    /// <summary>The table commands do nothing in a read only editor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableCommandsDoNothingInAReadOnlyEditor()
    {
        var box = CreateTable(Rows, Columns);
        box.IsReadOnly = true;
        Place(box, "a");

        Press(box, Key.R);

        await Assert.That(GetTable(box).RowGroups[0].Rows.Count).IsEqualTo(Rows);
    }

    /// <summary>CopyFormat and PasteFormat are registered and disabled, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyFormatAndPasteFormatAreDisabled()
    {
        var box = CreateTable(Rows, Columns);

        var copy = Command("CopyFormat").CanExecute(null, box);
        var paste = Command("PasteFormat").CanExecute(null, box);

        await Assert.That(copy).IsFalse();
        await Assert.That(paste).IsFalse();
        await Assert.That(Command("InsertTable").CanExecute(null, box)).IsTrue();
    }

    /// <summary>Creates an editor with a table whose cells hold the letters a, b, c and so on.</summary>
    /// <param name="rows">The number of rows.</param>
    /// <param name="columns">The number of cells of a row.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable(int rows, int columns)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        Table table = new();
        for (var column = 0; column < columns; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        var letter = 'a';
        for (var row = 0; row < rows; row++)
        {
            var tableRow = new TableRow();
            for (var cell = 0; cell < columns; cell++)
            {
                tableRow.Cells.Add(new(new Paragraph(new Run(letter.ToString()))));
                letter++;
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        return box;
    }

    /// <summary>Gets the table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The first table.</returns>
    private static Table GetTable(RichTextBox box) => FindTable(box)!;

    /// <summary>Finds the first table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The table, or null when the document has none.</returns>
    private static Table? FindTable(RichTextBox box)
    {
        foreach (var block in box.Document.Blocks)
        {
            if (block is Table table)
            {
                return table;
            }
        }

        return null;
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
        var position = FindLetter(box, letter);
        box.Selection.Select(position, position);
    }

    /// <summary>Selects from the start of one letter of the table to the end of another.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="first">The first letter.</param>
    /// <param name="last">The last letter.</param>
    private static void Select(RichTextBox box, string first, string last) =>
        box.Selection.Select(FindLetter(box, first), FindLetter(box, last).GetNextInsertionPosition(LogicalDirection.Forward)!);

    /// <summary>Finds the position in front of a letter of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="letter">The letter.</param>
    /// <returns>The position.</returns>
    private static TextPointer FindLetter(RichTextBox box, string letter)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(letter, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        return position!;
    }

    /// <summary>Presses a key with the modifier keys of the table commands.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    private static void Press(RichTextBox box, Key key) =>
        box.RaiseEvent(new KeyEventArgs(key, Gesture) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Runs an internal editing command.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="name">The name of the command.</param>
    private static void Execute(RichTextBox box, string name) => Command(name).Execute(null, box);

    /// <summary>Gets an internal editing command.</summary>
    /// <param name="name">The name of the command.</param>
    /// <returns>The command.</returns>
    private static RoutedUICommand Command(string name) =>
        (RoutedUICommand)typeof(EditingCommands).GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!;
}
