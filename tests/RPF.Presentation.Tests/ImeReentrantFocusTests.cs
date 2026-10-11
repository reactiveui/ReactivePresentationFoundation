// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks focus changes made while an IME composition event is being delivered.</summary>
[NotInParallel]
public sealed class ImeReentrantFocusTests
{
    /// <summary>The window extent.</summary>
    private const int WindowSize = 200;

    /// <summary>The editor and button width.</summary>
    private const int ControlWidth = 120;

    /// <summary>The editor and button height.</summary>
    private const int ControlHeight = 30;

    /// <summary>The number of failures reported when both callback and cleanup fail.</summary>
    private const int CombinedFailureCount = 2;

    /// <summary>The replacement text used by the interrupted handler.</summary>
    private const string ChangedText = "changed";

    /// <summary>The recorded native IME forget operation.</summary>
    private const string ForgetCall = "forget";

    /// <summary>The replacement preedit delivered by the update cases.</summary>
    private const string UpdatedPreedit = "nihao";

    /// <summary>The previously installed measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic measurement for the editor.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Focus loss during start or update completes the composition once and clears both the router and native IME.</summary>
    /// <param name="rich">Whether the editor is a rich text box.</param>
    /// <param name="update">Whether focus moves during update instead of start.</param>
    /// <param name="restoreFocus">Whether the handler restores focus before returning.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task FocusChangeDuringCompositionCompletesOnce(bool rich, bool update, bool restoreFocus)
    {
        var result = await PopupTests.OnUiThread(factory => RunScenario(factory, rich, update, restoreFocus));

        await Assert.That(result.initiallyFocused).IsTrue();
        await Assert.That(result.callbacks).IsEqualTo(1);
        await Assert.That(result.movedFocus).IsTrue();
        await Assert.That($"{result.resets},{result.forgets},{result.completions},{result.composing},{result.targetCleared}")
            .IsEqualTo("1,1,1,False,True");
        await Assert.That(result.text).Contains(update ? UpdatedPreedit : "ni");
    }

    /// <summary>Focus loss combined with a handler stopping or failing a step cleans up without discarding its changes.</summary>
    /// <param name="rich">Whether the editor is a rich text box.</param>
    /// <param name="update">Whether the handler runs on update instead of start.</param>
    /// <param name="action">The handler action: handle, change text, or throw.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, "handled")]
    [Arguments(false, true, "handled")]
    [Arguments(true, false, "handled")]
    [Arguments(true, true, "handled")]
    [Arguments(false, false, ChangedText)]
    [Arguments(false, true, ChangedText)]
    [Arguments(true, false, ChangedText)]
    [Arguments(true, true, ChangedText)]
    [Arguments(false, false, "thrown")]
    [Arguments(false, true, "thrown")]
    [Arguments(true, false, "thrown")]
    [Arguments(true, true, "thrown")]
    public async Task FocusLossWithInterruptedStepClearsComposition(bool rich, bool update, string action)
    {
        var result = await PopupTests.OnUiThread(factory => RunInterruptedScenario(factory, rich, update, action));

        await Assert.That(result.initiallyFocused).IsTrue();
        await Assert.That(result.movedFocus).IsTrue();
        await Assert.That(result.callbacks).IsEqualTo(1);
        await Assert.That(result.correctException).IsTrue();
        await Assert.That(result.forgets).IsEqualTo(1);
        await Assert.That(result.composing).IsFalse();
        await Assert.That(result.targetCleared).IsTrue();
        if (action == ChangedText)
        {
            await Assert.That(result.textAfterInterruption).IsEqualTo(ChangedText);
        }

        await Assert.That(result.restarted).IsTrue();
        await Assert.That(result.textAfterRestart).Contains("fresh");
        await Assert.That(result.clearedAfterRestart).IsTrue();
    }

    /// <summary>A failed native reset does not hide the original composition callback failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackAndResetFailuresAreBothReported()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var editor = new TextBox { Width = ControlWidth, Height = ControlHeight };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = editor };
            window.Show();
            var callbackFailure = new InvalidOperationException("composition callback failed");
            var resetFailure = new InvalidOperationException("native reset failed");
            var router = new ImeCompositionRouter(() => throw resetFailure);
            factory.Hosts[^1].Router = router;
            _ = Keyboard.Focus(editor);
            TextCompositionEventHandler handler = (_, _) => throw callbackFailure;
            TextCompositionManager.AddTextInputStartHandler(editor, handler);
            AggregateException? observed = null;
            try
            {
                router.SetPreedit(editor, "ni", -1, null);
            }
            catch (AggregateException failure)
            {
                observed = failure;
            }
            finally
            {
                TextCompositionManager.RemoveTextInputStartHandler(editor, handler);
                _ = Keyboard.Focus(null);
                window.Close();
            }

            return (observed, callbackFailure, resetFailure, router.IsComposing, router.Target);
        });

        await Assert.That(result.observed).IsNotNull();
        await Assert.That(result.observed!.InnerExceptions.Count).IsEqualTo(CombinedFailureCount);
        await Assert.That(result.observed.InnerExceptions[0]).IsSameReferenceAs(result.callbackFailure);
        await Assert.That(result.observed.InnerExceptions[1]).IsSameReferenceAs(result.resetFailure);
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.Target).IsNull();
    }

    /// <summary>Runs an interrupted step and then starts a fresh composition on the same editor.</summary>
    /// <param name="factory">The deterministic window host factory.</param>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <param name="update">Whether the callback runs on update.</param>
    /// <param name="action">The handler action.</param>
    /// <returns>The observed state and text.</returns>
    private static (bool initiallyFocused, bool movedFocus, int callbacks, bool correctException, int forgets, bool composing,
        bool targetCleared, string textAfterInterruption, bool restarted, string textAfterRestart, bool clearedAfterRestart)
        RunInterruptedScenario(PopupTests.TestHostFactory factory, bool rich, bool update, string action)
    {
        Control editor = rich
            ? new RichTextBox { Width = ControlWidth, Height = ControlHeight, Document = new(new Paragraph(new Run("abcd"))) }
            : new TextBox { Width = ControlWidth, Height = ControlHeight, Text = "abcd" };
        var other = new Button { Width = ControlWidth, Height = ControlHeight };
        var panel = new StackPanel();
        _ = panel.Children.Add(editor);
        _ = panel.Children.Add(other);
        var window = new Window { Width = WindowSize, Height = WindowSize, Content = panel };
        window.Show();
        var host = factory.Hosts[^1];
        var router = new ImeCompositionRouter(() => host.TextInputCalls.Add(ForgetCall));
        host.Router = router;
        _ = Keyboard.Focus(editor);
        var initiallyFocused = ReferenceEquals(Keyboard.FocusedElement, editor);
        var (movedFocus, callbacks, correctException) = RunInterruptedStep(editor, other, router, update, action);
        var forgets = 0;
        foreach (var call in host.TextInputCalls)
        {
            forgets += call == ForgetCall ? 1 : 0;
        }

        var composing = router.IsComposing;
        var targetCleared = router.Target is null;
        var textAfterInterruption = GetEditorText(editor);
        _ = Keyboard.Focus(editor);
        router.SetPreedit(editor, "fresh", -1, null);
        var restarted = router.IsComposing && ReferenceEquals(router.Target, editor);
        var textAfterRestart = GetEditorText(editor);
        router.Cancel();
        var clearedAfterRestart = !router.IsComposing && router.Target is null;
        _ = Keyboard.Focus(null);
        window.Close();
        return (initiallyFocused, movedFocus, callbacks, correctException, forgets, composing, targetCleared,
            textAfterInterruption, restarted, textAfterRestart, clearedAfterRestart);
    }

    /// <summary>Runs the interrupted composition step and captures the callback outcome.</summary>
    /// <param name="editor">The editor receiving the composition.</param>
    /// <param name="other">The control that receives focus.</param>
    /// <param name="router">The composition router.</param>
    /// <param name="update">Whether the callback runs on update.</param>
    /// <param name="action">The handler action.</param>
    /// <returns>The focus, callback, and exception observations.</returns>
    private static (bool movedFocus, int callbacks, bool correctException) RunInterruptedStep(
        Control editor,
        Button other,
        ImeCompositionRouter router,
        bool update,
        string action)
    {
        var expectedException = new InvalidOperationException("composition callback failed");
        Exception? caught = null;
        var movedFocus = false;
        var callbacks = 0;
        TextCompositionEventHandler handler = (_, e) =>
        {
            callbacks++;
            _ = Keyboard.Focus(other);
            movedFocus = ReferenceEquals(Keyboard.FocusedElement, other);
            if (action == "handled")
            {
                e.Handled = true;
            }
            else if (action == ChangedText)
            {
                ChangeEditorText(editor);
            }
            else
            {
                throw expectedException;
            }
        };

        if (update)
        {
            TextCompositionManager.AddTextInputUpdateHandler(editor, handler);
        }
        else
        {
            TextCompositionManager.AddTextInputStartHandler(editor, handler);
        }

        try
        {
            router.SetPreedit(editor, "ni", -1, null);
            if (update)
            {
                router.SetPreedit(editor, UpdatedPreedit, -1, null);
            }
        }
        catch (Exception failure)
        {
            caught = failure;
        }

        if (update)
        {
            TextCompositionManager.RemoveTextInputUpdateHandler(editor, handler);
        }
        else
        {
            TextCompositionManager.RemoveTextInputStartHandler(editor, handler);
        }

        return (movedFocus, callbacks, action == "thrown" ? ReferenceEquals(caught, expectedException) : caught is null);
    }

    /// <summary>Changes either kind of editor to the same replacement text.</summary>
    /// <param name="editor">The editor to change.</param>
    private static void ChangeEditorText(Control editor)
    {
        if (editor is TextBox box)
        {
            box.Text = ChangedText;
        }
        else
        {
            var document = ((RichTextBox)editor).Document;
            document.Blocks.Clear();
            document.Blocks.Add(new Paragraph(new Run(ChangedText)));
        }
    }

    /// <summary>Gets the editor text without the trailing rich document paragraph break.</summary>
    /// <param name="editor">The editor to read.</param>
    /// <returns>The plain text.</returns>
    private static string GetEditorText(Control editor)
    {
        if (editor is TextBox box)
        {
            return box.Text;
        }

        var document = ((RichTextBox)editor).Document;
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        const string paragraphBreak = "\r\n";
        return text.EndsWith(paragraphBreak, StringComparison.Ordinal) ? text[..^paragraphBreak.Length] : text;
    }

    /// <summary>Runs a focus change from a composition callback on the UI thread.</summary>
    /// <param name="factory">The deterministic window host factory.</param>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <param name="update">Whether to move focus during update.</param>
    /// <param name="restoreFocus">Whether to restore focus before the handler returns.</param>
    /// <returns>The observed focus and composition state.</returns>
    private static (bool initiallyFocused, int callbacks, bool movedFocus, int completions, int resets, int forgets, bool composing, bool targetCleared, string text)
        RunScenario(PopupTests.TestHostFactory factory, bool rich, bool update, bool restoreFocus)
    {
        var run = new Run("abcd");
        Control editor = rich
            ? new RichTextBox { Width = ControlWidth, Height = ControlHeight, Document = new(new Paragraph(run)) }
            : new TextBox { Width = ControlWidth, Height = ControlHeight, Text = "abcd" };
        var other = new Button { Width = ControlWidth, Height = ControlHeight };
        var panel = new StackPanel();
        _ = panel.Children.Add(editor);
        _ = panel.Children.Add(other);
        var window = new Window { Width = WindowSize, Height = WindowSize, Content = panel };
        window.Show();
        var host = factory.Hosts[^1];
        var router = new ImeCompositionRouter(() => host.TextInputCalls.Add(ForgetCall));
        host.Router = router;
        _ = Keyboard.Focus(editor);
        var initiallyFocused = ReferenceEquals(Keyboard.FocusedElement, editor);
        var callbacks = 0;
        var movedFocus = false;
        var completions = 0;
        TextCompositionEventHandler moveFocus = (_, _) =>
        {
            callbacks++;
            _ = Keyboard.Focus(other);
            movedFocus = ReferenceEquals(Keyboard.FocusedElement, other);
            if (restoreFocus)
            {
                _ = Keyboard.Focus(editor);
            }
        };
        TextCompositionEventHandler complete = (_, _) => completions++;
        editor.AddHandler(UIElement.TextInputEvent, complete, true);
        if (update)
        {
            TextCompositionManager.AddTextInputUpdateHandler(editor, moveFocus);
        }
        else
        {
            TextCompositionManager.AddTextInputStartHandler(editor, moveFocus);
        }

        router.SetPreedit(editor, "ni", -1, null);
        if (update)
        {
            router.SetPreedit(editor, UpdatedPreedit, -1, null);
        }

        var resets = 0;
        var forgets = 0;
        foreach (var call in host.TextInputCalls)
        {
            resets += call == "reset" ? 1 : 0;
            forgets += call == ForgetCall ? 1 : 0;
        }

        var composing = router.IsComposing;
        var targetCleared = router.Target is null;
        var text = GetEditorText(editor);
        _ = Keyboard.Focus(null);
        window.Close();
        return (initiallyFocused, callbacks, movedFocus, completions, resets, forgets, composing, targetCleared, text);
    }
}
