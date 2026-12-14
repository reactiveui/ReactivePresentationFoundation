// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how often an editor lays out and clones its document while the pointer hovers, the caret moves and text is edited, and that undo stays exact with the shared snapshots.</summary>
[NotInParallel]
public sealed class RichTextBoxEditCostTests
{
    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The number of rows of the table that the pointer moves over.</summary>
    private const int TableRows = 12;

    /// <summary>The number of columns of the table.</summary>
    private const int TableColumns = 3;

    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 60;

    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 40;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 320;

    /// <summary>The number of key presses that the allocation of the caret movement is measured over.</summary>
    private const int Presses = 20;

    /// <summary>The share by which the allocation of the long document may exceed the one of the short document.</summary>
    private const double AllowedGrowth = 1.5;

    /// <summary>The number of edits that undo and redo are checked over.</summary>
    private const int Steps = 4;

    /// <summary>The number of paragraphs of the document whose topology snapshot is built again.</summary>
    private const int SnapshotParagraphs = 200;

    /// <summary>The bytes that a snapshot keeps for a symbol: the symbol, the scope that holds it and the text offset behind it.</summary>
    private const int BytesPerSymbol = 28;

    /// <summary>The share of what a snapshot holds that rebuilding it may allocate, which leaves room for the lists of elements and runs.</summary>
    private const int AllowedSnapshotGrowth = 2;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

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

    /// <summary>Moving the pointer over the cells of a table, with the layout pass that follows each move, builds no document layout: the pointer being over a cell changes no layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoveringOverTableCellsBuildsNoLayout()
    {
        var box = CreateTableBox(out var points);
        LayOut(box);

        var before = FlowInternals.LayoutBuildCount;
        foreach (var point in points)
        {
            box.DispatchPointerMoved(point);
            LayOut(box);
        }

        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(0);
    }

    /// <summary>A style trigger on the pointer being over a paragraph still changes the paragraph and lays the document out again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHoverTriggerStillChangesAndLaysOutTheParagraph()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var style = new Style(typeof(Paragraph));
        style.Triggers.Add(new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true, Setters = { new Setter(TextElement.FontWeightProperty, FontWeights.Bold) } });
        var first = new Paragraph(new Run(Line)) { Style = style, Margin = default };
        var second = new Paragraph(new Run(Line)) { Margin = default };
        box.Document.Blocks.Add(first);
        box.Document.Blocks.Add(second);
        LayOut(box);
        var inFirst = Middle(first);
        var inSecond = Middle(second);

        var before = FlowInternals.LayoutBuildCount;
        box.DispatchPointerMoved(inFirst);
        var weightOver = first.FontWeight;
        LayOut(box);
        _ = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var buildsOver = FlowInternals.LayoutBuildCount - before;
        box.DispatchPointerMoved(inSecond);
        var weightAfter = first.FontWeight;

        await Assert.That(weightOver).IsEqualTo(FontWeights.Bold);
        await Assert.That(buildsOver).IsGreaterThan(0);
        await Assert.That(weightAfter).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>Typing a character and laying the editor out afterwards builds the document layout once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingBuildsTheLayoutOnce()
    {
        var box = CreateParagraphBox(ShortDocument);
        Type(box, "x");
        LayOut(box);

        var before = FlowInternals.LayoutBuildCount;
        Type(box, "y");
        LayOut(box);

        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(1);
    }

    /// <summary>Invalidating the measure of an editor that built its layout before still builds the layout again, which observes a measurement service that changed behind its identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnExplicitMeasureInvalidationStillBuildsTheLayoutAgain()
    {
        var box = CreateParagraphBox(ShortDocument);
        LayOut(box);

        var before = FlowInternals.LayoutBuildCount;
        box.InvalidateMeasure();
        LayOut(box);

        await Assert.That(FlowInternals.LayoutBuildCount - before).IsGreaterThan(0);
    }

    /// <summary>An edit clones the document once, for the undo state after it, and the clone before it is the one the last edit made.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditClonesTheDocumentOnce()
    {
        var box = CreateParagraphBox(ShortDocument);
        Type(box, "x");
        var middle = Nth(box, ShortDocument / Halves);
        box.Selection.Select(middle.ContentEnd, middle.ContentEnd);

        var typed = Clones(() => Type(box, "y"));
        var joined = Clones(() => Press(box, Key.Delete));
        var moved = Clones(() => Press(box, Key.Left));

        await Assert.That(typed).IsEqualTo(1);
        await Assert.That(joined).IsEqualTo(1);
        await Assert.That(moved).IsEqualTo(0);
    }

    /// <summary>Undo and redo restore every state of a series of edits, with caret moves between them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoAndRedoRestoreEveryEdit()
    {
        var box = CreateParagraphBox(Steps);
        var states = new List<string> { Text(box) };
        for (var step = 0; step < Steps; step++)
        {
            Press(box, Key.Left);
            Type(box, ((char)('a' + step)).ToString());
            states.Add(Text(box));
        }

        var undone = new List<string>();
        for (var step = 0; step < Steps; step++)
        {
            _ = box.Undo();
            undone.Add(Text(box));
        }

        var redone = new List<string>();
        for (var step = 0; step < Steps; step++)
        {
            _ = box.Redo();
            redone.Add(Text(box));
        }

        for (var step = 0; step < Steps; step++)
        {
            await Assert.That(undone[step]).IsEqualTo(states[Steps - step - 1]);
            await Assert.That(redone[step]).IsEqualTo(states[step + 1]);
        }
    }

    /// <summary>A change that does not go through the editor is part of the state that the next edit is undone to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnExternalChangeIsKeptByTheNextUndo()
    {
        var box = CreateParagraphBox(Steps);
        Type(box, "a");
        var afterTyping = Text(box);
        var paragraph = Nth(box, 0);
        paragraph.Inlines.Add(new Run("EXT"));
        paragraph.FontWeight = FontWeights.Bold;
        var afterExternal = Text(box);
        Type(box, "b");

        _ = box.Undo();
        var firstUndo = Text(box);
        var restored = Nth(box, 0).FontWeight;
        _ = box.Undo();
        var secondUndo = Text(box);
        var weightBeforeStyle = Nth(box, 0).FontWeight;
        _ = box.Undo();
        var thirdUndo = Text(box);

        await Assert.That(firstUndo).IsEqualTo(afterExternal);
        await Assert.That(restored).IsEqualTo(FontWeights.Bold);
        await Assert.That(secondUndo).IsEqualTo(afterExternal);
        await Assert.That(weightBeforeStyle).IsEqualTo(FontWeights.Normal);
        await Assert.That(thirdUndo).IsEqualTo(afterTyping);
    }

    /// <summary>Moving the caret allocates the same for a long document as for a short one, because it neither copies the text nor parses all of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretMovementAllocationDoesNotGrowWithTheDocument()
    {
        var shortBytes = AllocatedByMovement(ShortDocument);
        var longBytes = AllocatedByMovement(LongDocument);

        await Assert.That((double)longBytes).IsLessThan(shortBytes * AllowedGrowth);
    }

    /// <summary>Building the topology snapshot of a document that changed allocates little more than the snapshot holds, because its lists are sized for the snapshot that was built before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RebuildingTheSymbolSnapshotAllocatesLittleMoreThanItHolds()
    {
        var document = new FlowDocument();
        for (var index = 0; index < SnapshotParagraphs; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(Line)));
        }

        _ = FlowInternals.SymbolCount(document);
        ((Paragraph)document.Blocks.FirstBlock).Inlines.Add(new Run("!"));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var symbols = FlowInternals.SymbolCount(document);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsLessThan((long)symbols * BytesPerSymbol * AllowedSnapshotGrowth);
    }

    /// <summary>Creates an editor with a table of rows of cells and the control relative points in the middle of the cells.</summary>
    /// <param name="points">Receives the points, row by row.</param>
    /// <returns>The editor, laid out.</returns>
    private static RichTextBox CreateTableBox(out List<Point> points)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var table = new Table { CellSpacing = 0 };
        for (var column = 0; column < TableColumns; column++)
        {
            table.Columns.Add(new() { Width = new(ColumnWidth) });
        }

        var group = new TableRowGroup();
        var cells = new List<Paragraph>();
        for (var row = 0; row < TableRows; row++)
        {
            var tableRow = new TableRow();
            for (var column = 0; column < TableColumns; column++)
            {
                var paragraph = new Paragraph(new Run($"r{row}c{column}")) { Margin = default };
                cells.Add(paragraph);
                tableRow.Cells.Add(new(paragraph));
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        LayOut(box);
        points = [];
        foreach (var paragraph in cells)
        {
            points.Add(Middle(paragraph));
        }

        return box;
    }

    /// <summary>Creates an editor of paragraphs of the same text, laid out, with the caret at the end of the middle paragraph.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateParagraphBox(int paragraphs)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        for (var index = 0; index < paragraphs; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run(Line)));
        }

        box.ClearUndo();
        LayOut(box);
        var middle = Nth(box, paragraphs / Halves);
        box.Selection.Select(middle.ContentEnd, middle.ContentEnd);
        LayOut(box);
        return box;
    }

    /// <summary>Measures and arranges the editor in its size.</summary>
    /// <param name="box">The editor.</param>
    private static void LayOut(RichTextBox box)
    {
        box.Measure(new(EditorWidth, EditorHeight));
        box.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Gets the point in the middle of the first character of a paragraph, relative to the editor.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The point.</returns>
    private static Point Middle(Paragraph paragraph)
    {
        var rectangle = paragraph.ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Forward);
        return new(rectangle.X + 1, rectangle.Y + (rectangle.Height / Halves));
    }

    /// <summary>Gets a paragraph of a document by its position.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="index">The index of the block.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Nth(RichTextBox box, int index)
    {
        var block = box.Document.Blocks.FirstBlock;
        for (var skipped = 0; skipped < index; skipped++)
        {
            block = block.NextBlock;
        }

        return (Paragraph)block;
    }

    /// <summary>Gets the text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text.</returns>
    private static string Text(RichTextBox box) => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

    /// <summary>Types text as the text input of a keyboard.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Type(RichTextBox box, string text) => box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Presses a key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    private static void Press(RichTextBox box, Key key) => box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Counts the document clones that an action makes.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The number of clones.</returns>
    private static long Clones(Action action)
    {
        var before = FlowInternals.DocumentCloneCount;
        action();
        return FlowInternals.DocumentCloneCount - before;
    }

    /// <summary>Measures what presses of the left and right keys allocate for a document of paragraphs.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread.</returns>
    private static long AllocatedByMovement(int paragraphs)
    {
        var box = CreateParagraphBox(paragraphs);
        for (var warm = 0; warm < Presses; warm++)
        {
            Press(box, Key.Left);
            Press(box, Key.Right);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var press = 0; press < Presses; press++)
        {
            Press(box, Key.Left);
            Press(box, Key.Right);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
