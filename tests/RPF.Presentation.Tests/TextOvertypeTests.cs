// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the overtype mode that the Insert key switches in a text box and a rich text box.</summary>
[NotInParallel]
public sealed class TextOvertypeTests
{
    /// <summary>A text of four letters.</summary>
    private const string Letters = "abcd";

    /// <summary>Two lines of two letters.</summary>
    private const string TwoLines = "ab\r\ncd";

    /// <summary>The offset after the first letter.</summary>
    private const int AfterFirst = 1;

    /// <summary>The offset after the second letter, which is the end of the first line of two lines.</summary>
    private const int AfterSecond = 2;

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

    /// <summary>The Insert key switches overtype mode: typed letters replace the letters after the caret until it is switched off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertKeySwitchesOvertypeInATextBox()
    {
        var box = new TextBox { Text = Letters };
        box.Select(AfterFirst, 0);
        Press(box, Key.Insert);
        Type(box, "X");
        var overtyped = Describe(box);
        Press(box, Key.Insert);
        Type(box, "Y");

        await Assert.That(overtyped).IsEqualTo("aX|cd");
        await Assert.That(Describe(box)).IsEqualTo("aXY|cd");
    }

    /// <summary>Overtype does not eat a line break, and appends at the end of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OvertypeStopsAtALineEndAndAppendsAtTheEnd()
    {
        var box = new TextBox { Text = TwoLines, AcceptsReturn = true };
        box.Select(AfterSecond, 0);
        EditingCommands.ToggleInsert.Execute(null, box);
        Type(box, "X");
        var atLineEnd = Describe(box);
        box.Select(box.Text.Length, 0);
        Type(box, "Y");

        await Assert.That(atLineEnd).IsEqualTo("abX|\r\ncd");
        await Assert.That(Describe(box)).IsEqualTo("abX\r\ncdY|");
    }

    /// <summary>Overtype replaces a whole text element, such as a surrogate pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OvertypeReplacesAWholeTextElement()
    {
        var box = new TextBox { Text = "a\U0001F600b" };
        box.Select(AfterFirst, 0);
        EditingCommands.ToggleInsert.Execute(null, box);
        Type(box, "X");

        await Assert.That(Describe(box)).IsEqualTo("aX|b");
    }

    /// <summary>A selection is replaced as in insert mode, and the tab key still inserts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OvertypeKeepsSelectionAndTabBehaviour()
    {
        var box = new TextBox { Text = Letters, AcceptsTab = true };
        box.Select(AfterFirst, AfterSecond);
        EditingCommands.ToggleInsert.Execute(null, box);
        Type(box, "X");
        var selection = Describe(box);
        Press(box, Key.Tab);

        await Assert.That(selection).IsEqualTo("aX|d");
        await Assert.That(Describe(box)).IsEqualTo("aX\t|d");
    }

    /// <summary>The insert command is available in the text boxes, does nothing in a read-only one and is not available in a password box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertCommandAvailability()
    {
        var text = new TextBox { Text = Letters, IsReadOnly = true };
        text.Select(AfterFirst, 0);
        EditingCommands.ToggleInsert.Execute(null, text);
        text.IsReadOnly = false;
        Type(text, "X");
        var rich = new RichTextBox();
        var password = new PasswordBox();

        await Assert.That(Describe(text)).IsEqualTo("aX|bcd");
        await Assert.That(EditingCommands.ToggleInsert.CanExecute(null, text)).IsTrue();
        await Assert.That(EditingCommands.ToggleInsert.CanExecute(null, rich)).IsTrue();
        await Assert.That(EditingCommands.ToggleInsert.CanExecute(null, password)).IsFalse();
    }

    /// <summary>A rich text box overtypes inside a paragraph and inserts at the end of a paragraph and before a line break element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxOvertypesInsideAParagraphOnly()
    {
        var document = new FlowDocument(new Paragraph(new Run("abcd")));
        document.Blocks.Add(new Paragraph(new Run("ef")));
        var box = new RichTextBox(document);
        var start = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var afterFirst = start.GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(afterFirst, afterFirst);
        Press(box, Key.Insert);
        Type(box, "X");
        var inside = Describe(box);
        var end = ((Paragraph)box.Document.Blocks[0]).ContentEnd;
        box.Selection.Select(end, end);
        Type(box, "Y");

        await Assert.That(inside).IsEqualTo("aX|cd\r\nef");
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.TrimEnd('\r', '\n')).IsEqualTo("aXcdY\r\nef");
    }

    /// <summary>Types text as the keyboard does.</summary>
    /// <param name="target">The control.</param>
    /// <param name="text">The text.</param>
    private static void Type(UIElement target, string text) =>
        target.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="target">The control.</param>
    /// <param name="key">The key.</param>
    private static void Press(UIElement target, Key key) =>
        target.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Describes the text of a text box with its caret or selection marked.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The text with a bar at the caret, or brackets around the selection.</returns>
    private static string Describe(TextBox box) => box.SelectionLength == 0
        ? box.Text.Insert(box.SelectionStart, "|")
        : box.Text.Insert(box.SelectionStart + box.SelectionLength, "]").Insert(box.SelectionStart, "[");

    /// <summary>Describes the text of a rich text box with its caret marked.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The text with a bar at the caret.</returns>
    private static string Describe(RichTextBox box)
    {
        var text = new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.TrimEnd('\r', '\n');
        var start = new TextRange(box.Document.ContentStart, box.Selection.Start).Text.Length;
        return text.Insert(start, "|");
    }
}
