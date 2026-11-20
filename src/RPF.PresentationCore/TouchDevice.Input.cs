// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Holds the over and capture tracking of touch devices and routes their touch events.</summary>
public abstract partial class TouchDevice
{
    /// <summary>Describes how a touch device relates to an element.</summary>
    internal enum TouchRelation
    {
        /// <summary>The device captured the element.</summary>
        Captured,

        /// <summary>The device captured the element or one of its descendants.</summary>
        CapturedWithin,

        /// <summary>The contact is over the element or one of its descendants.</summary>
        Over,

        /// <summary>The contact is directly over the element.</summary>
        DirectlyOver,
    }

    /// <summary>Gets whether the contact touches the surface.</summary>
    internal bool IsDown => _isDown;

    /// <summary>Gets the elements the contact is over, deepest first.</summary>
    internal IReadOnlyList<DependencyObject> OverChain => _overChain;

    /// <summary>Gets or sets whether a handler of the touch frame event suspended the promotion of this contact to the mouse until it goes up.</summary>
    internal bool MousePromotionSuspended { get; set; }

    /// <summary>Gets whether the device is a manipulator of an element, which keeps the touch from being promoted to the mouse.</summary>
    internal bool PromotingToManipulation { get; private set; }

    /// <summary>Checks whether an element can be captured, as WPF does: a visual element must be enabled and visible, and a content element must be enabled.</summary>
    /// <param name="element">The element, or null to release the capture.</param>
    /// <returns>Whether the element can be captured.</returns>
    private static bool CanCapture(IInputElement element) => element switch
    {
        null => true,
        UIElement visual => visual.IsEnabled && visual.IsVisible,
        UIElement3D visual3D => visual3D.IsEnabled && visual3D.IsVisible,
        ContentElement content => content.IsEnabled,
        _ => false,
    };

    /// <summary>Checks whether an element is the container or lies within it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="container">The container.</param>
    /// <returns>Whether the element is within the container.</returns>
    private static bool IsWithin(DependencyObject element, DependencyObject container)
    {
        var chain = MouseGeometry.HoverChain(element as IInputElement);
        return container is not null && chain.Contains(container);
    }

    /// <summary>Reports the contacts of every active touch device to the subscribers of the touch frame event.</summary>
    private static void ReportFrame()
    {
        if (!Touch.HasFrameSubscribers || _activeDevices is null)
        {
            return;
        }

        var points = new TouchPointCollection();
        var first = default(TouchDevice);
        foreach (var device in _activeDevices)
        {
            first ??= device;
            if (device.TryGetFramePoint(out var point))
            {
                points.Add(point);
            }
        }

        var frame = new TouchFrameEventArgs(Environment.TickCount, points);
        Touch.ReportFrame(frame);
        if (!frame.MousePromotionSuspended || first is null)
        {
            return;
        }

        first.MousePromotionSuspended = true;
    }

    /// <summary>Checks whether the device has the given relation to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="relation">The relation.</param>
    /// <returns>Whether the device has the relation to the element.</returns>
    private bool Matches(DependencyObject element, TouchRelation relation) => relation switch
    {
        TouchRelation.Captured => ReferenceEquals(_captured, element),
        TouchRelation.CapturedWithin => _captureChain.Contains(element),
        TouchRelation.Over => _overChain.Contains(element),
        _ => ReferenceEquals(_directlyOver, element),
    };

    /// <summary>Gets the point of the contact for the touch frame event.</summary>
    /// <param name="point">The point of the contact, relative to the root element.</param>
    /// <returns>Whether the device has a point.</returns>
    private bool TryGetFramePoint(out TouchPoint point)
    {
        point = IsActive ? GetTouchPoint(null) : null;
        return point is not null;
    }

    /// <summary>Applies a capture and publishes it through the capture properties and events.</summary>
    /// <param name="element">The element to capture to, or null.</param>
    /// <param name="captureMode">The capture mode.</param>
    private void ApplyCapture(IInputElement element, CaptureMode captureMode)
    {
        var previous = _captured;
        _captured = element;
        _captureMode = captureMode;
        WatchCapture(previous, false);
        WatchCapture(element, true);
        var previousChain = _captureChain;
        _captureChain = MouseGeometry.HoverChain(element);
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!_captureChain.Contains(previousChain[index]))
            {
                PointerStateProperties.Set(previousChain[index], PointerStateProperties.State.TouchCapturedWithin, AnyDevice(previousChain[index], TouchRelation.CapturedWithin));
            }
        }

        for (var index = 0; index < _captureChain.Count; index++)
        {
            PointerStateProperties.Set(_captureChain[index], PointerStateProperties.State.TouchCapturedWithin, true);
        }

        PointerStateProperties.Set(previous, PointerStateProperties.State.TouchCaptured, previous is DependencyObject old && AnyDevice(old, TouchRelation.Captured));
        PointerStateProperties.Set(element, PointerStateProperties.State.TouchCaptured, true);
        if (!RaiseCaptureEvent(previous, UIElement.LostTouchCaptureEvent))
        {
            PromoteMainToManipulation(UIElement.LostTouchCaptureEvent);
        }

        if (RaiseCaptureEvent(element, UIElement.GotTouchCaptureEvent))
        {
            return;
        }

        PromoteMainToManipulation(UIElement.GotTouchCaptureEvent);
    }

    /// <summary>Starts or stops watching the state of the captured element so the capture ends when the element cannot hold it any more.</summary>
    /// <param name="element">The element.</param>
    /// <param name="watch">Whether to start watching.</param>
    private void WatchCapture(IInputElement element, bool watch)
    {
        _reevaluateCapture ??= OnReevaluateCapture;
        if (element is UIElement visual)
        {
            if (watch)
            {
                visual.IsEnabledChanged += _reevaluateCapture;
                visual.IsVisibleChanged += _reevaluateCapture;
                visual.IsHitTestVisibleChanged += _reevaluateCapture;
            }
            else
            {
                visual.IsEnabledChanged -= _reevaluateCapture;
                visual.IsVisibleChanged -= _reevaluateCapture;
                visual.IsHitTestVisibleChanged -= _reevaluateCapture;
            }
        }
        else if (element is ContentElement content)
        {
            if (watch)
            {
                content.IsEnabledChanged += _reevaluateCapture;
            }
            else
            {
                content.IsEnabledChanged -= _reevaluateCapture;
            }
        }
    }

    /// <summary>Handles a change of the state of the captured element.</summary>
    /// <param name="sender">The captured element.</param>
    /// <param name="e">The change.</param>
    private void OnReevaluateCapture(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (CanCapture(_captured) && _captured is not (UIElement { IsHitTestVisible: false } or UIElement3D { IsHitTestVisible: false }))
        {
            return;
        }

        _ = Capture(null);
    }

    /// <summary>Raises a capture event on an element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <param name="routedEvent">The capture event.</param>
    /// <returns>Whether a handler handled the event, which is true when there is no element.</returns>
    private bool RaiseCaptureEvent(IInputElement element, RoutedEvent routedEvent)
    {
        if (element is null)
        {
            return true;
        }

        var args = new TouchEventArgs(this, Environment.TickCount) { RoutedEvent = routedEvent, Source = element };
        _ = InputManager.Current.ProcessInput(args);
        return args.Handled;
    }

    /// <summary>Checks whether any active device has a relation to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="relation">The relation.</param>
    /// <returns>Whether any active device has the relation.</returns>
    private bool AnyDevice(DependencyObject element, TouchRelation relation)
    {
        if (_activeDevices is null)
        {
            return false;
        }

        foreach (var device in _activeDevices)
        {
            if (device.Matches(element, relation))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the element under the contact: the captured element in element capture, and the hit element otherwise.</summary>
    /// <returns>The element under the contact, or null.</returns>
    private IInputElement HitTest()
    {
        if (_captureMode == CaptureMode.Element)
        {
            return _captured;
        }

        var root = GetHitTestRoot();
        if (root is null || !_isDown)
        {
            return _captureMode == CaptureMode.SubTree ? _captured : null;
        }

        var hit = root.InputHitTest(GetTouchPoint(null).Position);
        if (_captureMode != CaptureMode.SubTree)
        {
            return hit;
        }

        return IsWithin(hit as DependencyObject, _captured as DependencyObject) ? hit : _captured;
    }

    /// <summary>Finds the element under the contact again and publishes a change.</summary>
    private void UpdateDirectlyOver() => ChangeDirectlyOver(HitTest());

    /// <summary>Changes the element under the contact, updating the over properties and raising touch enter and leave.</summary>
    /// <param name="newOver">The element under the contact, or null.</param>
    private void ChangeDirectlyOver(IInputElement newOver)
    {
        if (ReferenceEquals(newOver, _directlyOver))
        {
            return;
        }

        var previous = _directlyOver;
        _directlyOver = newOver;
        var previousChain = _overChain;
        _overChain = MouseGeometry.HoverChain(newOver);
        PointerStateProperties.Set(previous, PointerStateProperties.State.TouchDirectlyOver, previous is DependencyObject old && AnyDevice(old, TouchRelation.DirectlyOver));
        PointerStateProperties.Set(newOver, PointerStateProperties.State.TouchDirectlyOver, true);
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!_overChain.Contains(previousChain[index]) && !AnyDevice(previousChain[index], TouchRelation.Over))
            {
                PointerStateProperties.Set(previousChain[index], PointerStateProperties.State.TouchOver, false);
                RaiseDirect(previousChain[index], UIElement.TouchLeaveEvent);
            }
        }

        for (var index = _overChain.Count - 1; index >= 0; index--)
        {
            if (!previousChain.Contains(_overChain[index]) && !AnyOtherDevice(_overChain[index], TouchRelation.Over))
            {
                PointerStateProperties.Set(_overChain[index], PointerStateProperties.State.TouchOver, true);
                RaiseDirect(_overChain[index], UIElement.TouchEnterEvent);
            }
        }
    }

    /// <summary>Checks whether any active device other than this one has a relation to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="relation">The relation.</param>
    /// <returns>Whether another active device has the relation.</returns>
    private bool AnyOtherDevice(DependencyObject element, TouchRelation relation)
    {
        if (_activeDevices is null)
        {
            return false;
        }

        foreach (var device in _activeDevices)
        {
            if (!ReferenceEquals(device, this) && device.Matches(element, relation))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Raises a direct touch enter or leave event on one element.</summary>
    /// <param name="element">The element entered or left.</param>
    /// <param name="routedEvent">The enter or leave event.</param>
    private void RaiseDirect(DependencyObject element, RoutedEvent routedEvent)
    {
        var args = new TouchEventArgs(this, Environment.TickCount) { RoutedEvent = routedEvent };
        if (element is UIElement visual)
        {
            visual.RaiseEvent(args);
        }
        else if (element is ContentElement content)
        {
            content.RaiseEvent(args);
        }
        else if (element is UIElement3D visual3D)
        {
            visual3D.RaiseEvent(args);
        }
    }

    /// <summary>Raises a preview event and, when it is not handled, its bubbling event on the target of the device.</summary>
    /// <param name="preview">The tunneling event.</param>
    /// <param name="main">The bubbling event.</param>
    /// <returns>Whether a handler handled the touch.</returns>
    private bool RaiseTouch(RoutedEvent preview, RoutedEvent main)
    {
        var target = Target;
        if (target is null)
        {
            return false;
        }

        var timestamp = Environment.TickCount;
        var previewArgs = new TouchEventArgs(this, timestamp) { RoutedEvent = preview, Source = target };
        _ = InputManager.Current.ProcessInput(previewArgs);
        if (previewArgs.Handled)
        {
            return true;
        }

        var mainArgs = new TouchEventArgs(this, timestamp) { RoutedEvent = main, Source = target };
        _ = InputManager.Current.ProcessInput(mainArgs);
        return mainArgs.Handled;
    }
}

#nullable restore annotations
