// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the flow direction of paragraphs and lists, the list commands inside table cells, floaters and figures, and the command that removes list markers.</summary>
[NotInParallel]
public sealed class RichTextBoxListStructureTests
{
    /// <summary>The number of items, lists or blocks that the tests expect twice.</summary>
    private const int Pair = 2;

    /// <summary>The number of lists after a list was split in three.</summary>
    private const int Three = 3;

    /// <summary>The leading margin of the paragraphs of the margin tests.</summary>
    private const double Indent = 20;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A flow direction applied to the middle item splits the list into three lists, and only the middle one changes its direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionOfTheMiddleItemSplitsTheList()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[1].ContentStart, paragraphs[1].ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = Lists(box);
        await Assert.That(lists.Count).IsEqualTo(Three);
        await Assert.That(lists[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(lists[2].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[1].ListItems.Count).IsEqualTo(1);
        await Assert.That(paragraphs[1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(paragraphs[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[0].MarkerStyle).IsEqualTo(lists[1].MarkerStyle);
    }

    /// <summary>A flow direction applied to the first item splits the list in two.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionOfTheFirstItemSplitsTheListInTwo()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[0].ContentStart, paragraphs[0].ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = Lists(box);
        await Assert.That(lists.Count).IsEqualTo(Pair);
        await Assert.That(lists[0].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(lists[0].ListItems.Count).IsEqualTo(1);
        await Assert.That(lists[1].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[1].ListItems.Count).IsEqualTo(Pair);
    }

    /// <summary>A flow direction applied to every item changes the one list and splits nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionOfAllItemsKeepsOneList()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[0].ContentStart, paragraphs[2].ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = Lists(box);
        await Assert.That(lists.Count).IsEqualTo(1);
        await Assert.That(lists[0].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(lists[0].ListItems.Count).IsEqualTo(Three);
        await Assert.That(paragraphs[2].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
    }

    /// <summary>The flow direction a list already has changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSameFlowDirectionDoesNotSplitTheList()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[1].ContentStart, paragraphs[1].ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.LeftToRight);

        await Assert.That(Lists(box).Count).IsEqualTo(1);
    }

    /// <summary>A caret in an item takes the flow direction for that item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionAtACaretAppliesToItsItem()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[1].ContentStart, paragraphs[1].ContentStart);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = Lists(box);
        await Assert.That(lists.Count).IsEqualTo(Three);
        await Assert.That(lists[1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
    }

    /// <summary>The direction of a nested item takes the item out of the outer item and splits the outer list around it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionOfANestedItemSplitsTheOuterList()
    {
        var inner = new Paragraph(new Run("inner"));
        var outerFirst = new Paragraph(new Run("one"));
        var first = new ListItem(outerFirst);
        first.Blocks.Add(new List(new ListItem(inner)));
        var outerSecond = new Paragraph(new Run("two"));
        var list = new List(first);
        list.ListItems.Add(new(outerSecond));
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(list);
        box.ClearUndo();
        box.Selection.Select(inner.ContentStart, inner.ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = Lists(box);
        await Assert.That(lists.Count).IsEqualTo(Three);
        await Assert.That(lists[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(inner.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(outerFirst.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[2].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(outerSecond.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>A flow direction applied to a plain paragraph mirrors its margins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionMirrorsTheMarginOfAParagraph()
    {
        var paragraph = new Paragraph(new Run("a")) { Margin = new(Indent, 0, 0, 0) };
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(paragraph);
        box.ClearUndo();
        box.Selection.Select(paragraph.ContentStart, paragraph.ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        Thickness expected = new(0, 0, Indent, 0);
        await Assert.That(paragraph.Margin).IsEqualTo(expected);
    }

    /// <summary>The flow direction of a selection reads back from the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionReadsBackFromTheSelection()
    {
        var paragraph = new Paragraph(new Run("a"));
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(paragraph);
        box.ClearUndo();
        box.Selection.Select(paragraph.ContentStart, paragraph.ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        await Assert.That(box.Selection.GetPropertyValue(Block.FlowDirectionProperty)).IsEqualTo(FlowDirection.RightToLeft);
    }

    /// <summary>The RemoveListMarkers command and its gesture take the items out of the list and keep their text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemoveListMarkersTakesTheItemsOutOfTheList()
    {
        var (box, paragraphs) = CreateList("a", "b", "c");
        box.Selection.Select(paragraphs[0].ContentStart, paragraphs[2].ContentEnd);
        box.RaiseEvent(new KeyEventArgs(Key.R, ModifierKeys.Control | ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });

        await Assert.That(Lists(box).Count).IsEqualTo(0);
        await Assert.That(box.Document.Blocks.Count).IsEqualTo(Three);
        await Assert.That(box.Document.Blocks.FirstBlock).IsSameReferenceAs(paragraphs[0]);
    }

    /// <summary>Bullets in a table cell turn its paragraphs into a list inside the cell, and bullets again take them out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletsInATableCellWrapAndUnwrapItsParagraphs()
    {
        var first = new Paragraph(new Run("a"));
        var second = new Paragraph(new Run("b"));
        var cell = new TableCell();
        cell.Blocks.Add(first);
        cell.Blocks.Add(second);
        var box = CreateWithCell(cell);
        box.Selection.Select(first.ContentStart, second.ContentEnd);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(cell.Blocks.Count).IsEqualTo(1);
        var list = (List)cell.Blocks.FirstBlock!;
        await Assert.That(list.ListItems.Count).IsEqualTo(Pair);
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        EditingCommands.ToggleBullets.Execute(null, box);
        await Assert.That(cell.Blocks.Count).IsEqualTo(Pair);
        await Assert.That(cell.Blocks.FirstBlock).IsSameReferenceAs(first);
    }

    /// <summary>Numbering in a table cell and indentation nest and unnest its items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentationInATableCellNestsItsListItems()
    {
        var first = new Paragraph(new Run("a"));
        var second = new Paragraph(new Run("b"));
        var cell = new TableCell();
        cell.Blocks.Add(first);
        cell.Blocks.Add(second);
        var box = CreateWithCell(cell);
        box.Selection.Select(first.ContentStart, second.ContentEnd);
        EditingCommands.ToggleNumbering.Execute(null, box);
        box.Selection.Select(second.ContentStart, second.ContentStart);
        EditingCommands.IncreaseIndentation.Execute(null, box);

        var list = (List)cell.Blocks.FirstBlock!;
        await Assert.That(list.ListItems.Count).IsEqualTo(1);
        await Assert.That(list.ListItems[0].Blocks.LastBlock).IsTypeOf<List>();
        EditingCommands.DecreaseIndentation.Execute(null, box);
        await Assert.That(list.ListItems.Count).IsEqualTo(Pair);
    }

    /// <summary>The RemoveListMarkers command in a table cell leaves the paragraphs in the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemoveListMarkersInATableCellKeepsTheParagraphsInTheCell()
    {
        var first = new Paragraph(new Run("a"));
        var second = new Paragraph(new Run("b"));
        var cell = new TableCell();
        cell.Blocks.Add(first);
        cell.Blocks.Add(second);
        var box = CreateWithCell(cell);
        box.Selection.Select(first.ContentStart, second.ContentEnd);
        EditingCommands.ToggleBullets.Execute(null, box);
        box.Selection.Select(first.ContentStart, second.ContentEnd);
        box.RaiseEvent(new KeyEventArgs(Key.R, ModifierKeys.Control | ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });

        await Assert.That(cell.Blocks.Count).IsEqualTo(Pair);
        await Assert.That(cell.Blocks.FirstBlock).IsSameReferenceAs(first);
    }

    /// <summary>Bullets in a floater and in a figure turn the paragraphs of the anchored block into a list.</summary>
    /// <param name="useFigure">Whether the anchored block is a figure, otherwise a floater.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BulletsInAnAnchoredBlockWrapItsParagraphs(bool useFigure)
    {
        var first = new Paragraph(new Run("a"));
        var second = new Paragraph(new Run("b"));
        AnchoredBlock anchored = useFigure ? new Figure() : new Floater();
        anchored.Blocks.Add(first);
        anchored.Blocks.Add(second);
        var host = new Paragraph(new Run("host"));
        host.Inlines.Add(anchored);
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(host);
        box.ClearUndo();
        box.Selection.Select(first.ContentStart, second.ContentEnd);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(anchored.Blocks.Count).IsEqualTo(1);
        await Assert.That(((List)anchored.Blocks.FirstBlock!).ListItems.Count).IsEqualTo(Pair);
        EditingCommands.ToggleBullets.Execute(null, box);
        await Assert.That(anchored.Blocks.Count).IsEqualTo(Pair);
    }

    /// <summary>Creates an editor with a bulleted list that has one item for each text.</summary>
    /// <param name="texts">The texts of the items.</param>
    /// <returns>The editor and the paragraphs of the items.</returns>
    private static (RichTextBox Box, List<Paragraph> Paragraphs) CreateList(params string[] texts)
    {
        var paragraphs = new List<Paragraph>();
        var list = new List { MarkerStyle = TextMarkerStyle.Disc };
        foreach (var text in texts)
        {
            var paragraph = new Paragraph(new Run(text));
            paragraphs.Add(paragraph);
            list.ListItems.Add(new(paragraph));
        }

        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(list);
        box.ClearUndo();
        return (box, paragraphs);
    }

    /// <summary>Creates an editor with a table of one row and one cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateWithCell(TableCell cell)
    {
        var table = new Table();
        table.Columns.Add(new());
        var group = new TableRowGroup();
        var row = new TableRow();
        row.Cells.Add(cell);
        group.Rows.Add(row);
        table.RowGroups.Add(group);
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        return box;
    }

    /// <summary>Lists the lists that stand among the blocks of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The lists in order.</returns>
    private static List<List> Lists(RichTextBox box)
    {
        var lists = new List<List>();
        foreach (var block in box.Document.Blocks)
        {
            if (block is List list)
            {
                lists.Add(list);
            }
        }

        return lists;
    }
}
