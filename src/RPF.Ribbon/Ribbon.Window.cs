// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The window that hosts the ribbon: it collapses the ribbon while it is small, and a ribbon window gives the ribbon its title and takes its icon visibility.</content>
public partial class Ribbon
{
    /// <summary>Raises the collapsed or expanded event when the ribbon is collapsed or expanded.</summary>
    /// <param name="sender">The ribbon that is collapsed or expanded.</param>
    /// <param name="e">The change.</param>
    private static void OnIsCollapsedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        ribbon.RaiseEvent(new(ribbon.IsCollapsed ? CollapsedEvent : ExpandedEvent));
    }

    /// <summary>Coerces the collapsed state: a ribbon is collapsed while its window is smaller than the ribbon can show.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The coerced value.</returns>
    private static object CoerceIsCollapsed(DependencyObject d, object baseValue)
    {
        var window = ((Ribbon)d)._window;
        if (window is not null && (DoubleUtil.LessThan(window.ActualWidth, CollapseWidth) || DoubleUtil.LessThan(window.ActualHeight, CollapseHeight)))
        {
            return true;
        }

        return baseValue;
    }

    /// <summary>Coerces the title: the title of the ribbon window replaces it while the ribbon is hosted in one that has a title.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The coerced value.</returns>
    private static object OnCoerceTitle(DependencyObject sender, object value)
    {
        var ribbon = (Ribbon)sender;
        var windowTitle = ribbon.IsHostedInRibbonWindow ? ((RibbonWindow)ribbon._window).Title : null;
        return string.IsNullOrEmpty(windowTitle) ? value : windowTitle;
    }

    /// <summary>Gives the ribbon window that hosts the ribbon the icon visibility of the ribbon.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnWindowIconVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)d;
        if (!ribbon.IsHostedInRibbonWindow)
        {
            return;
        }

        ((RibbonWindow)ribbon._window).ChangeIconVisibility(ribbon.WindowIconVisibility);
    }

    /// <summary>Follows the window that hosts the ribbon: it listens to the size of the window that is the new root, and stops listening to the old one.</summary>
    /// <param name="o">The ribbon whose source changed.</param>
    /// <param name="e">The change.</param>
    private static void OnSourceChangedHandler(object o, SourceChangedEventArgs e) => ((Ribbon)o).UpdateHostWindow(e.NewSource);

    /// <summary>
    /// Follows the window that hosts the ribbon: it stops listening to the old window and listens to the new one. WPF does this when the source changes, which
    /// RPF does not raise yet, so the ribbon does it when it is loaded and unloaded as well.
    /// </summary>
    /// <param name="newSource">The presentation source that shows the ribbon now; null when it shows none.</param>
    private void UpdateHostWindow(PresentationSource newSource)
    {
        var newWindow = newSource?.RootVisual as Window;
        if (ReferenceEquals(newWindow, _window))
        {
            return;
        }

        // Unhook the handlers if the previous container was a window.
        if (_window is not null)
        {
            UnhookWindowListeners(_window);
            _window = null;
        }

        // Hook up new handlers if the new container is a window.
        if (newWindow is null)
        {
            return;
        }

        _window = newWindow;
        HookWindowListeners(newWindow);
    }

    /// <summary>Follows the window the ribbon is loaded in.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private void OnLoadedInWindow(object sender, RoutedEventArgs e) => UpdateHostWindow(PresentationSource.FromVisual(this));

    /// <summary>Stops following the window the ribbon was unloaded from.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private void OnUnloadedFromWindow(object sender, RoutedEventArgs e) => UpdateHostWindow(null);

    /// <summary>Stops following a window, and expands the ribbon.</summary>
    /// <param name="win">The window.</param>
    private void UnhookWindowListeners(Window win)
    {
        win.SizeChanged -= OnWindowSizeChanged;
        IsCollapsed = false;
        if (win is not RibbonWindow ribbonWindow)
        {
            return;
        }

        IsHostedInRibbonWindow = false;
        ribbonWindow.TitleChanged -= OnRibbonWindowTitleChanged;
        CoerceValue(TitleProperty);
    }

    /// <summary>Follows a window: the ribbon collapses while the window is too small, and a ribbon window gives the ribbon its title.</summary>
    /// <param name="win">The window.</param>
    private void HookWindowListeners(Window win)
    {
        // If the window is loaded, run the logic that collapses the ribbon if the window is not large enough to show it.
        if (win.IsLoaded)
        {
            OnWindowSizeChanged(win, null);
        }

        win.SizeChanged += OnWindowSizeChanged;
        if (win is not RibbonWindow ribbonWindow)
        {
            return;
        }

        IsHostedInRibbonWindow = true;
        ribbonWindow.TitleChanged += OnRibbonWindowTitleChanged;

        // Perform the title coercion immediately as well.
        CoerceValue(TitleProperty);
        ribbonWindow.ChangeIconVisibility(WindowIconVisibility);
    }

    /// <summary>Decides again whether to collapse the ribbon, when the size of the window that hosts it changed.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The change.</param>
    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e) => CoerceValue(IsCollapsedProperty);

    /// <summary>Takes the new title of the ribbon window that hosts the ribbon.</summary>
    /// <param name="sender">The ribbon window.</param>
    /// <param name="e">The event data.</param>
    private void OnRibbonWindowTitleChanged(object sender, EventArgs e) => CoerceValue(TitleProperty);
}
