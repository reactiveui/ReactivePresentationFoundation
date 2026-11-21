// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs.
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Moves the window when a manipulation reaches a boundary that nothing inside the window handled.</summary>
public partial class Window
{
    /// <summary>The position of the native window before the panning feedback moved it, or NaN while there is no feedback.</summary>
    private Point _prePanningLocation = new(double.NaN, double.NaN);

    /// <summary>The element whose manipulation is giving feedback, held weakly.</summary>
    private WeakReference? _currentPanningTarget;

    /// <summary>Moves the window by the part of the translation that the content could not use; the window returns when the manipulation ends.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnManipulationBoundaryFeedback(ManipulationBoundaryFeedbackEventArgs e)
    {
        base.OnManipulationBoundaryFeedback(e);
        if (!IsUnderSamePresentationSource(e.OriginalSource as DependencyObject) || e.Handled)
        {
            return;
        }

        if (_host is IWindowPlacementHost host && IsNewPanningTarget(e.OriginalSource) && host.TryGetNativeBounds(out var bounds))
        {
            _prePanningLocation = bounds.TopLeft;
        }

        UpdatePanningFeedback(e.BoundaryFeedback.Translation, e.OriginalSource);
        e.CompensateForBoundaryFeedback = CompensateForPanningFeedback;
    }

    /// <summary>Registers the class handlers that return the window to its position when a manipulation ends or turns into inertia.</summary>
    private static void RegisterPanningFeedbackHandlers()
    {
        EventManager.RegisterClassHandler(typeof(Window), ManipulationCompletedEvent, new EventHandler<ManipulationCompletedEventArgs>(OnStaticManipulationCompleted), true);
        EventManager.RegisterClassHandler(typeof(Window), ManipulationInertiaStartingEvent, new EventHandler<ManipulationInertiaStartingEventArgs>(OnStaticManipulationInertiaStarting), true);
    }

    /// <summary>Returns the window to its position when the manipulation turns into inertia.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The event data.</param>
    private static void OnStaticManipulationInertiaStarting(object? sender, ManipulationInertiaStartingEventArgs e) =>
        (sender as Window)?.EndPanningFeedback();

    /// <summary>Returns the window to its position when the manipulation completed.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The event data.</param>
    private static void OnStaticManipulationCompleted(object? sender, ManipulationCompletedEventArgs e) =>
        (sender as Window)?.EndPanningFeedback();

    /// <summary>Checks whether an element is presented by the same presentation source as this window.</summary>
    /// <param name="element">The element, which is usually the original source of an event.</param>
    /// <returns>Whether both are presented by the same source.</returns>
    private bool IsUnderSamePresentationSource(DependencyObject? element)
    {
        var source = element is Visual visual ? PresentationSource.FromVisual(visual) : null;
        return source is not null && ReferenceEquals(source, PresentationSource.FromVisual(this));
    }

    /// <summary>Checks whether the feedback is not yet given for the source of a boundary feedback event.</summary>
    /// <param name="originalSource">The original source of the event.</param>
    /// <returns>Whether the feedback of this source starts now.</returns>
    private bool IsNewPanningTarget(object originalSource) =>
        _currentPanningTarget is not { IsAlive: true } target || !ReferenceEquals(target.Target, originalSource);

    /// <summary>Moves the window by the overpan offset, for one source of feedback at a time.</summary>
    /// <param name="totalOverpanOffset">The part of the translation that the content could not use.</param>
    /// <param name="originalSource">The source of the boundary feedback event.</param>
    private void UpdatePanningFeedback(Vector totalOverpanOffset, object originalSource)
    {
        if (_currentPanningTarget is { IsAlive: false })
        {
            EndPanningFeedback();
        }

        _currentPanningTarget ??= new(originalSource);
        if (!ReferenceEquals(_currentPanningTarget.Target, originalSource) || double.IsNaN(_prePanningLocation.X) || _host is not IWindowPlacementHost host)
        {
            return;
        }

        var position = new Point(_prePanningLocation.X + totalOverpanOffset.X, _prePanningLocation.Y + totalOverpanOffset.Y);
        host.SetNativePosition(position.X, position.Y);
        _lastNativePosition = position;
    }

    /// <summary>Returns the window to the position it had before the panning feedback moved it.</summary>
    private void EndPanningFeedback()
    {
        if (!double.IsNaN(_prePanningLocation.X) && _host is IWindowPlacementHost host)
        {
            host.SetNativePosition(_prePanningLocation.X, _prePanningLocation.Y);
            _lastNativePosition = _prePanningLocation;
        }

        _currentPanningTarget = null;
        _prePanningLocation = new(double.NaN, double.NaN);
    }

    /// <summary>Moves a point of the manipulation back into the coordinates it had before the window moved.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The point in the coordinates before the panning feedback.</returns>
    private Point CompensateForPanningFeedback(Point point)
    {
        if (double.IsNaN(_prePanningLocation.X) || double.IsNaN(_prePanningLocation.Y))
        {
            return point;
        }

        return _host is IWindowPlacementHost host && host.TryGetNativeBounds(out var bounds)
            ? new(point.X - (_prePanningLocation.X - bounds.X), point.Y - (_prePanningLocation.Y - bounds.Y))
            : point;
    }
}
