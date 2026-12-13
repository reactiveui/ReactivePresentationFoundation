// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the list editing that follows TextEditorLists, TextRangeEditLists and TextRangeEdit of WPF 11.0.0.</summary>
[NotInParallel]
public sealed class RichTextBoxListEditingParityTests
{
    /// <summary>The font size that the clone tests set on lists and items.</summary>
    private const double CloneFontSize = 21;

    /// <summary>The width of the border of the clone tests.</summary>
    private const double CloneBorder = 3;

    /// <summary>The index of the third paragraph.</summary>
    private const int Third = 2;

    /// <summary>The number of lists that remain when a nested item is taken out and split off.</summary>
    private const int ListsAfterSplit = 3;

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

    /// <summary>Switching the marker style of a list does not join it with a list beside it, as TextEditorLists sets only the property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheMarkerStyleKeepsTheNeighbouringListApart()
    {
        var box = Create("a", "b");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.ToggleNumbering.Execute(null, box);
        Place(box, 0);
        EditingCommands.ToggleNumbering.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ol[li(p(a))],ol[li(p(b))]");
    }

    /// <summary>A new list does not join the lists around it: TextRangeEditLists leaves the merge of ConvertParagraphsToListItems commented out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewListsStayApartFromTheListsAroundThem()
    {
        var box = Create("a", "b", "c");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],ul[li(p(b))],ul[li(p(c))]");
    }

    /// <summary>The list that holds an indented item is a clone of the list with all its local values, as InsertElementClone makes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentingCopiesEveryLocalValueOfTheList()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        var list = (List)box.Document.Blocks.FirstBlock!;
        list.FontSize = CloneFontSize;
        list.BorderThickness = new(CloneBorder);
        list.BorderBrush = Brushes.Red;
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);

        var nested = (List)list.ListItems[0].Blocks.LastBlock!;
        await Assert.That(nested.FontSize).IsEqualTo(CloneFontSize);
        Thickness border = new(CloneBorder);
        await Assert.That(nested.BorderThickness).IsEqualTo(border);
        await Assert.That(nested.BorderBrush).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>The list that is cut off by taking items out of it keeps every local value of the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutdentingTheMiddleItemKeepsTheLocalValuesOfTheRemainingList()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        var list = (List)box.Document.Blocks.FirstBlock!;
        list.FontSize = CloneFontSize;
        list.Margin = new(0, 0, CloneBorder, 0);
        Place(box, 1);
        EditingCommands.DecreaseIndentation.Execute(null, box);

        var tail = (List)box.Document.Blocks.LastBlock!;
        await Assert.That(tail).IsNotSameReferenceAs(list);
        await Assert.That(tail.FontSize).IsEqualTo(CloneFontSize);
        Thickness margin = new(0, 0, CloneBorder, 0);
        await Assert.That(tail.Margin).IsEqualTo(margin);
    }

    /// <summary>Enter in a list item copies every local value of the item to the item it starts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterCopiesEveryLocalValueOfTheListItem()
    {
        var box = Create("ab");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        var item = ((List)box.Document.Blocks.FirstBlock!).ListItems[0];
        item.BorderThickness = new(CloneBorder);
        item.FontSize = CloneFontSize;
        item.BorderBrush = Brushes.Blue;
        var inside = Para(box, 0).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(inside, inside);
        Press(box, Key.Enter, ModifierKeys.None);

        var second = ((List)box.Document.Blocks.FirstBlock!).ListItems[1];
        Thickness border = new(CloneBorder);
        await Assert.That(second.BorderThickness).IsEqualTo(border);
        await Assert.That(second.FontSize).IsEqualTo(CloneFontSize);
        await Assert.That(second.BorderBrush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Turning paragraphs into list items gives the whole list the flow direction of the first paragraph, as List.Apply does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletsGiveEveryParagraphTheFlowDirectionOfTheFirst()
    {
        var box = Create("a", "b");
        Para(box, 1).FlowDirection = FlowDirection.RightToLeft;
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);

        var list = (List)box.Document.Blocks.FirstBlock!;
        await Assert.That(list.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(Para(box, 1).FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>A selection that ends inside a nested list while more items follow it crosses a list boundary and the list commands do nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASelectionEndingInTheMiddleOfANestedListIsNotInOneList()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        Place(box, Third);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var before = Describe(box);
        box.Selection.Select(Para(box, 0).ContentStart, Para(box, 1).ContentEnd);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(before).IsEqualTo("ul[li(p(a),ul[li(p(b)),li(p(c))])]");
        await Assert.That(Describe(box)).IsEqualTo(before);
    }

    /// <summary>A selection from the outer item to the end of the last nested item is inside one list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASelectionEndingAtTheEndOfTheNestedListIsInOneList()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        Place(box, Third);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        box.Selection.Select(Para(box, 0).ContentStart, Para(box, Third).ContentEnd);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("p(a),ul[li(p(b)),li(p(c))]");
    }

    /// <summary>Enter in a list item whose paragraph holds only an empty run leaves the list, as the paragraph has no content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterInAListItemWithAnEmptyRunLeavesTheList()
    {
        var box = Create("a", "x");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        var emptied = Para(box, 1);
        emptied.Inlines.Clear();
        emptied.Inlines.Add(new Run(string.Empty));
        Place(box, 1);
        Press(box, Key.Enter, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],p()");
    }

    /// <summary>Delete at the end of the last list item joins the paragraph after the list to the item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfTheLastItemJoinsTheParagraphAfterTheList()
    {
        var box = Create("a", "b");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        SelectSeparator(box, 0);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(ab))]");
    }

    /// <summary>Delete at the end of a nested item joins the next outer item to it, and the outer item goes away.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfANestedItemJoinsTheNextOuterItem()
    {
        var box = CreateNested();
        SelectSeparator(box, 1);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a),ul[li(p(bc))])]");
    }

    /// <summary>Delete at the end of an outer item joins the first nested item to it and the emptied nested list goes away.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAtTheEndOfAnOuterItemJoinsTheFirstNestedItem()
    {
        var box = CreateNested();
        SelectSeparator(box, 0);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(ab)),li(p(c))]");
    }

    /// <summary>A selection that runs from an item into the paragraph after the list joins the two ends and drops what is between them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingAcrossTheEndOfAListJoinsTheEnds()
    {
        var box = Create("abc", "def", "ghi");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        var start = Para(box, 0).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        var end = Para(box, Third).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(start, end);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(ahi))]");
    }

    /// <summary>When the first paragraph of a join is empty the second one stays with its own formatting, as MergeParagraphs removes the empty first one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JoiningAnEmptyParagraphKeepsTheFormattingOfTheFollowingOne()
    {
        var box = Create(string.Empty, "x");
        Para(box, 0).TextAlignment = TextAlignment.Center;
        Para(box, 1).TextAlignment = TextAlignment.Right;
        SelectSeparator(box, 0);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
        await Assert.That(((Paragraph)box.Document.Blocks.FirstBlock!).TextAlignment).IsEqualTo(TextAlignment.Right);
    }

    /// <summary>When the second paragraph of a join is empty the first one keeps its formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JoiningAnEmptyFollowingParagraphKeepsTheFormattingOfTheFirst()
    {
        var box = Create("x", string.Empty);
        Para(box, 0).TextAlignment = TextAlignment.Right;
        Para(box, 1).TextAlignment = TextAlignment.Center;
        SelectSeparator(box, 0);
        Press(box, Key.Delete, ModifierKeys.None);

        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
        await Assert.That(((Paragraph)box.Document.Blocks.FirstBlock!).TextAlignment).IsEqualTo(TextAlignment.Right);
    }

    /// <summary>A flow direction applied to a nested item takes the item out of the nesting first, so the lists split around it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDirectionOfANestedItemUnindentsItAndSplitsTheLists()
    {
        var box = CreateNested();
        box.Selection.Select(Para(box, 1).ContentStart, Para(box, 1).ContentEnd);
        box.Selection.ApplyPropertyValue(Block.FlowDirectionProperty, FlowDirection.RightToLeft);

        var lists = new List<List>();
        foreach (var block in box.Document.Blocks)
        {
            if (block is List list)
            {
                lists.Add(list);
            }
        }

        await Assert.That(lists.Count).IsEqualTo(ListsAfterSplit);
        await Assert.That(lists[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(lists[1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(Para(box, 1).FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(Para(box, Third).FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>Creates a list of an item with a nested item and an item after it.</summary>
    /// <returns>The editor with the structure <c>ul[li(p(a),ul[li(p(b))]),li(p(c))]</c>.</returns>
    private static RichTextBox CreateNested()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        return box;
    }

    /// <summary>Creates a rich text box that accepts tabs, with one paragraph for each text.</summary>
    /// <param name="texts">The paragraph texts.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox Create(params string[] texts)
    {
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        foreach (var text in texts)
        {
            box.Document.Blocks.Add(text.Length == 0 ? new Paragraph() : new Paragraph(new Run(text)));
        }

        box.ClearUndo();
        return box;
    }

    /// <summary>Finds a paragraph of the document in reading order, wherever lists hold it.</summary>
    /// <param name="box">The rich text box.</param>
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
                foreach (var item in list.ListItems)
                {
                    Collect(item.Blocks, paragraphs);
                }
            }
        }
    }

    /// <summary>Puts the caret at the start of a paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="index">The index of the paragraph.</param>
    private static void Place(RichTextBox box, int index) => box.Selection.Select(Para(box, index).ContentStart, Para(box, index).ContentStart);

    /// <summary>Selects the separator between a paragraph and the paragraph that follows it, which is what Delete at the end of the paragraph removes.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="index">The index of the first paragraph.</param>
    private static void SelectSeparator(RichTextBox box, int index) => box.Selection.Select(Para(box, index).ContentEnd, Para(box, index + 1).ContentStart);

    /// <summary>Selects from the start of one paragraph to the end of another.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="first">The index of the first paragraph.</param>
    /// <param name="last">The index of the last paragraph.</param>
    private static void Select(RichTextBox box, int first, int last) => box.Selection.Select(Para(box, first).ContentStart, Para(box, last).ContentEnd);

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(RichTextBox box, Key key, ModifierKeys modifiers) =>
        box.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Describes the blocks of the document as text.</summary>
    /// <param name="box">The rich text box.</param>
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
        }
    }

    /// <summary>Appends the description of a list.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="list">The list.</param>
    private static void AppendList(StringBuilder builder, List list)
    {
        _ = builder.Append(list.MarkerStyle is >= TextMarkerStyle.Disc and <= TextMarkerStyle.Box ? "ul[" : "ol[");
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
}
