// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides attached tooltip events.</summary>
public static partial class ToolTipService
{
    /// <summary>Identifies the tooltip opening event.</summary>
    public static readonly RoutedEvent ToolTipOpeningEvent = EventManager.RegisterRoutedEvent("ToolTipOpening", RoutingStrategy.Direct, typeof(ToolTipEventHandler), typeof(ToolTipService));

    /// <summary>Identifies the tooltip closing event.</summary>
    public static readonly RoutedEvent ToolTipClosingEvent = EventManager.RegisterRoutedEvent("ToolTipClosing", RoutingStrategy.Direct, typeof(ToolTipEventHandler), typeof(ToolTipService));

    /// <summary>Adds a handler for the attached tooltip opening event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddToolTipOpeningHandler(DependencyObject element, ToolTipEventHandler handler)
        => AddToolTipHandler(element, ToolTipOpeningEvent, handler);

    /// <summary>Removes a handler for the attached tooltip opening event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveToolTipOpeningHandler(DependencyObject element, ToolTipEventHandler handler)
        => RemoveToolTipHandler(element, ToolTipOpeningEvent, handler);

    /// <summary>Adds a handler for the attached tooltip closing event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddToolTipClosingHandler(DependencyObject element, ToolTipEventHandler handler)
        => AddToolTipHandler(element, ToolTipClosingEvent, handler);

    /// <summary>Removes a handler for the attached tooltip closing event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveToolTipClosingHandler(DependencyObject element, ToolTipEventHandler handler)
        => RemoveToolTipHandler(element, ToolTipClosingEvent, handler);

    /// <summary>Adds a tooltip handler on a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The tooltip event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddToolTipHandler(DependencyObject d, RoutedEvent routedEvent, ToolTipEventHandler handler)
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

    /// <summary>Removes a tooltip handler on a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The tooltip event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveToolTipHandler(DependencyObject d, RoutedEvent routedEvent, ToolTipEventHandler handler)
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
