// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Ink;

namespace System.Windows.Controls;

/// <summary>Events of the <see cref="InkCanvas"/>.</summary>
[SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares the InkCanvas events with dedicated delegate types.")]
[SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares the InkCanvas events with dedicated delegate types.")]
[SuppressMessage("Design", "SST2318", Justification = "Each protected virtual OnXxx method raises a distinct WPF event and must stay separately overridable.")]
public partial class InkCanvas
{
    /// <summary>Occurs when the strokes are replaced.</summary>
    public event InkCanvasStrokesReplacedEventHandler? StrokesReplaced;

    /// <summary>Occurs when the default drawing attributes are replaced.</summary>
    public event DrawingAttributesReplacedEventHandler? DefaultDrawingAttributesReplaced;

    /// <summary>Occurs when the selection is about to move.</summary>
    public event InkCanvasSelectionEditingEventHandler? SelectionMoving;

    /// <summary>Occurs after the selection moved.</summary>
    public event EventHandler? SelectionMoved;

    /// <summary>Occurs when the selection is about to be resized.</summary>
    public event InkCanvasSelectionEditingEventHandler? SelectionResizing;

    /// <summary>Occurs after the selection was resized.</summary>
    public event EventHandler? SelectionResized;

    /// <summary>Occurs when a stroke is about to be erased.</summary>
    public event InkCanvasStrokeErasingEventHandler? StrokeErasing;

    /// <summary>Occurs when the selection is about to change.</summary>
    public event InkCanvasSelectionChangingEventHandler? SelectionChanging;

    /// <summary>Occurs after the selection changed.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Occurs when a stroke is collected.</summary>
    public event InkCanvasStrokeCollectedEventHandler StrokeCollected
    {
        add => AddHandler(StrokeCollectedEvent, value);
        remove => RemoveHandler(StrokeCollectedEvent, value);
    }

    /// <summary>Occurs when an application gesture is recognized.</summary>
    public event InkCanvasGestureEventHandler Gesture
    {
        add => AddHandler(GestureEvent, value);
        remove => RemoveHandler(GestureEvent, value);
    }

    /// <summary>Occurs when <see cref="ActiveEditingMode"/> changes.</summary>
    public event RoutedEventHandler ActiveEditingModeChanged
    {
        add => AddHandler(ActiveEditingModeChangedEvent, value);
        remove => RemoveHandler(ActiveEditingModeChangedEvent, value);
    }

    /// <summary>Occurs when <see cref="EditingMode"/> changes.</summary>
    public event RoutedEventHandler EditingModeChanged
    {
        add => AddHandler(EditingModeChangedEvent, value);
        remove => RemoveHandler(EditingModeChangedEvent, value);
    }

    /// <summary>Occurs when <see cref="EditingModeInverted"/> changes.</summary>
    public event RoutedEventHandler EditingModeInvertedChanged
    {
        add => AddHandler(EditingModeInvertedChangedEvent, value);
        remove => RemoveHandler(EditingModeInvertedChangedEvent, value);
    }

    /// <summary>Occurs after strokes were erased.</summary>
    public event RoutedEventHandler StrokeErased
    {
        add => AddHandler(StrokeErasedEvent, value);
        remove => RemoveHandler(StrokeErasedEvent, value);
    }

    /// <summary>Raises the <see cref="StrokeCollected"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStrokeCollected(InkCanvasStrokeCollectedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="Gesture"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnGesture(InkCanvasGestureEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="StrokesReplaced"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStrokesReplaced(InkCanvasStrokesReplacedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        StrokesReplaced?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="DefaultDrawingAttributesReplaced"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDefaultDrawingAttributesReplaced(DrawingAttributesReplacedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        DefaultDrawingAttributesReplaced?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="ActiveEditingModeChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActiveEditingModeChanged(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="EditingModeChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnEditingModeChanged(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="EditingModeInvertedChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnEditingModeInvertedChanged(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="SelectionMoving"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionMoving(InkCanvasSelectionEditingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionMoving?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="SelectionMoved"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionMoved(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionMoved?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="StrokeErasing"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStrokeErasing(InkCanvasStrokeErasingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        StrokeErasing?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="StrokeErased"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStrokeErased(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Raises the <see cref="SelectionResizing"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionResizing(InkCanvasSelectionEditingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionResizing?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="SelectionResized"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionResized(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionResized?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="SelectionChanging"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionChanging(InkCanvasSelectionChangingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionChanging?.Invoke(this, e);
    }

    /// <summary>Raises the <see cref="SelectionChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelectionChanged(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        SelectionChanged?.Invoke(this, e);
    }
}
