// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentViewerHelper.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MS.Internal.Documents;

/// <summary>
/// Shows the find tool bar of a flow document viewer in the host of its template and runs the searches. The viewer owns one and forwards to it the key presses
/// and the commands that concern the search.
/// </summary>
/// <param name="target">The viewer that is searched.</param>
/// <param name="toggled">The action to run after the tool bar was shown or hidden, with whether it is shown; or null.</param>
internal sealed class FindToolBarController(IFindTarget target, Action<bool>? toggled = null)
{
    /// <summary>Stores the host of the find tool bar in the template of the viewer.</summary>
    private FrameworkElement? _host;

    /// <summary>Initializes a new instance of the <see cref="FindToolBarController"/> class for a viewer of a flow document.</summary>
    /// <param name="surface">The viewer that is searched.</param>
    /// <param name="toggled">The action to run after the tool bar was shown or hidden, with whether it is shown; or null.</param>
    internal FindToolBarController(IFindSurface surface, Action<bool>? toggled = null)
        : this(new FlowFindTarget(surface), toggled)
    {
    }

    /// <summary>Gets the find tool bar that the host shows, or null while it is hidden.</summary>
    internal FindToolBar? ToolBar => _host switch
    {
        Decorator decorator => decorator.Child as FindToolBar,
        ContentControl control => control.Content as FindToolBar,
        _ => null,
    };

    /// <summary>Gets a value indicating whether the find tool bar can be shown: the template has a host and the viewer has a document to search.</summary>
    internal bool CanShow => _host is not null && target.CanFind;

    /// <summary>Sets the host of the find tool bar from the template; a tool bar that the previous host showed is closed.</summary>
    /// <param name="host">The host, a decorator or a content control, or null when the template has none.</param>
    internal void SetHost(FrameworkElement? host)
    {
        if (ToolBar is not null)
        {
            Toggle(false);
        }

        _host = host;
    }

    /// <summary>Shows or hides the find tool bar.</summary>
    /// <param name="enable">Whether to show it.</param>
    internal void Toggle(bool enable)
    {
        if (_host is not { } host || enable == (ToolBar is not null))
        {
            return;
        }

        if (enable)
        {
            var findToolBar = new FindToolBar();
            SetContent(host, findToolBar);
            host.Visibility = Visibility.Visible;
            KeyboardNavigation.SetTabNavigation(host, KeyboardNavigationMode.Continue);
            FocusManager.SetIsFocusScope(host, true);
            findToolBar.SetResourceReference(FrameworkElement.StyleProperty, PresentationUIResources.FindToolBarKey);
            findToolBar.FindClicked += OnFindClicked;
            findToolBar.DocumentLoaded = true;
            findToolBar.GoToTextBox();
            toggled?.Invoke(true);
            return;
        }

        if (ToolBar is { } bar)
        {
            bar.FindClicked -= OnFindClicked;
            bar.DocumentLoaded = false;
        }

        SetContent(host, null);
        host.Visibility = Visibility.Collapsed;
        KeyboardNavigation.SetTabNavigation(host, KeyboardNavigationMode.None);
        host.ClearValue(FocusManager.IsFocusScopeProperty);
        toggled?.Invoke(false);
    }

    /// <summary>Closes the find tool bar when the viewer cannot show it any more, such as when its document was removed.</summary>
    internal void CloseIfUnavailable()
    {
        if (CanShow || ToolBar is null)
        {
            return;
        }

        Toggle(false);
    }

    /// <summary>Handles the Find command: shows the tool bar, or hides it when it is shown.</summary>
    internal void OnFindCommand()
    {
        if (!CanShow)
        {
            return;
        }

        Toggle(ToolBar is null);
    }

    /// <summary>Handles a key of the viewer: Escape closes the tool bar, F3 searches again or shows the tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    internal bool OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.Escape && ToolBar is not null)
        {
            Toggle(false);
            return true;
        }

        if (e.Key != Key.F3 || !CanShow)
        {
            return false;
        }

        FindAgain(e.KeyboardDevice.Modifiers);
        return true;
    }

    /// <summary>Sets the content of the host.</summary>
    /// <param name="host">The host.</param>
    /// <param name="content">The content, or null.</param>
    private static void SetContent(FrameworkElement host, UIElement? content)
    {
        if (host is Decorator decorator)
        {
            decorator.Child = content;
        }
        else if (host is ContentControl control)
        {
            control.Content = content;
        }
    }

    /// <summary>Searches again in the direction that the modifiers select, or shows the tool bar when it is hidden.</summary>
    /// <param name="modifiers">The modifier keys, where Shift searches up.</param>
    private void FindAgain(ModifierKeys modifiers)
    {
        if (ToolBar is not { } bar)
        {
            Toggle(true);
            return;
        }

        bar.SearchUp = (modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        OnFindClicked(this, EventArgs.Empty);
    }

    /// <summary>Searches for the text of the tool bar, selects the match and brings it into view, or reports that nothing was found.</summary>
    /// <param name="sender">The sender of the event.</param>
    /// <param name="e">The event data.</param>
    private void OnFindClicked(object? sender, EventArgs e)
    {
        if (ToolBar is not { } bar || !target.CanFind)
        {
            return;
        }

        target.FocusForFind();
        if (target.FindAndShow(bar))
        {
            return;
        }

        DocumentViewerHelper.ShowFindUnsuccessfulMessage(bar);
    }
}
