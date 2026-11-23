// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the editing commands of the text controls run the editing operations through <see cref="ICommand"/> and command sources.</summary>
[NotInParallel]
public sealed class TextEditingCommandTests
{
    /// <summary>A text of three words, two of them apart by two spaces.</summary>
    private const string Words = "one two  three";

    /// <summary>A text of three paragraphs.</summary>
    private const string Paragraphs = "ab\r\ncd\r\nef";

    /// <summary>The words with the caret at their end.</summary>
    private const string AtEnd = "one two  three|";

    /// <summary>The words with the caret at their start.</summary>
    private const string AtStart = "|one two  three";

    /// <summary>The words with the caret before the second word.</summary>
    private const string AtSecondWord = "one |two  three";

    /// <summary>The offset of the second word of the words text.</summary>
    private const int SecondWord = 4;

    /// <summary>The password of the password box tests.</summary>
    private const string PasswordText = "ab cd";

    /// <summary>The size change of one font size step.</summary>
    private const double OnePoint = 0.75;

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

    /// <summary>Moving by character, word, line edge and document runs through the commands of a text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxMovesByCharacterWordLineEdgeAndDocument()
    {
        var box = new TextBox { Text = Words };
        box.Select(0, 0);
        var steps = new List<string>
        {
            Run(box, EditingCommands.MoveRightByCharacter, Describe),
            Run(box, EditingCommands.MoveRightByWord, Describe),
            Run(box, EditingCommands.MoveRightByWord, Describe),
            Run(box, EditingCommands.MoveLeftByWord, Describe),
            Run(box, EditingCommands.MoveLeftByCharacter, Describe),
            Run(box, EditingCommands.MoveToLineEnd, Describe),
            Run(box, EditingCommands.MoveToLineStart, Describe),
            Run(box, EditingCommands.MoveToDocumentEnd, Describe),
            Run(box, EditingCommands.MoveToDocumentStart, Describe),
        };

        await Assert.That(string.Join(';', steps)).IsEqualTo(
            string.Join(';', "o|ne two  three", AtSecondWord, "one two  |three", AtSecondWord, "one| two  three", AtEnd, AtStart, AtEnd, AtStart));
    }

    /// <summary>The selection commands extend the selection by the same units and a movement without extension collapses it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxSelectionCommandsExtendAndMovementsCollapse()
    {
        var box = new TextBox { Text = Words };
        box.Select(0, 0);
        var steps = new List<string>
        {
            Run(box, EditingCommands.SelectRightByCharacter, Describe),
            Run(box, EditingCommands.SelectRightByWord, Describe),
            Run(box, EditingCommands.SelectToLineEnd, Describe),
            Run(box, EditingCommands.MoveRightByCharacter, Describe),
            Run(box, EditingCommands.SelectLeftByWord, Describe),
            Run(box, EditingCommands.SelectToDocumentStart, Describe),
            Run(box, EditingCommands.MoveLeftByCharacter, Describe),
        };

        await Assert.That(string.Join(';', steps)).IsEqualTo("[o]ne two  three;[one ]two  three;[one two  three];one two  three|;one two  [three];[one two  three];|one two  three");
    }

    /// <summary>The line, paragraph and page commands move through the lines of a multi-line text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxMovesByLineParagraphAndPage()
    {
        var box = new TextBox { Text = Paragraphs, AcceptsReturn = true };
        box.Select(1, 0);
        var steps = new List<string>
        {
            Run(box, EditingCommands.MoveDownByLine, Describe),
            Run(box, EditingCommands.MoveUpByLine, Describe),
            Run(box, EditingCommands.MoveDownByParagraph, Describe),
            Run(box, EditingCommands.MoveDownByParagraph, Describe),
            Run(box, EditingCommands.MoveDownByParagraph, Describe),
            Run(box, EditingCommands.MoveUpByParagraph, Describe),
            Run(box, EditingCommands.MoveUpByParagraph, Describe),
            Run(box, EditingCommands.MoveUpByParagraph, Describe),
            Run(box, EditingCommands.MoveDownByPage, Describe),
            Run(box, EditingCommands.MoveUpByPage, Describe),
        };

        await Assert.That(string.Join(';', steps)).IsEqualTo(
            "ab\r\nc|d\r\nef;a|b\r\ncd\r\nef;ab\r\n|cd\r\nef;ab\r\ncd\r\n|ef;ab\r\ncd\r\nef|;ab\r\ncd\r\n|ef;ab\r\n|cd\r\nef;|ab\r\ncd\r\nef;ab\r\n|cd\r\nef;|ab\r\ncd\r\nef");
    }

    /// <summary>The delete commands remove a character, a word, or the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxDeleteCommandsRemoveCharactersWordsAndSelection()
    {
        var box = new TextBox { Text = Words };
        box.Select(SecondWord, 0);
        var steps = new List<string>
        {
            Run(box, EditingCommands.DeleteNextWord, Describe),
            Run(box, EditingCommands.DeletePreviousWord, Describe),
            Run(box, EditingCommands.Delete, Describe),
            Run(box, EditingCommands.Backspace, Describe),
        };
        box.Select(0, 1);
        steps.Add(Run(box, EditingCommands.Delete, Describe));

        await Assert.That(string.Join(';', steps)).IsEqualTo("one |three;|three;|hree;|hree;|ree");
    }

    /// <summary>Line breaks and tabs are entered when the control accepts them, and otherwise the commands are disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxEntersBreaksAndTabsOnlyWhenAccepted()
    {
        var box = new TextBox { Text = "ab" };
        box.Select(1, 0);
        var before = (EditingCommands.EnterParagraphBreak.CanExecute(null, box), EditingCommands.EnterLineBreak.CanExecute(null, box), EditingCommands.TabForward.CanExecute(null, box));
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        var after = (EditingCommands.EnterParagraphBreak.CanExecute(null, box), EditingCommands.EnterLineBreak.CanExecute(null, box), EditingCommands.TabForward.CanExecute(null, box));
        EditingCommands.EnterParagraphBreak.Execute(null, box);
        EditingCommands.TabForward.Execute(null, box);
        EditingCommands.TabBackward.Execute(null, box);

        await Assert.That(before).IsEqualTo((false, false, false));
        await Assert.That(after).IsEqualTo((true, true, true));
        await Assert.That(box.Text).IsEqualTo("a\r\n\t\tb");
    }

    /// <summary>Undo, redo and select all run as application commands on a text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxUndoRedoAndSelectAllRunAsCommands()
    {
        var box = new TextBox();
        box.RaiseEvent(new TextCompositionEventArgs("abc") { RoutedEvent = UIElement.TextInputEvent });
        var typed = box.Text;
        ApplicationCommands.Undo.Execute(null, box);
        var undone = box.Text;
        ApplicationCommands.Redo.Execute(null, box);
        var redone = box.Text;
        ApplicationCommands.SelectAll.Execute(null, box);

        await Assert.That(typed).IsEqualTo("abc");
        await Assert.That(undone).IsEqualTo(string.Empty);
        await Assert.That(redone).IsEqualTo("abc");
        await Assert.That(Describe(box)).IsEqualTo("[abc]");
    }

    /// <summary>A key press runs the command that the key is the gesture of.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyPressesRunTheCommandsOfTheirGestures()
    {
        var box = new TextBox { Text = Words };
        box.Select(0, 0);
        Press(box, Key.Right, ModifierKeys.Control);
        var word = Describe(box);
        Press(box, Key.End, ModifierKeys.Shift);
        var selected = Describe(box);
        Press(box, Key.Delete, ModifierKeys.Shift);
        var cut = (Describe(box), Clipboard.GetText());
        Press(box, Key.Insert, ModifierKeys.Shift);
        var pasted = Describe(box);

        await Assert.That(word).IsEqualTo(AtSecondWord);
        await Assert.That(selected).IsEqualTo("one [two  three]");
        await Assert.That(cut).IsEqualTo(("one |", "two  three"));
        await Assert.That(pasted).IsEqualTo(AtEnd);
    }

    /// <summary>A button and a menu item bound with a command target run the commands on the text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonAndMenuItemRunCommandsOnTheirTarget()
    {
        var box = new TextBox { Text = Words };
        box.Select(0, 0);
        var select = new ClickButton { Command = ApplicationCommands.SelectAll, CommandTarget = box };
        var home = new ClickMenuItem { Command = EditingCommands.MoveToLineStart, CommandTarget = box };
        var end = new ClickMenuItem { Command = EditingCommands.SelectToLineEnd, CommandTarget = box };
        var enabled = (select.IsEnabled, home.IsEnabled, end.IsEnabled);
        end.PerformClick();
        var extended = Describe(box);
        home.PerformClick();
        var moved = Describe(box);
        select.PerformClick();

        await Assert.That(enabled).IsEqualTo((true, true, true));
        await Assert.That(extended).IsEqualTo("[one two  three]");
        await Assert.That(moved).IsEqualTo(AtStart);
        await Assert.That(Describe(box)).IsEqualTo("[one two  three]");
    }

    /// <summary>A rich text box moves, selects and deletes through the same commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxMovesSelectsAndDeletesThroughCommands()
    {
        var box = new RichTextBox();
        box.AppendText(Words);
        box.CaretPosition = box.Document.ContentStart;
        var steps = new List<string>
        {
            Run(box, EditingCommands.MoveRightByWord, Describe),
            Run(box, EditingCommands.SelectRightByWord, Describe),
            Run(box, EditingCommands.MoveToDocumentEnd, Describe),
            Run(box, EditingCommands.DeletePreviousWord, Describe),
            Run(box, EditingCommands.Backspace, Describe),
        };

        await Assert.That(string.Join(';', steps)).IsEqualTo("one |two  three;one [two  ]three;one two  three|;one two  |;one two |");
    }

    /// <summary>A rich text box formats the selection through the formatting commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxFormatsTheSelectionThroughCommands()
    {
        var box = new RichTextBox();
        box.AppendText("format");
        box.SelectAll();
        var size = (double)box.Selection.GetPropertyValue(TextElement.FontSizeProperty)!;
        EditingCommands.ToggleBold.Execute(null, box);
        EditingCommands.ToggleItalic.Execute(null, box);
        EditingCommands.ToggleUnderline.Execute(null, box);
        EditingCommands.IncreaseFontSize.Execute(null, box);
        EditingCommands.AlignCenter.Execute(null, box);
        var weight = box.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        var style = box.Selection.GetPropertyValue(TextElement.FontStyleProperty);
        var decorations = (TextDecorationCollection)box.Selection.GetPropertyValue(Inline.TextDecorationsProperty)!;
        var increased = (double)box.Selection.GetPropertyValue(TextElement.FontSizeProperty)!;
        EditingCommands.DecreaseFontSize.Execute(null, box);
        var restored = (double)box.Selection.GetPropertyValue(TextElement.FontSizeProperty)!;
        var alignment = ((Paragraph)box.Document.Blocks.FirstBlock).TextAlignment;
        EditingCommands.ToggleBold.Execute(null, box);

        await Assert.That(weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(style).IsEqualTo(FontStyles.Italic);
        await Assert.That(decorations.Count).IsEqualTo(1);
        await Assert.That(increased).IsEqualTo(size + OnePoint);
        await Assert.That(restored).IsEqualTo(size);
        await Assert.That(alignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(box.Selection.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>The formatting commands of a rich text box are not available in a plain text box, and a read-only rich text box keeps its formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingCommandsNeedAnEditableRichTextBox()
    {
        var plain = new TextBox { Text = "plain" };
        var rich = new RichTextBox();
        rich.AppendText("rich");
        rich.SelectAll();
        rich.IsReadOnly = true;
        EditingCommands.ToggleBold.Execute(null, rich);

        await Assert.That(EditingCommands.ToggleBold.CanExecute(null, plain)).IsFalse();
        await Assert.That(EditingCommands.AlignCenter.CanExecute(null, plain)).IsFalse();
        await Assert.That(EditingCommands.ToggleBold.CanExecute(null, rich)).IsTrue();
        await Assert.That(rich.Selection.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>The list, indentation and script commands that the rich text box does not carry out are disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnavailableRichCommandsAreDisabled()
    {
        var rich = new RichTextBox();
        var enabled = new List<string>();
        foreach (var command in new[]
        {
            EditingCommands.ToggleBullets,
            EditingCommands.ToggleNumbering,
            EditingCommands.IncreaseIndentation,
            EditingCommands.DecreaseIndentation,
            EditingCommands.ToggleSubscript,
            EditingCommands.ToggleSuperscript,
        })
        {
            if (command.CanExecute(null, rich))
            {
                enabled.Add(command.Name);
            }
        }

        await Assert.That(string.Join(',', enabled)).IsEqualTo(string.Empty);
    }

    /// <summary>A password box selects, moves, deletes and pastes through the commands, and moves a word to the end because its text has no words.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordBoxRunsCaretAndDeleteCommands()
    {
        Clipboard.SetText("v");
        var box = new PasswordBox { Password = PasswordText };
        EditingCommands.MoveToLineStart.Execute(null, box);
        EditingCommands.MoveRightByCharacter.Execute(null, box);
        var oneRight = Marked(box, PasswordText);
        EditingCommands.MoveToLineStart.Execute(null, box);
        EditingCommands.MoveRightByWord.Execute(null, box);
        var word = Marked(box, PasswordText);
        EditingCommands.MoveToLineStart.Execute(null, box);
        EditingCommands.SelectRightByCharacter.Execute(null, box);
        EditingCommands.Delete.Execute(null, box);
        var deleted = box.Password;
        ApplicationCommands.SelectAll.Execute(null, box);
        ApplicationCommands.Paste.Execute(null, box);

        await Assert.That(oneRight).IsEqualTo("a|b cd");
        await Assert.That(word).IsEqualTo("ab cd|");
        await Assert.That(deleted).IsEqualTo("b cd");
        await Assert.That(box.Password).IsEqualTo("v");
    }

    /// <summary>A password box does not enter line breaks or tabs and offers no copy or cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordBoxDisablesBreaksTabsCopyAndCut()
    {
        var box = new PasswordBox { Password = "secret" };
        ApplicationCommands.SelectAll.Execute(null, box);
        var states = (
            EditingCommands.EnterParagraphBreak.CanExecute(null, box),
            EditingCommands.TabForward.CanExecute(null, box),
            ApplicationCommands.Copy.CanExecute(null, box),
            ApplicationCommands.Cut.CanExecute(null, box),
            ApplicationCommands.SelectAll.CanExecute(null, box),
            EditingCommands.Backspace.CanExecute(null, box));

        await Assert.That(states).IsEqualTo((false, false, false, false, true, true));
    }

    /// <summary>Executes a command on a target and describes the result.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="target">The target.</param>
    /// <param name="command">The command.</param>
    /// <param name="describe">Describes the target.</param>
    /// <returns>The description after the command.</returns>
    private static string Run<T>(T target, RoutedCommand command, Func<T, string> describe)
        where T : IInputElement
    {
        command.Execute(null, target);
        return describe(target);
    }

    /// <summary>Describes the text of a text box with its caret or selection marked.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The text with a bar at the caret, or brackets around the selection.</returns>
    private static string Describe(TextBox box) => box.SelectionLength == 0
        ? box.Text.Insert(box.SelectionStart, "|")
        : box.Text.Insert(box.SelectionStart + box.SelectionLength, "]").Insert(box.SelectionStart, "[");

    /// <summary>Describes the text of a rich text box with its caret or selection marked.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The text with a bar at the caret, or brackets around the selection.</returns>
    private static string Describe(RichTextBox box)
    {
        var text = new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.TrimEnd('\r', '\n');
        var start = new TextRange(box.Document.ContentStart, box.Selection.Start).Text.Length;
        var length = box.Selection.Text.Length;
        return length == 0 ? text.Insert(start, "|") : text.Insert(start + length, "]").Insert(start, "[");
    }

    /// <summary>Marks the caret of a password box by typing a bar, and restores the password.</summary>
    /// <param name="box">The password box.</param>
    /// <param name="restored">The password to restore.</param>
    /// <returns>The password with a bar at the caret.</returns>
    private static string Marked(PasswordBox box, string restored)
    {
        box.RaiseEvent(new TextCompositionEventArgs("|") { RoutedEvent = UIElement.TextInputEvent });
        var marked = box.Password;
        box.Password = restored;
        return marked;
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(TextBox box, Key key, ModifierKeys modifiers) =>
        box.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>A button that a test can click.</summary>
    private sealed class ClickButton : Button
    {
        /// <summary>Raises the click of the button.</summary>
        internal void PerformClick() => OnClick();
    }

    /// <summary>A menu item that a test can click.</summary>
    private sealed class ClickMenuItem : MenuItem
    {
        /// <summary>Raises the click of the menu item.</summary>
        internal void PerformClick() => OnClick();
    }
}
