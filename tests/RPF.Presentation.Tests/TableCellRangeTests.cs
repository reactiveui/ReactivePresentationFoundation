// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text range across table cells selects whole cells, and what copying, deleting and typing do with such a selection.</summary>
[NotInParallel]
public sealed class TableCellRangeTests
{
    /// <summary>The number of rows and of cells of a row of the table.</summary>
    private const int Size = 3;

    /// <summary>The number of blocks of the document: the first paragraph and the table.</summary>
    private const int TwoBlocks = 2;

    /// <summary>The width of the editor that is drawn.</summary>
    private const double BoxWidth = 300;

    /// <summary>The height of the editor that is drawn.</summary>
    private const double BoxHeight = 200;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A range whose ends are in two cells of one row group is a table cell range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeAcrossTwoCellsIsATableCellRange()
    {
        var box = CreateTable();

        Select(box, "a", "b");

        await Assert.That(IsTableCellRange(box.Selection)).IsTrue();
    }

    /// <summary>A range inside one cell is no table cell range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeInsideOneCellIsNotATableCellRange()
    {
        var box = CreateTable();

        Select(box, "a", "a");

        await Assert.That(IsTableCellRange(box.Selection)).IsFalse();
    }

    /// <summary>A range that starts outside the table and ends in a cell is no table cell range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeThatCrossesTheTableEdgeIsNotATableCellRange()
    {
        var box = CreateTable();
        var paragraph = (Paragraph)box.Document.Blocks.FirstBlock;

        box.Selection.Select(paragraph.ContentStart, FindLetter(box, "b"));

        await Assert.That(IsTableCellRange(box.Selection)).IsFalse();
    }

    /// <summary>A range that holds the whole content of one cell with its paragraph break is a table cell range of one cell, which is what Tab selects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheContentOfOneWholeCellIsATableCellRange()
    {
        var box = CreateTable();
        Place(box, "a");
        box.AcceptsTab = true;

        EditingCommands.TabForward.Execute(null, box);

        await Assert.That(IsTableCellRange(box.Selection)).IsTrue();
    }

    /// <summary>A range whose end is where a cell starts does not select that cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCellAtTheEndOfARangeIsNotSelectedWhenTheRangeStopsBeforeIt()
    {
        var box = CreateTable();

        box.Selection.Select(FindLetter(box, "a"), FindLetter(box, "c"));
        var table = GetTable(box);
        var text = new TextRange(box.Selection.Start, box.Selection.End).Text;

        await Assert.That(IsTableCellRange(box.Selection)).IsTrue();
        await Assert.That(text).Contains("b");
        await Assert.That(table.RowGroups[0].Rows[0].Cells.Count).IsEqualTo(Size);
    }

    /// <summary>Copying a range across cells puts the selected cells on the clipboard as a table in XAML and RTF, and as a table in HTML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyingTableCellsWritesATable()
    {
        var box = CreateTable();
        Select(box, "a", "e");

        box.Copy();

        var data = Clipboard.GetDataObject();
        var xaml = (string)data.GetData(DataFormats.Xaml, false)!;
        var html = (string)data.GetData(DataFormats.Html, false)!;
        var rtf = (string)data.GetData(DataFormats.Rtf, false)!;
        await Assert.That(xaml).Contains("<Table");
        await Assert.That(xaml).Contains(">a<");
        await Assert.That(xaml).Contains(">e<");
        await Assert.That(xaml).DoesNotContain(">c<");
        await Assert.That(xaml).DoesNotContain(">f<");
        await Assert.That(html).Contains("<table");
        await Assert.That(html).Contains("<td");
        await Assert.That(html).Contains(">d<");
        await Assert.That(html).DoesNotContain(">f<");
        await Assert.That(rtf).Contains("\\trowd");
        await Assert.That(Clipboard.GetText()).Contains("d");
        await Assert.That(Clipboard.GetText()).DoesNotContain("c");
    }

    /// <summary>The text of the selected cells is drawn in the selection text brush once the brush is set, and the other text keeps its brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedCellsAreDrawnWithTheSelectionTextBrush()
    {
        var box = CreateTable();
        box.Measure(new(BoxWidth, BoxHeight));
        box.Arrange(new(0, 0, BoxWidth, BoxHeight));
        Select(box, "a", "e");
        _ = box.Focus();
        var before = LettersInSelectionBrush(box);
        box.SelectionTextBrush = Brushes.Red;
        var after = LettersInSelectionBrush(box);

        await Assert.That(before).IsEqualTo(string.Empty);
        await Assert.That(after).IsEqualTo("abde");
    }

    /// <summary>Delete clears the selected cells and keeps the cells, and the clearing is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteClearsTheSelectedCells()
    {
        var box = CreateTable();
        Select(box, "a", "e");

        box.RaiseEvent(new KeyEventArgs(Key.Delete) { RoutedEvent = UIElement.KeyDownEvent });

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[0].Cells[2])).IsEqualTo("c");
        await Assert.That(CellText(rows[1].Cells[2])).IsEqualTo("f");
        await Assert.That(rows[0].Cells.Count).IsEqualTo(Size);
        _ = box.Undo();
        await Assert.That(CellText(GetTable(box).RowGroups[0].Rows[0].Cells[0])).IsEqualTo("a");
    }

    /// <summary>Typing over the whole content of one cell keeps the cell and the paragraph break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingOverTheContentOfOneCellKeepsTheBreak()
    {
        var box = CreateTable();
        box.Selection.Select(FindLetter(box, "a"), FindLetter(box, "a").GetNextInsertionPosition(LogicalDirection.Forward)!);

        box.RaiseEvent(new TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent });

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("x");
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo("b");
    }

    /// <summary>Typing replaces the content of the first selected cell and leaves the other cells.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingReplacesTheContentOfTheFirstSelectedCell()
    {
        var box = CreateTable();
        Select(box, "a", "e");

        box.RaiseEvent(new TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent });
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).IsEqualTo("x\r\nx\r\nb\r\nc\r\nd\r\ne\r\nf\r\ng\r\nh\r\ni\r\n");

        var rows = GetTable(box).RowGroups[0].Rows;
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("x");
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo("b");
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo("e");
    }

    /// <summary>The paragraph break key does nothing while cells are selected, and Tab collapses the selection to the first cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterDoesNothingAndTabCollapsesTheSelectionOfCells()
    {
        var box = CreateTable();
        Select(box, "a", "e");
        box.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent });
        var blocksAfterEnter = box.Document.Blocks.Count;
        var rowsAfterEnter = GetTable(box).RowGroups[0].Rows.Count;
        box.AcceptsTab = true;

        box.RaiseEvent(new KeyEventArgs(Key.Tab) { RoutedEvent = UIElement.KeyDownEvent });

        await Assert.That(blocksAfterEnter).IsEqualTo(TwoBlocks);
        await Assert.That(rowsAfterEnter).IsEqualTo(Size);
        await Assert.That(box.Selection.IsEmpty).IsTrue();
        await Assert.That(box.Selection.Start.Paragraph).IsSameReferenceAs(GetTable(box).RowGroups[0].Rows[0].Cells[0].Blocks.FirstBlock);
    }

    /// <summary>Creates an editor with a paragraph and a table of three rows of three cells that hold the letters a to i.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new Paragraph(new Run("x")));
        Table table = new();
        for (var column = 0; column < Size; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        var letter = 'a';
        for (var row = 0; row < Size; row++)
        {
            var tableRow = new TableRow();
            for (var cell = 0; cell < Size; cell++)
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

    /// <summary>Records the drawing of the editor and joins the text that is drawn in the red selection text brush.</summary>
    /// <param name="box">The arranged editor.</param>
    /// <returns>The text drawn in the selection text brush, in drawing order.</returns>
    private static string LettersInSelectionBrush(RichTextBox box)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(box, drawing);
        var letters = new System.Text.StringBuilder();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text && ReferenceEquals(text.Text.Foreground, Brushes.Red))
            {
                _ = letters.Append(text.Text.Text);
            }
        }

        return letters.ToString();
    }

    /// <summary>Reads the internal property that tells whether a range selects whole table cells.</summary>
    /// <param name="range">The range.</param>
    /// <returns>Whether the range is a table cell range.</returns>
    private static bool IsTableCellRange(TextRange range) =>
        (bool)typeof(TextRange).GetProperty(nameof(IsTableCellRange), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!;

    /// <summary>Gets the table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The first table.</returns>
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
}
