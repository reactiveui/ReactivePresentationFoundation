// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Attached selection-activity state and selection handler registration of <see cref="Selector"/>.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "The WPF public contract defines Selector as an abstract base without abstract members.")]
public abstract partial class Selector
{
    /// <summary>Identifies the attached property that reports whether the keyboard focus is within a selector, or in another focus scope of its window.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty;

    /// <summary>Authorizes writes to the attached property that reports whether selection is active in a container hierarchy.</summary>
    internal static readonly DependencyPropertyKey IsSelectionActivePropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsSelectionActive",
        typeof(bool),
        typeof(Selector),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Follows keyboard focus that enters the main focus scope; the navigation service holds it weakly, so the selector keeps it.</summary>
    private readonly EventHandler _focusEnterMainFocusScopeHandler;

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

    /// <summary>
    /// Gets whether the selection of a selector or tree view is active: the keyboard focus is within the element, or in another focus scope of
    /// the window of the element, such as a menu or a tool bar.
    /// </summary>
    /// <param name="element">The selector or tree view.</param>
    /// <param name="isKeyboardFocusWithin">Whether the keyboard focus is within the element.</param>
    /// <returns>Whether the selection is active.</returns>
    internal static bool IsSelectionActiveFor(UIElement element, bool isKeyboardFocusWithin) =>
        isKeyboardFocusWithin || IsFocusInAnotherScopeOfTheWindow(element);

    /// <summary>
    /// Updates <see cref="IsSelectionActiveProperty"/>: the selection is active while the keyboard focus is within the selector, and also while the
    /// focus is in another focus scope of the same window, such as a menu or a tool bar.
    /// </summary>
    /// <param name="e">The change of the property.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        SetValue(IsSelectionActivePropertyKey, IsSelectionActiveFor(this, (bool)e.NewValue!));
    }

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

    /// <summary>Gets whether the keyboard focus is in the window of an element but in a focus scope other than the one of the element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the focus is in another focus scope of the window.</returns>
    private static bool IsFocusInAnotherScopeOfTheWindow(UIElement element)
    {
        if (Keyboard.FocusedElement is not DependencyObject currentFocus)
        {
            return false;
        }

        Visual root = element;
        while (root.ParentVisual is { } parent)
        {
            root = parent;
        }

        return root is UIElement { IsKeyboardFocusWithin: true } && !ReferenceEquals(FocusManager.GetFocusScope(currentFocus), FocusManager.GetFocusScope(element));
    }

    /// <summary>Raises the UI Automation selection events for a committed change of selection when a client listens.</summary>
    /// <param name="e">The change of selection.</param>
    private void RaiseAutomationSelectionEvents(SelectionChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.SelectionPatternOnInvalidated)
            && !AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected)
            && !AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection)
            && !AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection)
            && !AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
        {
            return;
        }

        if (UIElementAutomationPeer.FromElement(this) is SelectorAutomationPeer peer)
        {
            peer.RaiseSelectionEvents(e);
        }
    }

    /// <summary>Ends the active selection when keyboard focus comes back to the main focus scope and is not within the selector.</summary>
    /// <param name="sender">The root of the visual tree.</param>
    /// <param name="e">The empty event data.</param>
    private void OnFocusEnterMainFocusScope(object sender, EventArgs e)
    {
        if (!IsKeyboardFocusWithin)
        {
            ClearValue(IsSelectionActivePropertyKey);
        }
    }
}
