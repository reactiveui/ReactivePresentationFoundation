// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks input ownership when completion redirects focus away from a host.</summary>
[NotInParallel]
public sealed class ImeCompletionHostTransferTests
{
    /// <summary>The window extent.</summary>
    private const int Extent = 200;

    /// <summary>The old host is disabled when focus moves to a non-editor or another window.</summary>
    /// <param name="rich">Whether the old editor is rich text.</param>
    /// <param name="otherWindow">Whether the new editor is in another window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FocusTransferReleasesOnlyOldHost(bool rich, bool otherWindow)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        try
        {
            var result = await PopupTests.OnUiThread(factory => RunScenario(factory, rich, otherWindow));
            await Assert.That(result.redirected).IsTrue();
            await Assert.That(result.oldHost).IsEqualTo("enabled:False:Normal");
            if (otherWindow)
            {
                await Assert.That(result.newHost).IsEqualTo("enabled:True:Normal");
            }
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Redirects focus during completion and captures the host states.</summary>
    /// <param name="factory">The deterministic native host factory.</param>
    /// <param name="rich">Whether the old editor is rich text.</param>
    /// <param name="otherWindow">Whether to redirect to another window.</param>
    /// <returns>The final focus and most recent input-state calls.</returns>
    private static (bool redirected, string? oldHost, string? newHost) RunScenario(PopupTests.TestHostFactory factory, bool rich, bool otherWindow)
    {
        Control editor = rich ? new RichTextBox { Document = new(new Paragraph(new Run("text"))) } : new TextBox { Text = "text" };
        var firstButton = new Button();
        var secondButton = new Button();
        var panel = new StackPanel();
        _ = panel.Children.Add(editor);
        _ = panel.Children.Add(firstButton);
        _ = panel.Children.Add(secondButton);
        var window = new Window { Width = Extent, Height = Extent, Content = panel };
        window.Show();
        var host = factory.Hosts[^1];
        host.Router = new(() => host.TextInputCalls.Add("forget"));
        var newEditor = new TextBox();
        var secondWindow = otherWindow ? new Window { Width = Extent, Height = Extent, Content = newEditor } : null;
        secondWindow?.Show();
        var newHost = otherWindow ? factory.Hosts[^1] : null;
        Control destination = otherWindow ? newEditor : secondButton;
        _ = Keyboard.Focus(editor);
        host.Router.SetPreedit(editor, "ni", -1, null);
        TextCompositionEventHandler handler = (_, _) => _ = Keyboard.Focus(destination);
        editor.AddHandler(UIElement.TextInputEvent, handler, true);
        _ = Keyboard.Focus(firstButton);
        var result = (ReferenceEquals(Keyboard.FocusedElement, destination), LastEnabled(host), newHost is null ? null : LastEnabled(newHost));
        editor.RemoveHandler(UIElement.TextInputEvent, handler);
        _ = Keyboard.Focus(null);
        secondWindow?.Close();
        window.Close();
        return result;
    }

    /// <summary>Gets the last recorded input-enable request.</summary>
    /// <param name="host">The native input host.</param>
    /// <returns>The last request, if any.</returns>
    private static string? LastEnabled(PopupTests.TestHost host) =>
        host.TextInputCalls.FindLast(static call => call.StartsWith("enabled:", StringComparison.Ordinal));
}
