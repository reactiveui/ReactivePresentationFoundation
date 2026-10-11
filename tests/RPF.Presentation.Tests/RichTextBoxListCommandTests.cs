// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the list and indentation commands of the rich text box and the keys that run them.</summary>
[NotInParallel]
public sealed class RichTextBoxListCommandTests
{
    /// <summary>The step of one indentation.</summary>
    private const double Step = 20;

    /// <summary>The width of two indentation steps.</summary>
    private const double DoubleStep = 40;

    /// <summary>The index of the third paragraph.</summary>
    private const int Third = 2;

    /// <summary>The structure of a bulleted list of two items.</summary>
    private const string TwoItems = "ul[li(p(a)),li(p(b))]";

    /// <summary>The structure of a bulleted list of three items.</summary>
    private const string ThreeItems = "ul[li(p(a)),li(p(b)),li(p(c))]";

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

    /// <summary>Bullets turn the selected paragraphs into the items of one list and leave the others alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToggleBulletsWrapsTheSelectedParagraphsInOneList()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a)),li(p(b))],p(c)");
    }

    /// <summary>Toggling bullets on a bulleted list turns its items back into paragraphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToggleBulletsAgainUnwrapsTheItems()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        var wrapped = Describe(box);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(wrapped).IsEqualTo(ThreeItems);
        await Assert.That(Describe(box)).IsEqualTo("p(a),p(b),p(c)");
    }

    /// <summary>Numbering on a bulleted list switches its marker style and keeps one list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToggleNumberingSwitchesTheMarkerStyle()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.ToggleNumbering.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ol[li(p(a)),li(p(b))]");
        await Assert.That(((List)box.Document.Blocks[0]).MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
    }

    /// <summary>A new list stays apart from the lists next to it, as ToggleBullets of WPF merges no lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletsStayApartFromTheListsAroundThem()
    {
        var box = Create("a", "b", "c");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        var apart = Describe(box);
        Place(box, 1);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(apart).IsEqualTo("ul[li(p(a))],p(b),ul[li(p(c))]");
        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],ul[li(p(b))],ul[li(p(c))]");
    }

    /// <summary>Numbering next to a bulleted list stays a list of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumberingDoesNotMergeWithABulletedList()
    {
        var box = Create("a", "b");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.ToggleNumbering.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],ol[li(p(b))]");
    }

    /// <summary>Increasing the indentation of a list item nests it under the item before it, and decreasing brings it back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentationNestsAndUnnestsListItems()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var nested = Describe(box);
        EditingCommands.DecreaseIndentation.Execute(null, box);

        await Assert.That(nested).IsEqualTo("ul[li(p(a),ul[li(p(b))]),li(p(c))]");
        await Assert.That(Describe(box)).IsEqualTo(ThreeItems);
    }

    /// <summary>The first item of a list cannot be nested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFirstListItemDoesNotIndent()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 0);
        EditingCommands.IncreaseIndentation.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo(TwoItems);
    }

    /// <summary>Decreasing the indentation of a first-level item takes it out of the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutdentingAFirstLevelItemLeavesTheList()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.DecreaseIndentation.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],p(b),ul[li(p(c))]");
    }

    /// <summary>Toggling bullets on a nested bulleted item turns it into a paragraph of the outer level.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToggleBulletsOnANestedItemRemovesItsMarker()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a),p(b)),li(p(c))]");
    }

    /// <summary>The tab key at the start of a list item nests it and Shift+Tab brings it back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabAndShiftTabIndentAtTheStartOfAListItem()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        Press(box, Key.Tab, ModifierKeys.None);
        var nested = Describe(box);
        Press(box, Key.Tab, ModifierKeys.Shift);

        await Assert.That(nested).IsEqualTo("ul[li(p(a),ul[li(p(b))])]");
        await Assert.That(Describe(box)).IsEqualTo(TwoItems);
    }

    /// <summary>The tab key inside a paragraph enters a tab character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabInsideAParagraphEntersATab()
    {
        var box = Create("ab");
        var inside = Para(box, 0).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(inside, inside);
        Press(box, Key.Tab, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("p(a\tb)");
    }

    /// <summary>Enter in an empty list item ends the list, or outdents a nested item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterInAnEmptyListItemLeavesTheList()
    {
        var box = Create("a", string.Empty);
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        Press(box, Key.Enter, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a))],p()");
    }

    /// <summary>Enter in a list item with text splits the item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterInAListItemWithTextAddsAnItem()
    {
        var box = Create("ab");
        Place(box, 0);
        EditingCommands.ToggleBullets.Execute(null, box);
        var inside = Para(box, 0).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(inside, inside);
        Press(box, Key.Enter, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo(TwoItems);
    }

    /// <summary>Backspace at the start of a list item removes its marker first, joining it to the item before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfAListItemRemovesTheMarker()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 1);
        Press(box, Key.Back, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("ul[li(p(a),p(b))]");
    }

    /// <summary>Backspace at the start of the first item makes it a plain paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfTheFirstItemMakesItAParagraph()
    {
        var box = Create("a", "b");
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);
        Place(box, 0);
        Press(box, Key.Back, ModifierKeys.None);

        await Assert.That(Describe(box)).IsEqualTo("p(a),ul[li(p(b))]");
    }

    /// <summary>Indentation of plain paragraphs changes the first line indent, then the margin, by the upstream step.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentationOfAPlainParagraphChangesTheTextIndentThenTheMargin()
    {
        var box = Create("a");
        Place(box, 0);
        var paragraph = Para(box, 0);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var first = (paragraph.TextIndent, Leading(paragraph));
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var second = (paragraph.TextIndent, Leading(paragraph));
        EditingCommands.DecreaseIndentation.Execute(null, box);
        var third = (paragraph.TextIndent, Leading(paragraph));
        EditingCommands.DecreaseIndentation.Execute(null, box);

        await Assert.That(first).IsEqualTo((Step, 0.0));
        await Assert.That(second).IsEqualTo((Step, Step));
        await Assert.That(third).IsEqualTo((0.0, Step));
        await Assert.That((paragraph.TextIndent, Leading(paragraph))).IsEqualTo((0.0, 0.0));
    }

    /// <summary>Indentation of a selection of paragraphs moves the margin of each by one step and not below zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentationOfASelectionShiftsEveryMargin()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var margins = (Leading(Para(box, 0)), Leading(Para(box, 1)), Leading(Para(box, Third)));
        EditingCommands.DecreaseIndentation.Execute(null, box);
        EditingCommands.DecreaseIndentation.Execute(null, box);
        EditingCommands.DecreaseIndentation.Execute(null, box);

        await Assert.That(margins).IsEqualTo((DoubleStep, DoubleStep, 0.0));
        await Assert.That((Leading(Para(box, 0)), Leading(Para(box, 1)))).IsEqualTo((0.0, 0.0));
    }

    /// <summary>Backspace at the start of an indented paragraph outdents it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAtTheStartOfAnIndentedParagraphOutdents()
    {
        var box = Create("a", "b");
        Place(box, 1);
        Para(box, 1).Margin = new(Step, 0, 0, 0);
        Press(box, Key.Back, ModifierKeys.None);

        await Assert.That(Leading(Para(box, 1))).IsEqualTo(0.0);
        await Assert.That(Describe(box)).IsEqualTo("p(a),p(b)");
    }

    /// <summary>The list commands report as upstream: bullets and numbering always, indentation when editable and tabs are accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommandsReportTheirAvailabilityAsUpstream()
    {
        var box = new RichTextBox();
        var withoutTabs = (
            EditingCommands.ToggleBullets.CanExecute(null, box),
            EditingCommands.ToggleNumbering.CanExecute(null, box),
            EditingCommands.IncreaseIndentation.CanExecute(null, box),
            EditingCommands.DecreaseIndentation.CanExecute(null, box));
        box.AcceptsTab = true;
        var withTabs = (EditingCommands.IncreaseIndentation.CanExecute(null, box), EditingCommands.DecreaseIndentation.CanExecute(null, box));
        box.IsReadOnly = true;
        var readOnly = EditingCommands.IncreaseIndentation.CanExecute(null, box);

        await Assert.That(withoutTabs).IsEqualTo((true, true, false, false));
        await Assert.That(withTabs).IsEqualTo((true, true));
        await Assert.That(readOnly).IsFalse();
    }

    /// <summary>A read-only rich text box keeps its paragraphs when a list command runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyRichTextBoxKeepsItsParagraphs()
    {
        var box = Create("a", "b");
        box.IsReadOnly = true;
        Select(box, 0, 1);
        EditingCommands.ToggleBullets.Execute(null, box);

        await Assert.That(Describe(box)).IsEqualTo("p(a),p(b)");
    }

    /// <summary>Each list command is one undo unit and the selection stays where it was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachListCommandIsOneUndoUnit()
    {
        var box = Create("a", "b", "c");
        Select(box, 0, Third);
        EditingCommands.ToggleBullets.Execute(null, box);
        var selected = box.Selection.Text;
        Place(box, 1);
        EditingCommands.IncreaseIndentation.Execute(null, box);
        var nested = Describe(box);
        _ = box.Undo();
        var afterFirstUndo = Describe(box);
        _ = box.Undo();
        var afterSecondUndo = Describe(box);
        _ = box.Redo();

        await Assert.That(selected).IsEqualTo("a\r\nb\r\nc");
        await Assert.That(nested).IsEqualTo("ul[li(p(a),ul[li(p(b))]),li(p(c))]");
        await Assert.That(afterFirstUndo).IsEqualTo(ThreeItems);
        await Assert.That(afterSecondUndo).IsEqualTo("p(a),p(b),p(c)");
        await Assert.That(Describe(box)).IsEqualTo(ThreeItems);
    }

    /// <summary>The blocks of a list item know their neighbours and their sibling collection, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlocksOfAListItemKnowTheirSiblings()
    {
        var first = new Paragraph(new Run("a"));
        var second = new Paragraph(new Run("b"));
        var item = new ListItem(first);
        item.Blocks.Add(second);

        await Assert.That(first.NextBlock).IsSameReferenceAs(second);
        await Assert.That(second.PreviousBlock).IsSameReferenceAs(first);
        await Assert.That(first.PreviousBlock).IsNull();
        await Assert.That(second.SiblingBlocks).IsSameReferenceAs(item.Blocks);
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

    /// <summary>Gets the leading margin of a paragraph, which is zero while the margin is still the default.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The left margin.</returns>
    private static double Leading(Paragraph paragraph) => double.IsNaN(paragraph.Margin.Left) ? 0 : paragraph.Margin.Left;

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
    /// <returns>The structure, for example a list of two items followed by a paragraph.</returns>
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
