// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies when the editing commands of the text controls can execute, and that command sources follow the state of the control.</summary>
[NotInParallel]
public sealed class TextEditingCanExecuteTests
{
    /// <summary>The time that a scenario on its own thread may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 30;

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

    /// <summary>Caret movement is unavailable in a read-only text box unless its caret is shown, while selecting stays available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxMovesOnlyWithAVisibleCaret()
    {
        var box = new TextBox { Text = "abc", IsReadOnly = true };
        var hidden = (
            EditingCommands.MoveRightByCharacter.CanExecute(null, box),
            EditingCommands.MoveToDocumentEnd.CanExecute(null, box),
            EditingCommands.SelectRightByCharacter.CanExecute(null, box),
            ApplicationCommands.SelectAll.CanExecute(null, box));
        box.IsReadOnlyCaretVisible = true;
        var visible = (EditingCommands.MoveRightByCharacter.CanExecute(null, box), EditingCommands.MoveToDocumentEnd.CanExecute(null, box));

        await Assert.That(hidden).IsEqualTo((false, false, true, true));
        await Assert.That(visible).IsEqualTo((true, true));
    }

    /// <summary>The arrow keys of a read-only text box move the caret only when the caret is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxKeysMoveOnlyWithAVisibleCaret()
    {
        var box = new TextBox { Text = "abc", IsReadOnly = true };
        box.Select(0, 0);
        _ = Press(box, Key.Right);
        var hidden = box.CaretIndex;
        box.IsReadOnlyCaretVisible = true;
        _ = Press(box, Key.Right);

        await Assert.That(hidden).IsEqualTo(0);
        await Assert.That(box.CaretIndex).IsEqualTo(1);
    }

    /// <summary>A disabled text control runs none of the editing commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledControlsDisableTheEditingCommands()
    {
        var box = new TextBox { Text = "abc", IsEnabled = false };
        var rich = new RichTextBox { IsEnabled = false };
        var password = new PasswordBox { Password = "abc", IsEnabled = false };
        var states = (
            ApplicationCommands.SelectAll.CanExecute(null, box),
            EditingCommands.MoveRightByCharacter.CanExecute(null, box),
            EditingCommands.SelectRightByWord.CanExecute(null, rich),
            ApplicationCommands.SelectAll.CanExecute(null, password),
            ApplicationCommands.Paste.CanExecute(null, password));

        await Assert.That(states).IsEqualTo((false, false, false, false, false));
    }

    /// <summary>Delete and backspace stay available in a read-only text box as in WPF, and change nothing there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteCommandsAreAvailableButInertInAReadOnlyTextBox()
    {
        var box = new TextBox { Text = "abc", IsReadOnly = true };
        box.SelectAll();
        var available = (EditingCommands.Delete.CanExecute(null, box), EditingCommands.Backspace.CanExecute(null, box), EditingCommands.DeleteNextWord.CanExecute(null, box));
        EditingCommands.Delete.Execute(null, box);
        EditingCommands.Backspace.Execute(null, box);
        EditingCommands.DeletePreviousWord.Execute(null, box);

        await Assert.That(available).IsEqualTo((true, true, true));
        await Assert.That(box.Text).IsEqualTo("abc");
    }

    /// <summary>Undo and redo are available while the undo stack has something and undo is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoAndRedoFollowTheUndoStack()
    {
        var box = new TextBox();
        var empty = (ApplicationCommands.Undo.CanExecute(null, box), ApplicationCommands.Redo.CanExecute(null, box));
        box.RaiseEvent(new TextCompositionEventArgs("a") { RoutedEvent = UIElement.TextInputEvent });
        var typed = (ApplicationCommands.Undo.CanExecute(null, box), ApplicationCommands.Redo.CanExecute(null, box));
        ApplicationCommands.Undo.Execute(null, box);
        var undone = (ApplicationCommands.Undo.CanExecute(null, box), ApplicationCommands.Redo.CanExecute(null, box));
        ApplicationCommands.Redo.Execute(null, box);
        box.IsUndoEnabled = false;
        var disabled = (ApplicationCommands.Undo.CanExecute(null, box), ApplicationCommands.Redo.CanExecute(null, box));

        await Assert.That(empty).IsEqualTo((false, false));
        await Assert.That(typed).IsEqualTo((true, false));
        await Assert.That(undone).IsEqualTo((false, true));
        await Assert.That(disabled).IsEqualTo((false, false));
    }

    /// <summary>Undo is available in a rich text box after an edit and gone after the history is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxUndoFollowsItsHistory()
    {
        var box = new RichTextBox();
        box.AppendText("a");
        var edited = ApplicationCommands.Undo.CanExecute(null, box);
        box.ClearUndo();

        await Assert.That(edited).IsTrue();
        await Assert.That(ApplicationCommands.Undo.CanExecute(null, box)).IsFalse();
    }

    /// <summary>The return and tab keys go on to other handlers when the control does not accept them, and are consumed when it does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReturnAndTabKeysAreConsumedOnlyWhenAccepted()
    {
        var box = new TextBox { Text = "a" };
        var rejected = (Press(box, Key.Return), Press(box, Key.Tab), Press(box, Key.Tab, ModifierKeys.Shift));
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        var accepted = (Press(box, Key.Return), Press(box, Key.Tab), Press(box, Key.Tab, ModifierKeys.Shift));

        await Assert.That(rejected).IsEqualTo((false, false, false));
        await Assert.That(accepted).IsEqualTo((true, true, true));
    }

    /// <summary>A button bound to a command enables and disables with the undo stack, the selection and the read-only state of its target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommandSourcesFollowTheStateOfTheTarget()
    {
        var result = await OnDispatcherThread(
            static () =>
            {
                var box = new TextBox { Text = "abc" };
                var undo = new Button { Command = ApplicationCommands.Undo, CommandTarget = box };
                var copy = new Button { Command = ApplicationCommands.Copy, CommandTarget = box };
                var move = new Button { Command = EditingCommands.MoveRightByCharacter, CommandTarget = box };
                var initial = (undo.IsEnabled, copy.IsEnabled, move.IsEnabled);
                box.RaiseEvent(new TextCompositionEventArgs("d") { RoutedEvent = UIElement.TextInputEvent });
                box.SelectAll();
                box.IsReadOnly = true;
                box.Dispatcher.Pump();
                var changed = (undo.IsEnabled, copy.IsEnabled, move.IsEnabled);
                box.IsReadOnlyCaretVisible = true;
                box.Dispatcher.Pump();
                var shown = move.IsEnabled;
                undo.Command = null;
                copy.Command = null;
                move.Command = null;
                return (initial, changed, shown);
            });

        await Assert.That(result.initial).IsEqualTo((false, false, true));
        await Assert.That(result.changed).IsEqualTo((true, true, false));
        await Assert.That(result.shown).IsTrue();
    }

    /// <summary>Runs a scenario on a thread of its own, whose dispatcher it can pump.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The result of the scenario.</returns>
    private static async Task<T> OnDispatcherThread<T>(Func<T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(scenario());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>Whether the key was handled.</returns>
    private static bool Press(TextBox box, Key key, ModifierKeys modifiers = ModifierKeys.None)
    {
        var args = new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(args);
        return args.Handled;
    }
}
