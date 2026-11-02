// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Provides the drag-and-drop events and starts drag operations. No drag loop runs on this platform, so a started operation ends at once with no effect.</summary>
public static class DragDrop
{
    /// <summary>Identifies the DragEnter routed event.</summary>
    public static readonly RoutedEvent DragEnterEvent =
        EventManager.RegisterRoutedEvent("DragEnter", RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the DragLeave routed event.</summary>
    public static readonly RoutedEvent DragLeaveEvent =
        EventManager.RegisterRoutedEvent("DragLeave", RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the DragOver routed event.</summary>
    public static readonly RoutedEvent DragOverEvent =
        EventManager.RegisterRoutedEvent("DragOver", RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the Drop routed event.</summary>
    public static readonly RoutedEvent DropEvent =
        EventManager.RegisterRoutedEvent("Drop", RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the GiveFeedback routed event.</summary>
    public static readonly RoutedEvent GiveFeedbackEvent =
        EventManager.RegisterRoutedEvent("GiveFeedback", RoutingStrategy.Bubble, typeof(GiveFeedbackEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewDragEnter routed event.</summary>
    public static readonly RoutedEvent PreviewDragEnterEvent =
        EventManager.RegisterRoutedEvent("PreviewDragEnter", RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewDragLeave routed event.</summary>
    public static readonly RoutedEvent PreviewDragLeaveEvent =
        EventManager.RegisterRoutedEvent("PreviewDragLeave", RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewDragOver routed event.</summary>
    public static readonly RoutedEvent PreviewDragOverEvent =
        EventManager.RegisterRoutedEvent("PreviewDragOver", RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewDrop routed event.</summary>
    public static readonly RoutedEvent PreviewDropEvent =
        EventManager.RegisterRoutedEvent("PreviewDrop", RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewGiveFeedback routed event.</summary>
    public static readonly RoutedEvent PreviewGiveFeedbackEvent =
        EventManager.RegisterRoutedEvent("PreviewGiveFeedback", RoutingStrategy.Tunnel, typeof(GiveFeedbackEventHandler), typeof(DragDrop));

    /// <summary>Identifies the PreviewQueryContinueDrag routed event.</summary>
    public static readonly RoutedEvent PreviewQueryContinueDragEvent =
        EventManager.RegisterRoutedEvent("PreviewQueryContinueDrag", RoutingStrategy.Tunnel, typeof(QueryContinueDragEventHandler), typeof(DragDrop));

    /// <summary>Identifies the QueryContinueDrag routed event.</summary>
    public static readonly RoutedEvent QueryContinueDragEvent =
        EventManager.RegisterRoutedEvent("QueryContinueDrag", RoutingStrategy.Bubble, typeof(QueryContinueDragEventHandler), typeof(DragDrop));

    /// <summary>Adds a handler for the DragEnter event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddDragEnterHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, DragEnterEvent, handler);

    /// <summary>Adds a handler for the DragLeave event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddDragLeaveHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, DragLeaveEvent, handler);

    /// <summary>Adds a handler for the DragOver event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddDragOverHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, DragOverEvent, handler);

    /// <summary>Adds a handler for the Drop event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddDropHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, DropEvent, handler);

    /// <summary>Adds a handler for the GiveFeedback event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler) => AddHandler(element, GiveFeedbackEvent, handler);

    /// <summary>Adds a handler for the PreviewDragEnter event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewDragEnterHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, PreviewDragEnterEvent, handler);

    /// <summary>Adds a handler for the PreviewDragLeave event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewDragLeaveHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, PreviewDragLeaveEvent, handler);

    /// <summary>Adds a handler for the PreviewDragOver event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewDragOverHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, PreviewDragOverEvent, handler);

    /// <summary>Adds a handler for the PreviewDrop event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewDropHandler(DependencyObject element, DragEventHandler handler) => AddHandler(element, PreviewDropEvent, handler);

    /// <summary>Adds a handler for the PreviewGiveFeedback event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler) => AddHandler(element, PreviewGiveFeedbackEvent, handler);

    /// <summary>Adds a handler for the PreviewQueryContinueDrag event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler) => AddHandler(element, PreviewQueryContinueDragEvent, handler);

    /// <summary>Adds a handler for the QueryContinueDrag event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler) => AddHandler(element, QueryContinueDragEvent, handler);

    /// <summary>Starts a drag operation. No drag loop runs on this platform, so the operation ends at once with no effect.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="data">The data to drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect that a target applied, which is always <see cref="DragDropEffects.None"/> on this platform.</returns>
    public static DragDropEffects DoDragDrop(DependencyObject dragSource, object data, DragDropEffects allowedEffects)
    {
        ArgumentNullException.ThrowIfNull(dragSource);
        ArgumentNullException.ThrowIfNull(data);
        _ = allowedEffects;
        return DragDropEffects.None;
    }

    /// <summary>Removes a handler for the DragEnter event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveDragEnterHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, DragEnterEvent, handler);

    /// <summary>Removes a handler for the DragLeave event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveDragLeaveHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, DragLeaveEvent, handler);

    /// <summary>Removes a handler for the DragOver event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveDragOverHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, DragOverEvent, handler);

    /// <summary>Removes a handler for the Drop event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveDropHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, DropEvent, handler);

    /// <summary>Removes a handler for the GiveFeedback event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler) => RemoveHandler(element, GiveFeedbackEvent, handler);

    /// <summary>Removes a handler for the PreviewDragEnter event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewDragEnterHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, PreviewDragEnterEvent, handler);

    /// <summary>Removes a handler for the PreviewDragLeave event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewDragLeaveHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, PreviewDragLeaveEvent, handler);

    /// <summary>Removes a handler for the PreviewDragOver event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewDragOverHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, PreviewDragOverEvent, handler);

    /// <summary>Removes a handler for the PreviewDrop event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewDropHandler(DependencyObject element, DragEventHandler handler) => RemoveHandler(element, PreviewDropEvent, handler);

    /// <summary>Removes a handler for the PreviewGiveFeedback event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler) => RemoveHandler(element, PreviewGiveFeedbackEvent, handler);

    /// <summary>Removes a handler for the PreviewQueryContinueDrag event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler) => RemoveHandler(element, PreviewQueryContinueDragEvent, handler);

    /// <summary>Removes a handler for the QueryContinueDrag event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler) => RemoveHandler(element, QueryContinueDragEvent, handler);

    /// <summary>Adds a handler for a drag event of an element.</summary>
    /// <param name="element">The element to observe, which must be an input element.</param>
    /// <param name="routedEvent">The drag event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(routedEvent, handler);
    }

    /// <summary>Removes a handler for a drag event of an element.</summary>
    /// <param name="element">The element to observe, which must be an input element.</param>
    /// <param name="routedEvent">The drag event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(routedEvent, handler);
    }

    /// <summary>Gets an element as an input element, which holds the handlers of routed events.</summary>
    /// <param name="element">The element to convert.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }
}
