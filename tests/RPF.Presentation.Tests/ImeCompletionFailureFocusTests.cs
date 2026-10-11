// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks focus cleanup after a composition completion callback fails.</summary>
[NotInParallel]
public sealed class ImeCompletionFailureFocusTests
{
    /// <summary>Window and control extent.</summary>
    private const int Extent = 200;

    /// <summary>The number of failures reported when completion and reset both fail.</summary>
    private const int CombinedFailureCount = 2;

    /// <summary>The expected completion callback failure message.</summary>
    private const string CompletionFailureMessage = "completion failed";

    /// <summary>A failed completion still releases input and selection from the old editor.</summary>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <param name="preview">Whether the preview event throws before the completion event.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FailedCompletionReleasesOldFocus(bool rich, bool preview)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        try
        {
            var result = await PopupTests.OnUiThread(factory => RunScenario(factory, rich, preview));
            await Assert.That(result.originalFailure).IsTrue();
            await Assert.That(result.movedFocus).IsTrue();
            await Assert.That(result.lastEnable).IsEqualTo("enabled:False:Normal");
            await Assert.That(result.selectionActive).IsFalse();
            await Assert.That(result.nativeForgets).IsEqualTo(1);
            await Assert.That(result.routerComposing).IsFalse();
            await Assert.That(result.editorRecovered).IsTrue();
            await Assert.That(result.restarted).IsTrue();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Preserves both a completion failure and a failed native reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionAndNativeResetFailuresAreBothReported()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        try
        {
            var result = await PopupTests.OnUiThread(static factory =>
            {
                var editor = new TextBox { Text = "text" };
                var other = new Button();
                var panel = new StackPanel();
                _ = panel.Children.Add(editor);
                _ = panel.Children.Add(other);
                var window = new Window { Width = Extent, Height = Extent, Content = panel };
                window.Show();
                var host = factory.Hosts[^1];
                var completionFailure = new InvalidOperationException(CompletionFailureMessage);
                var resetFailure = new InvalidOperationException("reset failed");
                host.Router = new(() => throw resetFailure);
                _ = Keyboard.Focus(editor);
                host.Router.SetPreedit(editor, "ni", -1, null);
                TextCompositionEventHandler handler = (_, _) => throw completionFailure;
                editor.AddHandler(UIElement.TextInputEvent, handler, true);
                AggregateException? observed = null;
                try
                {
                    _ = Keyboard.Focus(other);
                }
                catch (AggregateException failure)
                {
                    observed = failure;
                }

                editor.RemoveHandler(UIElement.TextInputEvent, handler);
                _ = Keyboard.Focus(null);
                window.Close();
                return (observed, completionFailure, resetFailure);
            });

            await Assert.That(result.observed).IsNotNull();
            await Assert.That(result.observed!.InnerExceptions.Count).IsEqualTo(CombinedFailureCount);
            await Assert.That(result.observed.InnerExceptions[0]).IsSameReferenceAs(result.completionFailure);
            await Assert.That(result.observed.InnerExceptions[1]).IsSameReferenceAs(result.resetFailure);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Preserves completion and host-release failures while updating focus state.</summary>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletionAndHostReleaseFailuresAreBothReported(bool rich)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        try
        {
            var result = await PopupTests.OnUiThread(factory => RunDualFailure(factory, rich));
            await Assert.That(result.observed).IsNotNull();
            await Assert.That(result.observed!.InnerExceptions.Count).IsEqualTo(CombinedFailureCount);
            await Assert.That(result.observed.InnerExceptions[0]).IsSameReferenceAs(result.completionFailure);
            await Assert.That(result.observed.InnerExceptions[1]).IsSameReferenceAs(result.releaseFailure);
            await Assert.That(result.movedFocus).IsTrue();
            await Assert.That(result.selectionActive).IsFalse();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Runs a focus loss where completion and native input release both fail.</summary>
    /// <param name="factory">The deterministic host factory.</param>
    /// <param name="rich">Whether to use a rich editor.</param>
    /// <returns>The failures and resulting focus state.</returns>
    private static (AggregateException? observed, Exception completionFailure, Exception releaseFailure, bool movedFocus, bool selectionActive)
        RunDualFailure(PopupTests.TestHostFactory factory, bool rich)
    {
        TextBoxBase editor = rich ? new RichTextBox { Document = new(new Paragraph(new Run("text"))) } : new TextBox { Text = "text" };
        var other = new Button();
        var panel = new StackPanel();
        _ = panel.Children.Add(editor);
        _ = panel.Children.Add(other);
        var window = new Window { Width = Extent, Height = Extent, Content = panel };
        window.Show();
        var host = factory.Hosts[^1];
        var completionFailure = new InvalidOperationException(CompletionFailureMessage);
        var releaseFailure = new InvalidOperationException("release failed");
        host.Router = new(static () => { });
        _ = Keyboard.Focus(editor);
        host.Router.SetPreedit(editor, "ni", -1, null);
        TextCompositionEventHandler handler = (_, _) => throw completionFailure;
        editor.AddHandler(UIElement.TextInputEvent, handler, true);
        host.TextInputEnabledCallback = enabled =>
        {
            if (!enabled)
            {
                throw releaseFailure;
            }
        };
        AggregateException? observed = null;
        try
        {
            _ = Keyboard.Focus(other);
        }
        catch (AggregateException failure)
        {
            observed = failure;
        }

        var movedFocus = ReferenceEquals(Keyboard.FocusedElement, other);
        var selectionActive = editor.IsSelectionActive;
        host.TextInputEnabledCallback = null;
        editor.RemoveHandler(UIElement.TextInputEvent, handler);
        _ = Keyboard.Focus(null);
        window.Close();
        return (observed, completionFailure, releaseFailure, movedFocus, selectionActive);
    }

    /// <summary>Interrupts focus loss with a failing completion handler.</summary>
    /// <param name="factory">The deterministic native host factory.</param>
    /// <param name="rich">Whether to use the rich editor.</param>
    /// <param name="preview">Whether to fail the preview event.</param>
    /// <returns>The observed exception, focus and native input state.</returns>
    private static (bool originalFailure, bool movedFocus, string? lastEnable, bool selectionActive, int nativeForgets, bool routerComposing, bool editorRecovered, bool restarted)
        RunScenario(PopupTests.TestHostFactory factory, bool rich, bool preview)
    {
        TextBoxBase editor = rich ? new RichTextBox { Document = new(new Paragraph(new Run("text"))) } : new TextBox { Text = "text" };
        var other = new Button();
        var panel = new StackPanel();
        _ = panel.Children.Add(editor);
        _ = panel.Children.Add(other);
        var window = new Window { Width = Extent, Height = Extent, Content = panel };
        window.Show();
        var host = factory.Hosts[^1];
        host.Router = new(() => host.TextInputCalls.Add("forget"));
        _ = Keyboard.Focus(editor);
        host.Router.SetPreedit(editor, "ni", -1, null);
        var expected = new InvalidOperationException(CompletionFailureMessage);
        TextCompositionEventHandler handler = (_, _) => throw expected;
        var eventToFail = preview ? UIElement.PreviewTextInputEvent : UIElement.TextInputEvent;
        editor.AddHandler(eventToFail, handler, true);
        Exception? caught = null;
        try
        {
            _ = Keyboard.Focus(other);
        }
        catch (Exception failure)
        {
            caught = failure;
        }

        var originalFailure = ReferenceEquals(caught, expected);
        var movedFocus = ReferenceEquals(Keyboard.FocusedElement, other);
        var lastEnable = host.TextInputCalls.FindLast(static call => call.StartsWith("enabled:", StringComparison.Ordinal));
        var selectionActive = editor.IsSelectionActive;
        var nativeForgets = CountForgets(host.TextInputCalls);
        var routerComposing = host.Router.IsComposing;
        editor.RemoveHandler(eventToFail, handler);
        var editorRecovered = host.Router.DeleteSurroundingText(editor, 1, 0);
        _ = Keyboard.Focus(editor);
        host.Router.SetPreedit(editor, "fresh", -1, null);
        var restarted = host.Router.IsComposing;
        host.Router.Complete();
        _ = Keyboard.Focus(null);
        window.Close();
        return (originalFailure, movedFocus, lastEnable, selectionActive, nativeForgets, routerComposing, editorRecovered, restarted);
    }

    /// <summary>Counts native composition resets recorded by the host.</summary>
    /// <param name="calls">The recorded host calls.</param>
    /// <returns>The number of resets.</returns>
    private static int CountForgets(List<string> calls)
    {
        var count = 0;
        foreach (var call in calls)
        {
            if (call == "forget")
            {
                count++;
            }
        }

        return count;
    }
}
