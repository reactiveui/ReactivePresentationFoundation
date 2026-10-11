// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks focus restored during composition completion.</summary>
[NotInParallel]
public sealed class ImeCompletionFocusRestoreTests
{
    /// <summary>The test window extent.</summary>
    private const int WindowSize = 200;

    /// <summary>The test control width.</summary>
    private const int ControlWidth = 120;

    /// <summary>The test control height.</summary>
    private const int ControlHeight = 30;

    /// <summary>Reacquiring focus during completion must leave native input enabled.</summary>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <param name="restoreSelf">Whether to restore the original editor instead of another editor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CompletionHandlerRestoresNativeInput(bool rich, bool restoreSelf)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        try
        {
            var result = await PopupTests.OnUiThread(factory =>
            {
                Control editor = rich
                    ? new RichTextBox { Width = ControlWidth, Height = ControlHeight, Document = new(new Paragraph(new Run("abcd"))) }
                    : new TextBox { Width = ControlWidth, Height = ControlHeight, Text = "abcd" };
                var other = new Button { Width = ControlWidth, Height = ControlHeight };
                var secondEditor = new TextBox { Width = ControlWidth, Height = ControlHeight, Text = "next" };
                var panel = new StackPanel();
                _ = panel.Children.Add(editor);
                _ = panel.Children.Add(other);
                _ = panel.Children.Add(secondEditor);
                var window = new Window { Width = WindowSize, Height = WindowSize, Content = panel };
                window.Show();
                var host = factory.Hosts[^1];
                var router = new ImeCompositionRouter(() => host.TextInputCalls.Add("forget"));
                host.Router = router;
                _ = Keyboard.Focus(editor);
                router.SetPreedit(editor, "ni", -1, null);
                var callbacks = 0;
                TextCompositionEventHandler handler = (_, _) =>
                {
                    callbacks++;
                    _ = Keyboard.Focus(restoreSelf ? editor : secondEditor);
                };
                editor.AddHandler(UIElement.TextInputEvent, handler, true);
                _ = Keyboard.Focus(other);
                var expectedEditor = restoreSelf ? (TextBoxBase)editor : secondEditor;
                var focused = ReferenceEquals(Keyboard.FocusedElement, expectedEditor);
                var selectionActive = expectedEditor.IsSelectionActive;
                var lastEnable = host.TextInputCalls.FindLast(static call => call.StartsWith("enabled:", StringComparison.Ordinal));
                var lastSurrounding = host.TextInputCalls.FindLast(static call => call.StartsWith("surrounding:", StringComparison.Ordinal));
                var modeReports = CountModeReports(host);
                editor.RemoveHandler(UIElement.TextInputEvent, handler);
                _ = Keyboard.Focus(null);
                window.Close();
                return (focused, callbacks, lastEnable, selectionActive, lastSurrounding, modeReports);
            });

            await Assert.That(result.callbacks).IsEqualTo(1);
            await Assert.That(result.focused).IsTrue();
            await Assert.That(result.lastEnable).IsEqualTo("enabled:True:Normal");
            await Assert.That(result.selectionActive).IsTrue();
            await Assert.That(result.modeReports).IsEqualTo(1);
            await Assert.That(restoreSelf || result.lastSurrounding!.StartsWith("surrounding:next:", StringComparison.Ordinal)).IsTrue();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Counts host mode reports caused by one input-method state change.</summary>
    /// <param name="host">The native input host.</param>
    /// <returns>The number of mode reports.</returns>
    private static int CountModeReports(PopupTests.TestHost host)
    {
        var inputMethod = InputMethod.Current;
        var previous = inputMethod.ImeState;
        var count = host.TextInputModes.Count;
        inputMethod.ImeState = previous == InputMethodState.On ? InputMethodState.Off : InputMethodState.On;
        var reports = host.TextInputModes.Count - count;
        inputMethod.ImeState = previous;
        return reports;
    }
}
