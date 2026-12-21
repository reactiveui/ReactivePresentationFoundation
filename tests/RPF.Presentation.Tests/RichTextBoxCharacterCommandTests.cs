// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the character commands of the rich text box: script positions, font size steps per run, line breaks and the selection text brush.</summary>
[NotInParallel]
public sealed class RichTextBoxCharacterCommandTests
{
    /// <summary>A text of six letters.</summary>
    private const string Letters = "abcdef";

    /// <summary>The width of the rich text box that is drawn.</summary>
    private const double Width = 300;

    /// <summary>The height of the rich text box that is drawn.</summary>
    private const double Height = 100;

    /// <summary>The size change of one font size step, which is one point.</summary>
    private const double OnePoint = 0.75;

    /// <summary>The font size of the text that is drawn.</summary>
    private const double FontSize = 12;

    /// <summary>The font size of the large run of the mixed size tests.</summary>
    private const double LargeSize = 20;

    /// <summary>The largest font size that a step reaches.</summary>
    private const double MaxSize = 1638;

    /// <summary>The share of the font size at which script text is drawn.</summary>
    private const double ScriptShare = 2.0 / 3.0;

    /// <summary>The number of text parts that the selected letters split a paragraph into.</summary>
    private const int ThreeParts = 3;

    /// <summary>Half of the size change of one font size step.</summary>
    private const double HalfPoint = OnePoint / 2;

    /// <summary>The offset where the line break tests split the paragraph.</summary>
    private const int SplitOffset = 2;

    /// <summary>The tolerance of the comparison of sizes.</summary>
    private const double Tolerance = 0.0001;

    /// <summary>The offset of the first selected letter.</summary>
    private const int SelectionStart = 1;

    /// <summary>The number of selected letters.</summary>
    private const int SelectionLength = 3;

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
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>The script commands set the font variants of the selected text, switch them off again and replace each other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptCommandsToggleTheFontVariantsOfTheSelection()
    {
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.ToggleSuperscript.Execute(null, box);
        var superscript = Variants(box);
        EditingCommands.ToggleSuperscript.Execute(null, box);
        var normal = Variants(box);
        EditingCommands.ToggleSubscript.Execute(null, box);
        var subscript = Variants(box);
        EditingCommands.ToggleSuperscript.Execute(null, box);
        var replaced = Variants(box);

        await Assert.That(superscript).IsEqualTo("Normal,Superscript,Normal");
        await Assert.That(normal).IsEqualTo("Normal,Normal,Normal");
        await Assert.That(subscript).IsEqualTo("Normal,Subscript,Normal");
        await Assert.That(replaced).IsEqualTo("Normal,Superscript,Normal");
    }

    /// <summary>The script commands are available in an editable rich text box and do nothing in a read-only one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptCommandsNeedAnEditableRichTextBox()
    {
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        var available = (EditingCommands.ToggleSubscript.CanExecute(null, box), EditingCommands.ToggleSuperscript.CanExecute(null, box));
        box.IsReadOnly = true;
        EditingCommands.ToggleSuperscript.Execute(null, box);

        await Assert.That(available).IsEqualTo((true, true));
        await Assert.That(Variants(box)).IsEqualTo("Normal");
    }

    /// <summary>Subscript and superscript text is drawn at two thirds of the size, and subscript text is lowered below the baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptTextIsDrawnSmallerAndSubscriptIsLowered()
    {
        var box = Create(Letters);
        box.FontSize = FontSize;
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.ToggleSuperscript.Execute(null, box);
        var up = Texts(box);
        EditingCommands.ToggleSubscript.Execute(null, box);
        var down = Texts(box);

        await Assert.That(up.Count).IsEqualTo(ThreeParts);
        await Assert.That(Math.Abs(up[1].Text.FontSize - (FontSize * ScriptShare))).IsLessThan(Tolerance);
        await Assert.That(up[1].Origin.Y).IsEqualTo(up[0].Origin.Y);
        await Assert.That(down[1].Origin.Y).IsGreaterThan(down[0].Origin.Y);
        await Assert.That(up[0].Text.FontSize).IsEqualTo(FontSize);
    }

    /// <summary>The font size commands change each run of a selection of mixed sizes by one point and keep the sizes apart.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontSizeStepsChangeEachRunOfAMixedSelection()
    {
        var box = Create(Letters);
        Select(box, 0, Letters.Length);
        box.Selection.ApplyPropertyValue(TextElement.FontSizeProperty, FontSize);
        Select(box, SelectionStart, SelectionLength);
        box.Selection.ApplyPropertyValue(TextElement.FontSizeProperty, LargeSize);
        Select(box, 0, Letters.Length);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        var increased = Sizes(box);
        EditingCommands.DecreaseFontSize.Execute(null, box);
        EditingCommands.DecreaseFontSize.Execute(null, box);
        var decreased = Sizes(box);

        await Assert.That(increased).IsEqualTo($"{FontSize + OnePoint},{LargeSize + OnePoint},{FontSize + OnePoint}");
        await Assert.That(decreased).IsEqualTo($"{FontSize - OnePoint},{LargeSize - OnePoint},{FontSize - OnePoint}");
    }

    /// <summary>The font size steps stop at one point at the least and at the largest size that the commands set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontSizeStepsStopAtTheLimits()
    {
        var box = Create(Letters);
        Select(box, 0, Letters.Length);
        box.Selection.ApplyPropertyValue(TextElement.FontSizeProperty, MaxSize - HalfPoint);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        var largest = Sizes(box);
        box.Selection.ApplyPropertyValue(TextElement.FontSizeProperty, OnePoint + HalfPoint);
        EditingCommands.DecreaseFontSize.Execute(null, box);
        EditingCommands.DecreaseFontSize.Execute(null, box);
        var smallest = Sizes(box);

        await Assert.That(largest).IsEqualTo($"{MaxSize}");
        await Assert.That(smallest).IsEqualTo($"{OnePoint}");
    }

    /// <summary>The font size steps of a collapsed selection change the size of the typing that follows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontSizeStepsOfACaretChangeTheTypingSize()
    {
        var box = Create(Letters);
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentStart);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        var size = box.Selection.GetPropertyValue(TextElement.FontSizeProperty);

        await Assert.That(size).IsEqualTo(box.FontSize + OnePoint);
    }

    /// <summary>Explicit run formatting and subsequent typing steps take precedence over the editor size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretStepsPreserveRunAndPendingTypingSizes()
    {
        var run = new Run(Letters) { FontSize = FontSize };
        var box = new RichTextBox(new FlowDocument(new Paragraph(run))) { FontSize = LargeSize };
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentStart);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        await Assert.That(box.Selection.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(FontSize + OnePoint + OnePoint);
        await Assert.That(run.FontSize).IsEqualTo(FontSize);
    }

    /// <summary>A font size change is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontSizeChangeIsOneUndoUnit()
    {
        var box = Create(Letters);
        box.ClearUndo();
        Select(box, 0, Letters.Length);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        var changed = Sizes(box);
        _ = box.Undo();

        await Assert.That(changed).IsNotEqualTo(Sizes(box));
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>The line break command ends the line inside the paragraph, and the paragraph break splits the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreakStaysInTheParagraphAndParagraphBreakSplitsIt()
    {
        var box = Create(Letters);
        Caret(box, SplitOffset);
        EditingCommands.EnterLineBreak.Execute(null, box);
        var afterLineBreak = Structure(box);
        EditingCommands.EnterParagraphBreak.Execute(null, box);

        await Assert.That(afterLineBreak).IsEqualTo("p(ab|br|cdef)");
        await Assert.That(Structure(box)).IsEqualTo("p(ab|br),p(cdef)");
    }

    /// <summary>Shift+Enter enters a line break and Enter enters a paragraph break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftEnterEntersALineBreak()
    {
        var box = Create(Letters);
        Caret(box, 1);
        box.RaiseEvent(new KeyEventArgs(Key.Enter, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        var afterShiftEnter = Structure(box);
        box.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent });

        await Assert.That(afterShiftEnter).IsEqualTo("p(a|br|bcdef)");
        await Assert.That(Structure(box)).IsEqualTo("p(a|br),p(bcdef)");
    }

    /// <summary>A line break replaces the selection and is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreakReplacesTheSelectionAsOneUndoUnit()
    {
        var box = Create(Letters);
        box.ClearUndo();
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.EnterLineBreak.Execute(null, box);
        var replaced = Structure(box);
        _ = box.Undo();

        await Assert.That(replaced).IsEqualTo("p(a|br|ef)");
        await Assert.That(Structure(box)).IsEqualTo("p(abcdef)");
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>Selected text is drawn in the selection text brush once the brush is set, and in its own brush before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTextIsDrawnWithTheSelectionTextBrush()
    {
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        _ = box.Focus();
        var before = Parts(box);
        box.SelectionTextBrush = Brushes.Red;
        var after = Parts(box);

        await Assert.That(before).IsEqualTo("abcdef:plain");
        await Assert.That(after).IsEqualTo("a:plain,bcd:selected,ef:plain");
    }

    /// <summary>The selection text brush is not used without an active selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionTextBrushNeedsAVisibleSelection()
    {
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        box.SelectionTextBrush = Brushes.Red;

        await Assert.That(Parts(box)).IsEqualTo("abcdef:plain");
    }

    /// <summary>Creates a laid out rich text box with one paragraph.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox Create(string text)
    {
        var box = new RichTextBox(new FlowDocument(new Paragraph(new Run(text))));
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Selects letters by their offsets in the first paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="start">The first offset.</param>
    /// <param name="length">The number of letters.</param>
    private static void Select(RichTextBox box, int start, int length)
    {
        var begin = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var first = Advance(begin, start);
        box.Selection.Select(first, Advance(first, length));
    }

    /// <summary>Moves a position by letters.</summary>
    /// <param name="position">The position.</param>
    /// <param name="letters">The number of letters.</param>
    /// <returns>The moved position.</returns>
    private static TextPointer Advance(TextPointer position, int letters)
    {
        for (var index = 0; index < letters; index++)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        return position;
    }

    /// <summary>Puts the caret at an offset of the first paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="offset">The offset.</param>
    private static void Caret(RichTextBox box, int offset) => Select(box, offset, 0);

    /// <summary>Lists the font variants of the runs of the first paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The variants, separated by commas.</returns>
    private static string Variants(RichTextBox box)
    {
        var values = new List<string>();
        foreach (var inline in ((Paragraph)box.Document.Blocks[0]).Inlines)
        {
            values.Add(Typography.GetVariants(inline).ToString());
        }

        return string.Join(',', values);
    }

    /// <summary>Lists the font sizes of the runs of the first paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The sizes, separated by commas.</returns>
    private static string Sizes(RichTextBox box)
    {
        var values = new List<string>();
        foreach (var inline in ((Paragraph)box.Document.Blocks[0]).Inlines)
        {
            values.Add(((double)inline.GetValue(TextElement.FontSizeProperty)!).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return string.Join(',', values);
    }

    /// <summary>Describes the blocks of the document, with runs and line breaks of each paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The paragraphs as p(...), with br for a line break.</returns>
    private static string Structure(RichTextBox box)
    {
        var paragraphs = new List<string>();
        foreach (var block in box.Document.Blocks)
        {
            var parts = new List<string>();
            foreach (var inline in ((Paragraph)block).Inlines)
            {
                parts.Add(inline is Run run ? run.Text : "br");
            }

            paragraphs.Add($"p({string.Join('|', parts)})");
        }

        return string.Join(',', paragraphs);
    }

    /// <summary>Records the text that the rich text box draws.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The text commands in drawing order.</returns>
    private static List<FormattedTextDrawCommand> Texts(RichTextBox box)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(box, drawing);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                commands.Add(text);
            }
        }

        return commands;
    }

    /// <summary>Describes the drawn text and whether each part is drawn in the selection text brush.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The parts as text:selected or text:plain.</returns>
    private static string Parts(RichTextBox box)
    {
        var parts = new List<string>();
        foreach (var command in Texts(box))
        {
            parts.Add($"{command.Text.Text}:{(ReferenceEquals(command.Text.Foreground, Brushes.Red) ? "selected" : "plain")}");
        }

        return string.Join(',', parts);
    }
}
