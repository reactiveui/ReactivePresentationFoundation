// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls.Primitives;

/// <summary>Attached selection-activity state and selection handler registration of <see cref="Selector"/>.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "The WPF public contract defines Selector as an abstract base without abstract members.")]
public abstract partial class Selector
{
    /// <summary>Identifies the attached property that reports whether selection is active in a container hierarchy.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty = DependencyProperty.RegisterAttached(
        "IsSelectionActive",
        typeof(bool),
        typeof(Selector),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Gets whether selection is active for an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>Whether selection is active.</returns>
    public static bool GetIsSelectionActive(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsSelectionActiveProperty);
    }

    /// <summary>Adds a handler for the <see cref="SelectedEvent"/> attached event.</summary>
    /// <param name="element">The element that listens.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddSelectedHandler(DependencyObject element, RoutedEventHandler handler) => AddHandler(element, SelectedEvent, handler);

    /// <summary>Removes a handler for the <see cref="SelectedEvent"/> attached event.</summary>
    /// <param name="element">The element that listened.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveSelectedHandler(DependencyObject element, RoutedEventHandler handler) => RemoveHandler(element, SelectedEvent, handler);

    /// <summary>Adds a handler for the <see cref="UnselectedEvent"/> attached event.</summary>
    /// <param name="element">The element that listens.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddUnselectedHandler(DependencyObject element, RoutedEventHandler handler) => AddHandler(element, UnselectedEvent, handler);

    /// <summary>Removes a handler for the <see cref="UnselectedEvent"/> attached event.</summary>
    /// <param name="element">The element that listened.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveUnselectedHandler(DependencyObject element, RoutedEventHandler handler) => RemoveHandler(element, UnselectedEvent, handler);

    /// <summary>Adds a handler to an element for a routed event.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, RoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        (element as UIElement)?.AddHandler(routedEvent, handler);
        (element as ContentElement)?.AddHandler(routedEvent, handler);
    }

    /// <summary>Removes a handler from an element for a routed event.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, RoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        (element as UIElement)?.RemoveHandler(routedEvent, handler);
        (element as ContentElement)?.RemoveHandler(routedEvent, handler);
    }
}
