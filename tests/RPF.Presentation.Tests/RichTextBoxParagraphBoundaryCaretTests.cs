// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the caret can rest at the end of a paragraph, apart from the start of the paragraph that follows, as it does in WPF 11.0.0.</summary>
[NotInParallel]
public sealed class RichTextBoxParagraphBoundaryCaretTests
{
    /// <summary>The index of the second paragraph.</summary>
    private const int Second = 1;

    /// <summary>The index of the third paragraph.</summary>
    private const int Third = 2;

    /// <summary>The description of the two paragraphs once their break is gone.</summary>
    private const string Joined = "p(abcd)";

    /// <summary>The description of the two paragraphs of the editor.</summary>
    private const string Pair = "p(ab),p(cd)";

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

    /// <summary>A caret that is put at the end of a paragraph is reported inside that paragraph, behind its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretAtTheEndOfAParagraphIsReportedInThatParagraph()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);

        await Assert.That(Where(box)).IsEqualTo("0:2");
        await Assert.That(box.CaretPosition.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.Text);
        await Assert.That(box.CaretPosition.CompareTo(Para(box, 0).ContentEnd.GetInsertionPosition(LogicalDirection.Backward))).IsEqualTo(0);
    }

    /// <summary>A caret at the start of a paragraph is reported inside that paragraph, in front of its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretAtTheStartOfAParagraphIsReportedInThatParagraph()
    {
        var box = CreatePair();
        PlaceStart(box, Second);

        await Assert.That(Where(box)).IsEqualTo("1:0");
    }

    /// <summary>The caret property takes a position at the end of a paragraph and keeps it there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretPositionSetterKeepsTheEndOfAParagraph()
    {
        var box = CreatePair();
        box.CaretPosition = Para(box, 0).ContentEnd;

        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Delete at the end of a paragraph joins the next paragraph to it and leaves the caret between the two texts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfAParagraphJoinsTheNextParagraph()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo(Joined);
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Backspace at the start of a paragraph joins it to the paragraph before and leaves the caret between the two texts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfAParagraphJoinsItToThePreviousParagraph()
    {
        var box = CreatePair();
        PlaceStart(box, Second);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo(Joined);
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Delete at the end of the last paragraph changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfTheLastParagraphDoesNothing()
    {
        var box = CreatePair();
        PlaceEnd(box, Second);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo(Pair);
        await Assert.That(Where(box)).IsEqualTo("1:2");
    }

    /// <summary>Backspace at the start of the first paragraph changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfTheFirstParagraphDoesNothing()
    {
        var box = CreatePair();
        PlaceStart(box, 0);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo(Pair);
        await Assert.That(Where(box)).IsEqualTo("0:0");
    }

    /// <summary>Delete at the end of a paragraph joins an empty next paragraph without losing the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfAParagraphJoinsAnEmptyParagraph()
    {
        var box = Create(Document(TextParagraph("ab"), new Paragraph { Margin = default }));
        PlaceEnd(box, 0);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("p(ab)");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Backspace in an empty paragraph removes it and puts the caret at the end of the paragraph before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceInAnEmptyParagraphMovesToTheEndOfThePreviousParagraph()
    {
        var box = Create(Document(TextParagraph("ab"), new Paragraph { Margin = default }, TextParagraph("cd")));
        PlaceStart(box, Second);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo(Pair);
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Right moves from the end of a paragraph to the start of the next one and Left moves back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalArrowsCrossTheParagraphBoundary()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Press(box, Key.Right);
        var forward = Where(box);
        Press(box, Key.Left);
        var backward = Where(box);
        Press(box, Key.Left);
        var inside = Where(box);
        Press(box, Key.Right);
        Press(box, Key.Right);
        var again = Where(box);

        await Assert.That(forward).IsEqualTo("1:0");
        await Assert.That(backward).IsEqualTo("0:2");
        await Assert.That(inside).IsEqualTo("0:1");
        await Assert.That(again).IsEqualTo("1:0");
    }

    /// <summary>Left from the start of a paragraph goes to the end of the paragraph before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftFromTheStartOfAParagraphGoesToTheEndOfThePreviousParagraph()
    {
        var box = CreatePair();
        PlaceStart(box, Second);
        Press(box, Key.Left);

        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>End puts the caret at the end of its paragraph, and Home puts it at the start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HomeAndEndStayInTheParagraph()
    {
        var box = CreatePair();
        PlaceStart(box, 0);
        Press(box, Key.End);
        var firstEnd = Where(box);
        Press(box, Key.Right);
        Press(box, Key.Right);
        Press(box, Key.Home);
        var secondStart = Where(box);
        Press(box, Key.End);
        var secondEnd = Where(box);

        await Assert.That(firstEnd).IsEqualTo("0:2");
        await Assert.That(secondStart).IsEqualTo("1:0");
        await Assert.That(secondEnd).IsEqualTo("1:2");
    }

    /// <summary>Up and Down keep the column across the paragraph boundary, including at the end of a paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalArrowsKeepTheColumnAcrossTheParagraphBoundary()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Press(box, Key.Down);
        var down = Where(box);
        Press(box, Key.Up);
        var up = Where(box);
        Press(box, Key.Left);
        Press(box, Key.Down);
        var middle = Where(box);

        await Assert.That(down).IsEqualTo("1:2");
        await Assert.That(up).IsEqualTo("0:2");
        await Assert.That(middle).IsEqualTo("1:1");
    }

    /// <summary>Typing at the end of a paragraph extends that paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtTheEndOfAParagraphStaysInThatParagraph()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Insert(box, "X");
        Insert(box, "Y");

        await Assert.That(Describe(box)).IsEqualTo("p(abXY),p(cd)");
        await Assert.That(Where(box)).IsEqualTo("0:4");
    }

    /// <summary>Typing at the start of a paragraph extends that paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtTheStartOfAParagraphStaysInThatParagraph()
    {
        var box = CreatePair();
        PlaceStart(box, Second);
        Insert(box, "X");

        await Assert.That(Describe(box)).IsEqualTo("p(ab),p(Xcd)");
        await Assert.That(Where(box)).IsEqualTo("1:1");
    }

    /// <summary>Enter at the end of a paragraph starts an empty paragraph after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAtTheEndOfAParagraphStartsAnEmptyParagraph()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Press(box, Key.Return);

        await Assert.That(Describe(box)).IsEqualTo("p(ab),p(),p(cd)");
        await Assert.That(Where(box)).IsEqualTo("1:0");
    }

    /// <summary>Enter at the start of a paragraph puts an empty paragraph before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAtTheStartOfAParagraphPutsAnEmptyParagraphBeforeIt()
    {
        var box = CreatePair();
        PlaceStart(box, Second);
        Press(box, Key.Return);

        await Assert.That(Describe(box)).IsEqualTo("p(ab),p(),p(cd)");
        await Assert.That(Where(box)).IsEqualTo("2:0");
    }

    /// <summary>Shift and Right at the end of a paragraph select the paragraph break, and Delete then joins the paragraphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftRightAcrossTheBoundarySelectsTheParagraphBreak()
    {
        var box = CreatePair();
        PlaceEnd(box, 0);
        Press(box, Key.Right, ModifierKeys.Shift);
        var text = box.Selection.Text;
        var startParagraph = box.Selection.Start.Paragraph;
        var endParagraph = box.Selection.End.Paragraph;
        Press(box, Key.Delete);

        await Assert.That(text).IsEqualTo("\r\n");
        await Assert.That(startParagraph).IsSameReferenceAs(Para(box, 0));
        await Assert.That(endParagraph).IsNotNull();
        await Assert.That(Describe(box)).IsEqualTo(Joined);
    }

    /// <summary>Shift and Left at the start of a paragraph select the paragraph break and the selection shrinks again with Shift and Right.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftLeftAcrossTheBoundarySelectsTheParagraphBreak()
    {
        var box = CreatePair();
        PlaceStart(box, Second);
        Press(box, Key.Left, ModifierKeys.Shift);
        var text = box.Selection.Text;
        var caret = Where(box);
        Press(box, Key.Right, ModifierKeys.Shift);

        await Assert.That(text).IsEqualTo("\r\n");
        await Assert.That(caret).IsEqualTo("0:2");
        await Assert.That(box.Selection.IsEmpty).IsTrue();
        await Assert.That(Where(box)).IsEqualTo("1:0");
    }

    /// <summary>The caret rectangles at the end of a paragraph and at the start of the next one lie on different lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretRectanglesOfBothSidesOfTheBoundaryLieOnDifferentLines()
    {
        var box = CreatePair();
        var endOfFirst = box.GetCharacterRect(Offset(box, Para(box, 0).ContentEnd));
        var startOfSecond = box.GetCharacterRect(Offset(box, Para(box, Second).ContentStart));
        PlaceEnd(box, 0);
        box.Measure(new(EditorWidth, EditorHeight));
        box.Arrange(new(0, 0, EditorWidth, EditorHeight));
        var caret = box.CaretPosition.GetCharacterRect(LogicalDirection.Backward);

        await Assert.That(endOfFirst.Y).IsLessThan(startOfSecond.Y);
        await Assert.That(Math.Abs(endOfFirst.X - startOfSecond.X - PairWidth) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(caret.Y - endOfFirst.Y) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(caret.X - endOfFirst.X) < Tolerance).IsTrue();
    }

    /// <summary>The position that a point in the free space after the text of a paragraph hits is the end of that paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestAfterTheTextOfAParagraphIsTheEndOfThatParagraph()
    {
        var box = CreatePair();
        var end = box.GetCharacterRect(Offset(box, Para(box, 0).ContentEnd));
        var hit = box.GetPositionFromPoint(new(end.X + PairWidth, end.Y + 1), true);

        await Assert.That(hit).IsNotNull();
        await Assert.That(hit!.Paragraph).IsSameReferenceAs(Para(box, 0));
        await Assert.That(hit.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.Text);
    }

    /// <summary>Delete at the end of a list item joins the next item to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfAListItemJoinsTheNextItem()
    {
        var box = CreateList("ab", "cd");
        PlaceEnd(box, 0);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(abcd))]");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>The caret rests at the end of a list item and at the start of the next one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowsCrossTheBoundaryBetweenListItems()
    {
        var box = CreateList("ab", "cd");
        PlaceEnd(box, 0);
        var end = Where(box);
        Press(box, Key.Right);
        var start = Where(box);
        Press(box, Key.Left);

        await Assert.That(end).IsEqualTo("0:2");
        await Assert.That(start).IsEqualTo("1:0");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Backspace at the start of the second paragraph of a list item takes it out of the item, as WPF unindents a list item child instead of joining it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfASecondParagraphInAListItemTakesItOutOfTheItem()
    {
        var box = CreateItem(TextParagraph("ab"), TextParagraph("cd"));
        PlaceStart(box, Second);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(ab))],p(cd)");
        await Assert.That(Where(box)).IsEqualTo("1:0");
    }

    /// <summary>Typing and Enter at the end of a list item stay in that item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAndEnterAtTheEndOfAListItemStayInTheList()
    {
        var box = CreateList("ab", "cd");
        PlaceEnd(box, 0);
        Insert(box, "X");
        Press(box, Key.Return);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(abX)),li(p()),li(p(cd))]");
        await Assert.That(Where(box)).IsEqualTo("1:0");
    }

    /// <summary>Delete at the end of the first paragraph of a table cell joins the second paragraph of the cell to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfAParagraphInACellJoinsTheNextParagraphOfTheCell()
    {
        var box = CreateCell(TextParagraph("ab"), TextParagraph("cd"));
        PlaceEnd(box, 0);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("t(abcd)");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Backspace at the start of the second paragraph of a table cell joins it to the first paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfAParagraphInACellJoinsTheParagraphs()
    {
        var box = CreateCell(TextParagraph("ab"), TextParagraph("cd"));
        PlaceStart(box, Second);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("t(abcd)");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Right at the end of the text of a cell goes to the start of the next cell, and Left comes back to the end of the first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowsCrossTheBoundaryBetweenCells()
    {
        var box = CreateRow("ab", "cd");
        PlaceEnd(box, 0);
        var end = Where(box);
        Press(box, Key.Right);
        var start = Where(box);
        Press(box, Key.Left);

        await Assert.That(end).IsEqualTo("0:2");
        await Assert.That(start).IsEqualTo("1:0");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Delete at the end of the text of a cell does not join the next cell: it moves the caret to the start of the next cell, and Backspace there moves it back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAndBackspaceAtACellBoundaryMoveTheCaret()
    {
        var box = CreateRow("ab", "cd");
        PlaceEnd(box, 0);
        Press(box, Key.Delete);
        var moved = Where(box);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("t(ab|cd)");
        await Assert.That(moved).IsEqualTo("1:0");
        await Assert.That(Where(box)).IsEqualTo("0:2");
    }

    /// <summary>Delete in an empty paragraph in front of a table removes the paragraph and puts the caret at the start of the first cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInAnEmptyParagraphBeforeATableEntersTheTable()
    {
        var box = Create(Document(new Paragraph { Margin = default }, CreateTable([new(TextParagraph("ab")), new(TextParagraph("cd"))])));
        PlaceStart(box, 0);
        Press(box, Key.Delete);

        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
        await Assert.That(Describe(box)).IsEqualTo("t(ab|cd)");
        await Assert.That(Where(box)).IsEqualTo("0:0");
    }

    /// <summary>Backspace at the start of the paragraph behind a table moves the caret to the end of the last cell and deletes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceBehindATableMovesIntoTheLastCell()
    {
        var box = Create(Document(CreateTable([new(TextParagraph("ab")), new(TextParagraph("cd"))]), TextParagraph("xy")));
        PlaceStart(box, Third);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("t(ab|cd),p(xy)");
        await Assert.That(Where(box)).IsEqualTo("1:2");
    }

    /// <summary>Shift and Right in front of a line break select it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftRightInFrontOfALineBreakSelectsIt()
    {
        var (box, paragraph) = CreateBroken();
        var before = new TextRange(paragraph.ContentStart, box.CaretPosition).Text;
        Press(box, Key.Right, ModifierKeys.Shift);

        await Assert.That(before).IsEqualTo("ab");
        await Assert.That(box.Selection.Text).IsEqualTo("\r\n");
    }

    /// <summary>Creates an editor with a paragraph of two texts that a line break separates, and puts the caret at the end of the first text.</summary>
    /// <returns>The editor and the paragraph.</returns>
    private static (RichTextBox Box, Paragraph Paragraph) CreateBroken()
    {
        var first = new Run("ab");
        var paragraph = new Paragraph(first) { Margin = default };
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new Run("cd"));
        var box = Create(Document(paragraph));
        box.Selection.Select(first.ContentEnd, first.ContentEnd);
        return (box, paragraph);
    }

    /// <summary>Creates an arranged editor with two paragraphs of two characters.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreatePair() => Create(Document(TextParagraph("ab"), TextParagraph("cd")));

    /// <summary>Creates an arranged editor with a list that has an item for each text.</summary>
    /// <param name="texts">The texts of the items.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateList(params string[] texts)
    {
        var list = new List();
        foreach (var text in texts)
        {
            list.ListItems.Add(new(TextParagraph(text)));
        }

        return Create(Document(list));
    }

    /// <summary>Creates an arranged editor with a table that has a single cell holding the paragraphs.</summary>
    /// <param name="paragraphs">The paragraphs of the cell.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateCell(params Paragraph[] paragraphs) => Create(Document(CreateTable([CreateCellOf(paragraphs)])));

    /// <summary>Creates an arranged editor with a list that has one item holding the paragraphs.</summary>
    /// <param name="paragraphs">The paragraphs of the item.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateItem(params Paragraph[] paragraphs)
    {
        var item = new ListItem();
        foreach (var paragraph in paragraphs)
        {
            item.Blocks.Add(paragraph);
        }

        var list = new List();
        list.ListItems.Add(item);
        return Create(Document(list));
    }

    /// <summary>Creates a table cell that holds the paragraphs.</summary>
    /// <param name="paragraphs">The paragraphs.</param>
    /// <returns>The cell.</returns>
    private static TableCell CreateCellOf(Paragraph[] paragraphs)
    {
        var cell = new TableCell();
        foreach (var paragraph in paragraphs)
        {
            cell.Blocks.Add(paragraph);
        }

        return cell;
    }

    /// <summary>Creates an arranged editor with a table that has a row with a cell for each text.</summary>
    /// <param name="texts">The texts of the cells.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateRow(params string[] texts)
    {
        var cells = new TableCell[texts.Length];
        for (var index = 0; index < texts.Length; index++)
        {
            cells[index] = new(TextParagraph(texts[index]));
        }

        return Create(Document(CreateTable(cells)));
    }

    /// <summary>Creates a table with one row.</summary>
    /// <param name="cells">The cells of the row.</param>
    /// <returns>The table.</returns>
    private static Table CreateTable(TableCell[] cells)
    {
        Table table = new();
        for (var index = 0; index < cells.Length; index++)
        {
            table.Columns.Add(new());
        }

        var row = new TableRow();
        foreach (var cell in cells)
        {
            row.Cells.Add(cell);
        }

        var group = new TableRowGroup();
        group.Rows.Add(row);
        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Collects the paragraphs of the document in reading order.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="index">The index.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Para(RichTextBox box, int index)
    {
        var paragraphs = new List<Paragraph>();
        Collect(box.Document.Blocks, paragraphs);
        return paragraphs[index];
    }

    /// <summary>Collects the paragraphs of blocks in reading order.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="paragraphs">The result.</param>
    private static void Collect(IEnumerable<Block> blocks, List<Paragraph> paragraphs)
    {
        foreach (var block in blocks)
        {
            if (block is Paragraph paragraph)
            {
                paragraphs.Add(paragraph);
            }
            else if (block is List list)
            {
                CollectList(list, paragraphs);
            }
            else if (block is Table table)
            {
                CollectTable(table, paragraphs);
            }
        }
    }

    /// <summary>Collects the paragraphs of the items of a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="paragraphs">The result.</param>
    private static void CollectList(List list, List<Paragraph> paragraphs)
    {
        foreach (var item in list.ListItems)
        {
            Collect(item.Blocks, paragraphs);
        }
    }

    /// <summary>Collects the paragraphs of the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="paragraphs">The result.</param>
    private static void CollectTable(Table table, List<Paragraph> paragraphs)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    Collect(cell.Blocks, paragraphs);
                }
            }
        }
    }

    /// <summary>Describes where the caret is as the index of its paragraph and the number of characters in front of it in the paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    private static string Where(RichTextBox box)
    {
        var caret = box.CaretPosition;
        var paragraph = caret.Paragraph;
        var paragraphs = new List<Paragraph>();
        Collect(box.Document.Blocks, paragraphs);
        var index = paragraph is null ? -1 : paragraphs.IndexOf(paragraph);
        var column = paragraph is null ? -1 : new TextRange(paragraph.ContentStart, caret).Text.Length;
        return $"{index}:{column}";
    }

    /// <summary>Gets the number of characters of the document in front of a position.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="position">The position.</param>
    /// <returns>The offset in the text of the document.</returns>
    private static int Offset(RichTextBox box, TextPointer position) => new TextRange(box.Document.ContentStart, position).Text.Length;

    /// <summary>Puts the caret at the end of a paragraph, inside its last text.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="index">The index of the paragraph.</param>
    private static void PlaceEnd(RichTextBox box, int index) => box.Selection.Select(Para(box, index).ContentEnd, Para(box, index).ContentEnd);

    /// <summary>Puts the caret at the start of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="index">The index of the paragraph.</param>
    private static void PlaceStart(RichTextBox box, int index) => box.Selection.Select(Para(box, index).ContentStart, Para(box, index).ContentStart);

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(RichTextBox box, Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        box.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Types text into the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Insert(RichTextBox box, string text) =>
        box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Describes the blocks of the document as text.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The structure.</returns>
    private static string Describe(RichTextBox box)
    {
        var builder = new StringBuilder();
        Append(builder, box.Document.Blocks);
        return builder.ToString();
    }

    /// <summary>Appends the description of blocks.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="blocks">The blocks.</param>
    private static void Append(StringBuilder builder, IEnumerable<Block> blocks)
    {
        var first = true;
        foreach (var block in blocks)
        {
            if (!first)
            {
                _ = builder.Append(',');
            }

            first = false;
            if (block is Paragraph paragraph)
            {
                _ = builder.Append("p(").Append(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).Append(')');
            }
            else if (block is List list)
            {
                AppendList(builder, list);
            }
            else if (block is Table table)
            {
                AppendTable(builder, table);
            }
        }
    }

    /// <summary>Appends the description of a list.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="list">The list.</param>
    private static void AppendList(StringBuilder builder, List list)
    {
        _ = builder.Append("ul[");
        var first = true;
        foreach (var item in list.ListItems)
        {
            if (!first)
            {
                _ = builder.Append(',');
            }

            first = false;
            _ = builder.Append("li(");
            Append(builder, item.Blocks);
            _ = builder.Append(')');
        }

        _ = builder.Append(']');
    }

    /// <summary>Appends the description of the cells of a table: the paragraphs of a cell joined by a slash, the cells joined by a bar.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="table">The table.</param>
    private static void AppendTable(StringBuilder builder, Table table)
    {
        _ = builder.Append("t(");
        var first = true;
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    if (!first)
                    {
                        _ = builder.Append('|');
                    }

                    first = false;
                    var paragraphs = new List<string>();
                    foreach (var block in cell.Blocks)
                    {
                        paragraphs.Add(new TextRange(block.ContentStart, block.ContentEnd).Text);
                    }

                    _ = builder.Append(string.Join('/', paragraphs));
                }
            }
        }

        _ = builder.Append(')');
    }
}
