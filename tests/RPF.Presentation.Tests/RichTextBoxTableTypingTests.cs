// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that typing, pasting, deleting and entering paragraph breaks in the cells of a table, and at the ends of list items, keep the table and the list.</summary>
[NotInParallel]
public sealed class RichTextBoxTableTypingTests
{
    /// <summary>The number of cells in a row of the tables of the tests.</summary>
    private const int Columns = 2;

    /// <summary>The number of rows of the tables of the tests.</summary>
    private const int Rows = 2;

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

    /// <summary>Typing after the text of a cell appends to the cell and leaves the table and the other cells alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtTheEndOfACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        var table = TableOf(box);
        PlaceAfter(box, "ab");
        Insert(box, "X");

        await Assert.That(ReferenceEquals(TableOf(box), table)).IsTrue();
        await Assert.That(Describe(box)).IsEqualTo("abX|cd|ef|gh");
    }

    /// <summary>Typing at the start of a cell inserts before its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtTheStartOfACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        var table = TableOf(box);
        Place(box, "cd");
        Insert(box, "X");

        await Assert.That(ReferenceEquals(TableOf(box), table)).IsTrue();
        await Assert.That(Describe(box)).IsEqualTo("ab|Xcd|ef|gh");
    }

    /// <summary>Typing inside the text of a cell keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingInTheMiddleOfACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        PlaceAfter(box, "e");
        Insert(box, "X");

        await Assert.That(Describe(box)).IsEqualTo("ab|cd|eXf|gh");
    }

    /// <summary>Typing over a selection that covers the whole text of a cell replaces it and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingOverTheWholeTextOfACellReplacesIt()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        Select(box, "ef", "ef");
        Insert(box, "X");

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("ab|cd|X|gh");
    }

    /// <summary>Delete in a cell removes the next character and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        Place(box, "cd");
        Press(box, Key.Delete);

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("ab|d|ef|gh");
    }

    /// <summary>Delete at the end of the last character of a cell does not remove the table or join the next cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfACellKeepsTheCells()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        PlaceAfter(box, "ab");
        Press(box, Key.Delete);

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("ab|cd|ef|gh");
    }

    /// <summary>Backspace in a cell removes the previous character and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceInACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        PlaceAfter(box, "ab");
        Press(box, Key.Back);

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("a|cd|ef|gh");
    }

    /// <summary>Backspace at the start of a cell does not leave the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfACellKeepsTheCells()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        Place(box, "cd");
        Press(box, Key.Back);

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("ab|cd|ef|gh");
    }

    /// <summary>Enter in the middle of a cell splits its paragraph and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterInACellSplitsTheParagraphInsideTheCell()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        PlaceAfter(box, "c");
        Press(box, Key.Enter);

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("ab|c/d|ef|gh");
    }

    /// <summary>Enter at the end of a cell adds an empty paragraph to the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAtTheEndOfACellAddsAParagraph()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        PlaceAfter(box, "cd");
        Press(box, Key.Enter);

        await Assert.That(Describe(box)).IsEqualTo("ab|cd/|ef|gh");
    }

    /// <summary>Pasting text into a cell inserts it into the cell and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PastingTextIntoACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        Clipboard.SetText("XY");
        PlaceAfter(box, "ab");
        box.Paste();

        await Assert.That(TableOf(box)).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo("abXY|cd|ef|gh");
    }

    /// <summary>Typing with a selection inside one cell replaces the selection and keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingPartOfACellKeepsTheTable()
    {
        var box = CreateTable("ab", "cd", "ef", "gh");
        Select(box, "c", "c");
        Insert(box, "X");

        await Assert.That(Describe(box)).IsEqualTo("ab|Xd|ef|gh");
    }

    /// <summary>Typing at the end of a list item keeps the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtTheEndOfAListItemKeepsTheList()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var list = new List();
        var first = new Paragraph(new Run("ab"));
        list.ListItems.Add(new(first));
        list.ListItems.Add(new(new Paragraph(new Run("cd"))));
        box.Document.Blocks.Add(list);
        box.ClearUndo();
        PlaceAfter(box, "ab");
        Insert(box, "X");

        await Assert.That(box.Document.Blocks.FirstBlock).IsSameReferenceAs(list);
        await Assert.That(list.ListItems.Count).IsEqualTo(Columns);
        await Assert.That(new TextRange(first.ContentStart, first.ContentEnd).Text).IsEqualTo("abX");
    }

    /// <summary>Creates an editor with a table of two rows and two cells in a row, one paragraph in each cell.</summary>
    /// <param name="texts">The texts of the cells in reading order.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable(params string[] texts)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        Table table = new();
        for (var column = 0; column < Columns; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        var index = 0;
        for (var row = 0; row < Rows; row++)
        {
            var tableRow = new TableRow();
            for (var cell = 0; cell < Columns; cell++)
            {
                tableRow.Cells.Add(new(new Paragraph(new Run(texts[index]))));
                index++;
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        return box;
    }

    /// <summary>Gets the first table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The table, or null when the document has none.</returns>
    private static Table? TableOf(RichTextBox box)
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

    /// <summary>Describes the cells of the table: the texts of the paragraphs of a cell joined by a slash, the cells joined by a bar.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    private static string Describe(RichTextBox box)
    {
        var table = TableOf(box);
        if (table is null)
        {
            return "no table";
        }

        var parts = new List<string>();
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    var paragraphs = new List<string>();
                    foreach (var block in cell.Blocks)
                    {
                        paragraphs.Add(new TextRange(block.ContentStart, block.ContentEnd).Text);
                    }

                    parts.Add(string.Join('/', paragraphs));
                }
            }
        }

        return string.Join('|', parts);
    }

    /// <summary>Puts the caret in front of a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Place(RichTextBox box, string text)
    {
        var position = FindText(box, text);
        box.Selection.Select(position, position);
    }

    /// <summary>Puts the caret behind a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void PlaceAfter(RichTextBox box, string text)
    {
        var position = Advance(FindText(box, text), text.Length);
        box.Selection.Select(position, position);
    }

    /// <summary>Selects a run of text of the document from the start of one text to the end of another.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="first">The text whose start begins the selection.</param>
    /// <param name="last">The text whose end ends the selection.</param>
    private static void Select(RichTextBox box, string first, string last) =>
        box.Selection.Select(FindText(box, first), Advance(FindText(box, last), last.Length));

    /// <summary>Moves a position forward by insertion positions.</summary>
    /// <param name="position">The position.</param>
    /// <param name="count">The number of insertion positions.</param>
    /// <returns>The moved position.</returns>
    private static TextPointer Advance(TextPointer position, int count)
    {
        for (var index = 0; index < count; index++)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        return position;
    }

    /// <summary>Finds the position in front of a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    /// <returns>The position.</returns>
    private static TextPointer FindText(RichTextBox box, string text)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(text, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        return position!;
    }

    /// <summary>Types text into the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Insert(RichTextBox box, string text) =>
        box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    private static void Press(RichTextBox box, Key key) =>
        box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });
}
