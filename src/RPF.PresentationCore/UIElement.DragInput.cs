// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the drag-and-drop events of an element.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom drag delegates that must keep their canonical names.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom drag delegates that must keep their canonical names.")]
public partial class UIElement
{
    /// <summary>Identifies the bubbling drag-enter event.</summary>
    public static readonly RoutedEvent DragEnterEvent = DragDrop.DragEnterEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the bubbling drag-leave event.</summary>
    public static readonly RoutedEvent DragLeaveEvent = DragDrop.DragLeaveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the bubbling drag-over event.</summary>
    public static readonly RoutedEvent DragOverEvent = DragDrop.DragOverEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the bubbling drop event.</summary>
    public static readonly RoutedEvent DropEvent = DragDrop.DropEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the bubbling feedback event.</summary>
    public static readonly RoutedEvent GiveFeedbackEvent = DragDrop.GiveFeedbackEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the bubbling query-continue event.</summary>
    public static readonly RoutedEvent QueryContinueDragEvent = DragDrop.QueryContinueDragEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling drag-enter event.</summary>
    public static readonly RoutedEvent PreviewDragEnterEvent = DragDrop.PreviewDragEnterEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling drag-leave event.</summary>
    public static readonly RoutedEvent PreviewDragLeaveEvent = DragDrop.PreviewDragLeaveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling drag-over event.</summary>
    public static readonly RoutedEvent PreviewDragOverEvent = DragDrop.PreviewDragOverEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling drop event.</summary>
    public static readonly RoutedEvent PreviewDropEvent = DragDrop.PreviewDropEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling feedback event.</summary>
    public static readonly RoutedEvent PreviewGiveFeedbackEvent = DragDrop.PreviewGiveFeedbackEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling query-continue event.</summary>
    public static readonly RoutedEvent PreviewQueryContinueDragEvent = DragDrop.PreviewQueryContinueDragEvent.AddOwner(typeof(UIElement));

    /// <summary>Occurs when a drag enters this element.</summary>
    public event DragEventHandler DragEnter
    {
        add => AddHandler(DragEnterEvent, value);
        remove => RemoveHandler(DragEnterEvent, value);
    }

    /// <summary>Occurs when a drag leaves this element.</summary>
    public event DragEventHandler DragLeave
    {
        add => AddHandler(DragLeaveEvent, value);
        remove => RemoveHandler(DragLeaveEvent, value);
    }

    /// <summary>Occurs while a drag is over this element.</summary>
    public event DragEventHandler DragOver
    {
        add => AddHandler(DragOverEvent, value);
        remove => RemoveHandler(DragOverEvent, value);
    }

    /// <summary>Occurs when data is dropped on this element.</summary>
    public event DragEventHandler Drop
    {
        add => AddHandler(DropEvent, value);
        remove => RemoveHandler(DropEvent, value);
    }

    /// <summary>Occurs when the drag source asks for feedback over this element.</summary>
    public event GiveFeedbackEventHandler GiveFeedback
    {
        add => AddHandler(GiveFeedbackEvent, value);
        remove => RemoveHandler(GiveFeedbackEvent, value);
    }

    /// <summary>Occurs when a drag continues or ends over this element.</summary>
    public event QueryContinueDragEventHandler QueryContinueDrag
    {
        add => AddHandler(QueryContinueDragEvent, value);
        remove => RemoveHandler(QueryContinueDragEvent, value);
    }

    /// <summary>Occurs before a drag enters this element.</summary>
    public event DragEventHandler PreviewDragEnter
    {
        add => AddHandler(PreviewDragEnterEvent, value);
        remove => RemoveHandler(PreviewDragEnterEvent, value);
    }

    /// <summary>Occurs before a drag leaves this element.</summary>
    public event DragEventHandler PreviewDragLeave
    {
        add => AddHandler(PreviewDragLeaveEvent, value);
        remove => RemoveHandler(PreviewDragLeaveEvent, value);
    }

    /// <summary>Occurs before a drag is over this element.</summary>
    public event DragEventHandler PreviewDragOver
    {
        add => AddHandler(PreviewDragOverEvent, value);
        remove => RemoveHandler(PreviewDragOverEvent, value);
    }

    /// <summary>Occurs before data is dropped on this element.</summary>
    public event DragEventHandler PreviewDrop
    {
        add => AddHandler(PreviewDropEvent, value);
        remove => RemoveHandler(PreviewDropEvent, value);
    }

    /// <summary>Occurs before the drag source asks for feedback over this element.</summary>
    public event GiveFeedbackEventHandler PreviewGiveFeedback
    {
        add => AddHandler(PreviewGiveFeedbackEvent, value);
        remove => RemoveHandler(PreviewGiveFeedbackEvent, value);
    }

    /// <summary>Occurs before a drag continues or ends over this element.</summary>
    public event QueryContinueDragEventHandler PreviewQueryContinueDrag
    {
        add => AddHandler(PreviewQueryContinueDragEvent, value);
        remove => RemoveHandler(PreviewQueryContinueDragEvent, value);
    }

    /// <summary>Handles a drag entering this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragEnter(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag leaving this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragLeave(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag over this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragOver(DragEventArgs e)
    {
    }

    /// <summary>Handles a drop on this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDrop(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag entering this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragEnter(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag leaving this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragLeave(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag over this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragOver(DragEventArgs e)
    {
    }

    /// <summary>Handles a drop on this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDrop(DragEventArgs e)
    {
    }

    /// <summary>Handles feedback for a drag over this element.</summary>
    /// <param name="e">The feedback event.</param>
    protected virtual void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    /// <summary>Handles feedback for a drag over this element, before the bubbling route.</summary>
    /// <param name="e">The feedback event.</param>
    protected virtual void OnPreviewGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    /// <summary>Handles the decision whether a drag continues over this element.</summary>
    /// <param name="e">The query event.</param>
    protected virtual void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    /// <summary>Handles the decision whether a drag continues over this element, before the bubbling route.</summary>
    /// <param name="e">The query event.</param>
    protected virtual void OnPreviewQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    /// <summary>Invokes the drag hook matching a drag routed event.</summary>
    /// <param name="e">The routed event.</param>
    /// <returns>Whether the event is a drag event.</returns>
    private bool InvokeDragInputHook(RoutedEventArgs e) => e switch
    {
        DragEventArgs drag => InvokeDragEventHook(drag),
        GiveFeedbackEventArgs feedback => InvokeFeedbackHook(feedback),
        QueryContinueDragEventArgs query => InvokeQueryContinueDragHook(query),
        _ => false,
    };

    /// <summary>Invokes the drag hook matching the routed-event identity.</summary>
    /// <param name="e">The drag event.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeDragEventHook(DragEventArgs e)
    {
        var routed = e.RoutedEvent;
        if (ReferenceEquals(routed, PreviewDragEnterEvent))
        {
            OnPreviewDragEnter(e);
        }
        else if (ReferenceEquals(routed, PreviewDragLeaveEvent))
        {
            OnPreviewDragLeave(e);
        }
        else if (ReferenceEquals(routed, PreviewDragOverEvent))
        {
            OnPreviewDragOver(e);
        }
        else if (ReferenceEquals(routed, PreviewDropEvent))
        {
            OnPreviewDrop(e);
        }
        else if (ReferenceEquals(routed, DragEnterEvent))
        {
            OnDragEnter(e);
        }
        else if (ReferenceEquals(routed, DragLeaveEvent))
        {
            OnDragLeave(e);
        }
        else if (ReferenceEquals(routed, DragOverEvent))
        {
            OnDragOver(e);
        }
        else if (ReferenceEquals(routed, DropEvent))
        {
            OnDrop(e);
        }

        return true;
    }

    /// <summary>Invokes the feedback hook matching the routed-event identity.</summary>
    /// <param name="e">The feedback event.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeFeedbackHook(GiveFeedbackEventArgs e)
    {
        if (ReferenceEquals(e.RoutedEvent, PreviewGiveFeedbackEvent))
        {
            OnPreviewGiveFeedback(e);
        }
        else if (ReferenceEquals(e.RoutedEvent, GiveFeedbackEvent))
        {
            OnGiveFeedback(e);
        }

        return true;
    }

    /// <summary>Invokes the query-continue hook matching the routed-event identity.</summary>
    /// <param name="e">The query event.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeQueryContinueDragHook(QueryContinueDragEventArgs e)
    {
        if (ReferenceEquals(e.RoutedEvent, PreviewQueryContinueDragEvent))
        {
            OnPreviewQueryContinueDrag(e);
        }
        else if (ReferenceEquals(e.RoutedEvent, QueryContinueDragEvent))
        {
            OnQueryContinueDrag(e);
        }

        return true;
    }
}

#nullable restore annotations
