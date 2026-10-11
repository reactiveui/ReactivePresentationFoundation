// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the attached context menu events and input handling.</summary>
public static partial class ContextMenuService
{
    /// <summary>Identifies the event raised when a context menu is about to open.</summary>
    public static readonly RoutedEvent ContextMenuOpeningEvent = EventManager.RegisterRoutedEvent(
        "ContextMenuOpening",
        RoutingStrategy.Bubble,
        typeof(ContextMenuEventHandler),
        typeof(ContextMenuService));

    /// <summary>Identifies the event raised when a context menu has closed.</summary>
    public static readonly RoutedEvent ContextMenuClosingEvent = EventManager.RegisterRoutedEvent(
        "ContextMenuClosing",
        RoutingStrategy.Bubble,
        typeof(ContextMenuEventHandler),
        typeof(ContextMenuService));

    /// <summary>Remembers the last request so per-element class handlers act once per routed event.</summary>
    [ThreadStatic]
    private static RoutedEventArgs _lastRequest;

    /// <summary>Registers the class handlers that turn input into context menu requests.</summary>
    static ContextMenuService()
    {
        var openingHandler = new ContextMenuEventHandler(HandleOpening);
        var mouseHandler = new MouseButtonEventHandler(HandleMouseUp);
        var keyHandler = new KeyEventHandler(HandleKeyUp);
        foreach (var type in new[] { typeof(UIElement), typeof(ContentElement) })
        {
            EventManager.RegisterClassHandler(type, ContextMenuOpeningEvent, openingHandler);
            EventManager.RegisterClassHandler(type, UIElement.MouseRightButtonUpEvent, mouseHandler);
            EventManager.RegisterClassHandler(type, UIElement.KeyUpEvent, keyHandler);
        }
    }

    /// <summary>Adds a handler for the attached context menu opening event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddContextMenuOpeningHandler(DependencyObject element, ContextMenuEventHandler handler)
        => AddHandler(element, ContextMenuOpeningEvent, handler);

    /// <summary>Removes a handler for the attached context menu opening event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveContextMenuOpeningHandler(DependencyObject element, ContextMenuEventHandler handler)
        => RemoveHandler(element, ContextMenuOpeningEvent, handler);

    /// <summary>Adds a handler for the attached context menu closing event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddContextMenuClosingHandler(DependencyObject element, ContextMenuEventHandler handler)
        => AddHandler(element, ContextMenuClosingEvent, handler);

    /// <summary>Removes a handler for the attached context menu closing event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveContextMenuClosingHandler(DependencyObject element, ContextMenuEventHandler handler)
        => RemoveHandler(element, ContextMenuClosingEvent, handler);

    /// <summary>Checks whether an element currently shows its context menu.</summary>
    /// <param name="o">The element.</param>
    /// <returns>Whether a menu is attached, enabled, and the element is enabled or allows disabled display.</returns>
    internal static bool ContextMenuIsEnabled(DependencyObject o)
    {
        if (GetContextMenu(o) is null || !GetIsEnabled(o))
        {
            return false;
        }

        var enabled = o is UIElement ui ? ui.IsEnabled : o is not ContentElement ce || ce.IsEnabled;
        return enabled || GetShowOnDisabled(o);
    }

    /// <summary>Raises the opening event from a source and opens the menu of the resolved target.</summary>
    /// <param name="source">The element that was invoked.</param>
    /// <param name="cursorLeft">The cursor horizontal position relative to the source, or -1.</param>
    /// <param name="cursorTop">The cursor vertical position relative to the source, or -1.</param>
    private static void Request(object source, double cursorLeft, double cursorTop)
    {
        var args = new ContextMenuEventArgs(source, true, cursorLeft, cursorTop);
        if (source is UIElement ui)
        {
            ui.RaiseEvent(args);
        }
        else if (source is ContentElement ce)
        {
            ce.RaiseEvent(args);
        }
        else
        {
            return;
        }

        if (args.Handled || args.TargetElement is not { } target || GetContextMenu(target) is not { } menu || !ContextMenuIsEnabled(target))
        {
            return;
        }

        menu.OpenForOwner(target, cursorLeft < 0);
    }

    /// <summary>Marks the first element of the opening route whose menu is enabled as the target.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The opening request.</param>
    private static void HandleOpening(object sender, ContextMenuEventArgs e)
    {
        if (e.TargetElement is not null || sender is not DependencyObject d || !ContextMenuIsEnabled(d))
        {
            return;
        }

        e.TargetElement = d;
    }

    /// <summary>Opens a menu after a right button release.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The mouse event.</param>
    private static void HandleMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!TryBegin(e) || e.OriginalSource is not DependencyObject)
        {
            return;
        }

        // A click on text of a document hits a content element, which is no visual; the position is then relative to the element that handles the click.
        var relativeTo = e.OriginalSource is Visual ? e.OriginalSource as IInputElement : sender as IInputElement;
        var position = relativeTo is Visual ? e.GetPosition(relativeTo) : default;
        Request(e.OriginalSource, position.X, position.Y);
    }

    /// <summary>Opens a menu after the menu key or Shift+F10 is released.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The key event.</param>
    private static void HandleKeyUp(object sender, KeyEventArgs e)
    {
        var isMenuKey = e.Key == Key.Apps || (e.Key == Key.F10 && (e.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift);
        if (!isMenuKey || !TryBegin(e) || e.OriginalSource is not DependencyObject)
        {
            return;
        }

        Request(e.OriginalSource, -1.0, -1.0);
    }

    /// <summary>Admits only the first class handler invocation for a routed event.</summary>
    /// <param name="e">The routed event.</param>
    /// <returns>Whether the event has not been processed yet.</returns>
    private static bool TryBegin(RoutedEventArgs e)
    {
        if (ReferenceEquals(_lastRequest, e))
        {
            return false;
        }

        _lastRequest = e;
        return true;
    }

    /// <summary>Adds a handler on a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject d, RoutedEvent routedEvent, ContextMenuEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (d is UIElement visual)
        {
            visual.AddHandler(routedEvent, handler);
        }
        else if (d is ContentElement content)
        {
            content.AddHandler(routedEvent, handler);
        }
        else
        {
            throw new ArgumentException($"The type '{d.GetType()}' is not an input element.");
        }
    }

    /// <summary>Removes a handler from a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject d, RoutedEvent routedEvent, ContextMenuEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (d is UIElement visual)
        {
            visual.RemoveHandler(routedEvent, handler);
        }
        else if (d is ContentElement content)
        {
            content.RemoveHandler(routedEvent, handler);
        }
        else
        {
            throw new ArgumentException($"The type '{d.GetType()}' is not an input element.");
        }
    }
}
