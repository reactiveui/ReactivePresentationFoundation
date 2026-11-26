// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DragDrop.cs.
using System.Windows.Media;

namespace System.Windows;

#nullable disable annotations

/// <summary>Raises the drag events on the element under a drag, in the way the operating system drop target of a window does.</summary>
internal sealed class DragDropTarget
{
    /// <summary>Hover targets visited before a reentrant route finished retiring its feedback.</summary>
    private readonly HashSet<DependencyObject> _feedbackTargets = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>The data that is dragged over the targets.</summary>
    private IDataObject _dataObject;

    /// <summary>The element that received the last drag event.</summary>
    private DependencyObject _lastTarget;

    /// <summary>The last hover target whose built-in feedback may need non-input cleanup.</summary>
    private DependencyObject _feedbackTarget;

    /// <summary>Gets or sets the native hover feedback ownership check.</summary>
    internal Func<bool> CanUpdateNativeFeedback { get; set; }

    /// <summary>Gets the element that received the last drag event, or null when no element accepts the drag.</summary>
    internal DependencyObject LastTarget => _lastTarget;

    /// <summary>Finds the element that accepts a drop under a point.</summary>
    /// <param name="root">The root visual, or null when no window is under the pointer.</param>
    /// <param name="point">The point in the coordinates of the root visual.</param>
    /// <param name="targetPoint">The point in the coordinates of the element that was found.</param>
    /// <returns>The element under the point when it allows drops; otherwise, null.</returns>
    internal static DependencyObject GetCurrentTarget(Visual root, Point point, out Point targetPoint)
    {
        targetPoint = point;
        if (root is null)
        {
            return null;
        }

        var hit = VisualTreeHelper.HitTest(root, point)?.VisualHit;
        while (hit is not null and not UIElement)
        {
            hit = hit is Visual visual ? visual.ParentVisual : null;
        }

        if (hit is not UIElement { AllowDrop: true } element)
        {
            return null;
        }

        targetPoint = element.PointFromScreen(root.PointToScreen(point));
        return element;
    }

    /// <summary>Clears native hover state and built-in feedback without routed input.</summary>
    /// <param name="preserve">A newer hover whose feedback must remain intact.</param>
    internal void Retire(DragDropTarget preserve = null)
    {
        var targets = new DependencyObject[_feedbackTargets.Count];
        _feedbackTargets.CopyTo(targets);
        _lastTarget = null;
        _feedbackTarget = null;
        _feedbackTargets.Clear();
        _dataObject = null;
        HashSet<DependencyObject> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var target in targets)
        {
            for (var current = target; current is not null && visited.Add(current); current = RoutedEventRouteEntry.GetDragFeedbackParent(current))
            {
                if (preserve?.HasFeedbackOn(current) != true)
                {
                    (current as IDragDropTargetCleanup)?.ClearDragFeedback();
                }
            }
        }
    }

    /// <summary>Starts a drag over the window tree and raises the enter events on the element that accepts drops under the point.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="root">The root visual under the pointer, or null when no window is under the pointer.</param>
    /// <param name="point">The pointer position in the coordinates of the root visual.</param>
    /// <param name="effects">On input the effects the source allows; on return the effect the target applies.</param>
    /// <returns><see langword="false"/> when the data holds no format that can be read, so no event was raised.</returns>
    internal bool Enter(IDataObject data, DragDropKeyStates keyStates, Visual root, Point point, ref DragDropEffects effects)
    {
        _dataObject = data;
        if (data is null || !IsDataAvailable(data))
        {
            effects = DragDropEffects.None;
            return false;
        }

        var target = GetCurrentTarget(root, point, out var targetPoint);
        _lastTarget = target;
        if (target is null)
        {
            effects = DragDropEffects.None;
            return true;
        }

        RaiseDragEvent(DragDrop.DragEnterEvent, keyStates, ref effects, target, targetPoint);
        return true;
    }

    /// <summary>Moves a drag over the window tree and raises the leave, enter or over events.</summary>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="root">The root visual under the pointer, or null when no window is under the pointer.</param>
    /// <param name="point">The pointer position in the coordinates of the root visual.</param>
    /// <param name="effects">On input the effects the source allows; on return the effect the target applies.</param>
    internal void Over(DragDropKeyStates keyStates, Visual root, Point point, ref DragDropEffects effects)
    {
        var target = GetCurrentTarget(root, point, out var targetPoint);
        if (target is null)
        {
            LeaveLastTarget(keyStates, ref effects, targetPoint);
            effects = DragDropEffects.None;
            return;
        }

        if (!ReferenceEquals(target, _lastTarget))
        {
            EnterOther(keyStates, ref effects, target, targetPoint);
            return;
        }

        RaiseDragEvent(DragDrop.DragOverEvent, keyStates, ref effects, target, targetPoint);
    }

    /// <summary>Ends a drag without a drop and raises the leave event on the last element.</summary>
    internal void Leave()
    {
        if (_lastTarget is null)
        {
            return;
        }

        var effects = DragDropEffects.None;
        try
        {
            RaiseDragEvent(DragDrop.DragLeaveEvent, DragDropKeyStates.None, ref effects, _lastTarget, default);
        }
        finally
        {
            _lastTarget = null;
            _dataObject = null;
        }
    }

    /// <summary>Drops the data on the element that accepts drops under the point.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="root">The root visual under the pointer, or null when no window is under the pointer.</param>
    /// <param name="point">The pointer position in the coordinates of the root visual.</param>
    /// <param name="effects">On input the effect of the last over event; on return the effect the target applied.</param>
    internal void Drop(IDataObject data, DragDropKeyStates keyStates, Visual root, Point point, ref DragDropEffects effects)
    {
        if (data is null || !IsDataAvailable(data))
        {
            effects = DragDropEffects.None;
            return;
        }

        _dataObject = data;
        _lastTarget = null;
        var target = GetCurrentTarget(root, point, out var targetPoint);
        if (target is null)
        {
            effects = DragDropEffects.None;
            return;
        }

        RaiseDragEvent(DragDrop.DropEvent, keyStates, ref effects, target, targetPoint);
    }

    /// <summary>Checks that the data holds at least one format that can be read.</summary>
    /// <param name="dataObject">The dragged data.</param>
    /// <returns><see langword="true"/> when a format is present.</returns>
    private static bool IsDataAvailable(IDataObject dataObject)
    {
        var formats = dataObject.GetFormats();
        for (var index = 0; index < formats.Length; index++)
        {
            if (dataObject.GetDataPresent(formats[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Applies the effect a target takes when it does not handle the event itself: move when allowed and copy while Ctrl is held.</summary>
    /// <param name="e">The event data whose effect is set.</param>
    private static void OnDefaultDragOver(DragEventArgs e)
    {
        if (e.Data is null)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        if ((e.AllowedEffects & DragDropEffects.Move) != 0)
        {
            e.Effects = DragDropEffects.Move;
        }

        if ((e.KeyStates & DragDropKeyStates.ControlKey) == 0)
        {
            return;
        }

        e.Effects = DragDropEffects.Copy;
    }

    /// <summary>Gets the tunneling preview event that goes with a bubbling drag event.</summary>
    /// <param name="dragEvent">The bubbling drag event.</param>
    /// <returns>The preview event.</returns>
    private static RoutedEvent PreviewOf(RoutedEvent dragEvent)
    {
        if (ReferenceEquals(dragEvent, DragDrop.DragEnterEvent))
        {
            return DragDrop.PreviewDragEnterEvent;
        }

        if (ReferenceEquals(dragEvent, DragDrop.DragOverEvent))
        {
            return DragDrop.PreviewDragOverEvent;
        }

        return ReferenceEquals(dragEvent, DragDrop.DragLeaveEvent) ? DragDrop.PreviewDragLeaveEvent : DragDrop.PreviewDropEvent;
    }

    /// <summary>Checks whether a newer hover owns feedback on an element in its route.</summary>
    /// <param name="element">The feedback owner to check.</param>
    /// <returns>Whether the element is in the newer hover's route.</returns>
    private bool HasFeedbackOn(DependencyObject element)
    {
        HashSet<DependencyObject> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        for (var current = _feedbackTarget ?? _lastTarget; current is not null && visited.Add(current); current = RoutedEventRouteEntry.GetDragFeedbackParent(current))
        {
            if (ReferenceEquals(current, element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Raises the leave event on the previous element and the enter event on the new one.</summary>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="effects">The effect of the drag.</param>
    /// <param name="target">The new element.</param>
    /// <param name="targetPoint">The pointer position in the coordinates of the new element.</param>
    private void EnterOther(DragDropKeyStates keyStates, ref DragDropEffects effects, DependencyObject target, Point targetPoint)
    {
        try
        {
            if (_lastTarget is not null)
            {
                RaiseDragEvent(DragDrop.DragLeaveEvent, keyStates, ref effects, _lastTarget, targetPoint);
            }

            RaiseDragEvent(DragDrop.DragEnterEvent, keyStates, ref effects, target, targetPoint);
        }
        finally
        {
            _lastTarget = target;
        }
    }

    /// <summary>Raises the leave event on the previous element when the pointer is no longer over an element that accepts drops.</summary>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="effects">The effect of the drag.</param>
    /// <param name="targetPoint">The pointer position.</param>
    private void LeaveLastTarget(DragDropKeyStates keyStates, ref DragDropEffects effects, Point targetPoint)
    {
        try
        {
            if (_lastTarget is not null)
            {
                RaiseDragEvent(DragDrop.DragLeaveEvent, keyStates, ref effects, _lastTarget, targetPoint);
            }
        }
        finally
        {
            _lastTarget = null;
        }
    }

    /// <summary>Raises a drag event and its preview on an element, then applies the default effect when nothing handled it.</summary>
    /// <param name="dragEvent">The bubbling drag event.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="effects">On input the effects the source allows; on return the effect the target applies.</param>
    /// <param name="target">The element that receives the event.</param>
    /// <param name="targetPoint">The pointer position in the coordinates of the element.</param>
    private void RaiseDragEvent(RoutedEvent dragEvent, DragDropKeyStates keyStates, ref DragDropEffects effects, DependencyObject target, Point targetPoint)
    {
        if (ReferenceEquals(dragEvent, DragDrop.DragEnterEvent) || ReferenceEquals(dragEvent, DragDrop.DragOverEvent))
        {
            _feedbackTarget = target;
            _ = _feedbackTargets.Add(target);
        }

        var args = new DragEventArgs(_dataObject, keyStates, effects, target, targetPoint)
        {
            RoutedEvent = PreviewOf(dragEvent),
            CanUpdateNativeFeedback = CanUpdateNativeFeedback,
        };
        DragDrop.RaiseOn(target, args);
        if (!args.Handled)
        {
            args.RoutedEvent = dragEvent;
            DragDrop.RaiseOn(target, args);
        }

        if (!args.Handled && (ReferenceEquals(dragEvent, DragDrop.DragEnterEvent) || ReferenceEquals(dragEvent, DragDrop.DragOverEvent)))
        {
            OnDefaultDragOver(args);
        }

        effects = args.Effects;
    }
}

#nullable restore annotations
