// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using OperationsDashboard.App;

namespace RPF.Presentation.Tests;

/// <summary>Checks the actual showcase folder workspace without opening a chooser.</summary>
[NotInParallel]
#if RPF_GENUINE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class FolderDialogWindowFixtureTests
{
    /// <summary>The workspace explains the one-shot veto lifetime beside its option.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkspaceExplainsFirstSelectionVeto()
    {
        using var window = new FolderDialogWindow();
        var scroll = (ScrollViewer)window.Content;
        var panel = (StackPanel)scroll.Content;
        var foundOption = false;
        var foundExplanation = false;
        foreach (UIElement child in panel.Children)
        {
            if (child is TextBlock text && text.Text.Contains(
                "Reopening or resetting that dialog keeps the handler and its used state",
                StringComparison.Ordinal))
            {
                foundExplanation = true;
            }

            if (child is not WrapPanel group)
            {
                continue;
            }

            foreach (UIElement option in group.Children)
            {
                if (option is CheckBox check && Equals(check.Content, "Reject first selection once per dialog"))
                {
                    foundOption = true;
                }
            }
        }

        await Assert.That(foundOption).IsTrue();
        await Assert.That(foundExplanation).IsTrue();
    }

    /// <summary>The workspace validates the client identifier and permits invalid text during reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkspaceValidatesClientIdentifier()
    {
        using var window = new FolderDialogWindow();
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        TextBox? client = null;
        foreach (UIElement child in panel.Children)
        {
            if (child is TextBox text && AutomationProperties.GetName(text) == "Client GUID (optional)")
            {
                client = text;
                break;
            }
        }

        await Assert.That(client).IsNotNull();
        client!.Text = "invalid";
        await Assert.That(window.CreateDialog()).IsNull();
        await Assert.That(window.CreateDialog(allowInvalidValues: true)!.ClientGuid).IsNull();
        var identifier = Guid.NewGuid();
        client.Text = identifier.ToString();
        await Assert.That(window.CreateDialog()!.ClientGuid).IsEqualTo(identifier);
    }

    /// <summary>The workspace forwards ordered shortcuts and ignores them for a null collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkspaceConfiguresAndValidatesOrderedPlaces()
    {
        const int expectedCount = 3;
        using var window = new FolderDialogWindow();
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var path = FindField(panel, "Custom place");
        var ordered = FindField(panel, "Ordered custom places (path: or known: per line)");
        var nullPlaces = FindOption(panel, "Ignore places (null collection)");
        var identifier = Guid.NewGuid();
        path.Text = "first";
        ordered.Text = $"known:{identifier}\npath: second ";
        var dialog = window.CreateDialog()!;
        await Assert.That(dialog.CustomPlaces.Count).IsEqualTo(expectedCount);
        await Assert.That(dialog.CustomPlaces[0].Path).IsEqualTo("first");
        await Assert.That(dialog.CustomPlaces[1].KnownFolder).IsEqualTo(identifier);
        await Assert.That(dialog.CustomPlaces[2].Path).IsEqualTo(" second ");

        ordered.Text = "invalid";
        await Assert.That(window.CreateDialog()).IsNull();
        nullPlaces.IsChecked = true;
        await Assert.That(window.CreateDialog()!.CustomPlaces).IsNull();
    }

    /// <summary>Finds a text input by its accessibility name.</summary>
    /// <param name="panel">The workspace panel.</param>
    /// <param name="name">The input name.</param>
    /// <returns>The matching text input.</returns>
    private static TextBox FindField(Panel panel, string name)
    {
        foreach (UIElement child in panel.Children)
        {
            if (child is TextBox text && AutomationProperties.GetName(text) == name)
            {
                return text;
            }
        }

        throw new InvalidOperationException($"Field not found: {name}");
    }

    /// <summary>Finds a checkbox by its visible label.</summary>
    /// <param name="panel">The workspace panel.</param>
    /// <param name="name">The option label.</param>
    /// <returns>The matching checkbox.</returns>
    private static CheckBox FindOption(Panel panel, string name)
    {
        foreach (UIElement child in panel.Children)
        {
            if (child is not WrapPanel group)
            {
                continue;
            }

            foreach (UIElement option in group.Children)
            {
                if (option is CheckBox check && Equals(check.Content, name))
                {
                    return check;
                }
            }
        }

        throw new InvalidOperationException($"Option not found: {name}");
    }
}
