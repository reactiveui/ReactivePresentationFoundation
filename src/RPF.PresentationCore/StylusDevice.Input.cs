// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Holds the input state that a host updates as it reports pen and touch events.</summary>
public sealed partial class StylusDevice
{
    /// <summary>Stores the stylus that is currently in range on this thread.</summary>
    [ThreadStatic]
    private static StylusDevice _current;

    /// <summary>Stores the elements the stylus is over, deepest first.</summary>
    private List<DependencyObject> _overChain = [];

    /// <summary>Stores the elements that are within the captured element, deepest first.</summary>
    private List<DependencyObject> _captureChain = [];

    /// <summary>Gets the stylus that is currently in range on this thread, or null when none is.</summary>
    internal static StylusDevice Current => _current;

    /// <summary>Gets the description of the points the stylus reports.</summary>
    internal StylusPointDescription PointDescription { get; init; }

    /// <summary>Gets whether the stylus touches the surface.</summary>
    internal bool IsDown => _isDown;

    /// <summary>Gets the root element that receives the input of the stylus.</summary>
    internal UIElement Root => _root;

    /// <summary>Gets the position relative to the root element.</summary>
    internal Point RootPosition => _rootPosition;

    /// <summary>Gets the stylus points of the latest event relative to the root element.</summary>
    internal StylusPointCollection RootPoints => _points;

    /// <summary>Gets or sets the number of consecutive taps that ended at the current position.</summary>
    internal int TapCount { get; set; }

    /// <summary>Gets the elements the stylus is over, deepest first.</summary>
    internal IReadOnlyList<DependencyObject> OverChain => _overChain;

    /// <summary>Routes a stylus event to an element through the input manager so the monitors of the input pipeline see it.</summary>
    /// <param name="args">The event data.</param>
    /// <param name="target">The element the event goes to.</param>
    /// <returns>Whether a handler handled the event.</returns>
    internal static bool Stage(StylusEventArgs args, IInputElement target)
    {
        args.Source = target;
        _ = InputManager.Current.ProcessInput(args);
        return args.Handled;
    }

    /// <summary>Records the latest event of the stylus.</summary>
    /// <param name="root">The root element that receives the input.</param>
    /// <param name="position">The position relative to the root element.</param>
    /// <param name="points">The stylus points of the event relative to the root element.</param>
    /// <param name="inverted">Whether the eraser end is the active end.</param>
    internal void Update(UIElement root, Point position, StylusPointCollection points, bool inverted)
    {
        _root = root;
        _rootPosition = position;
        _points = points;
        _inverted = inverted;
    }

    /// <summary>Replaces the stylus points of the latest event, which is how a plug-in changes the points.</summary>
    /// <param name="points">The stylus points relative to the root element.</param>
    internal void ReplacePoints(StylusPointCollection points)
    {
        _points = points;
        if (points.Count == 0)
        {
            return;
        }

        _rootPosition = new(points[points.Count - 1].X, points[points.Count - 1].Y);
    }

    /// <summary>Records whether the stylus is in range and makes it the current stylus while it is.</summary>
    /// <param name="inRange">Whether the stylus is in range.</param>
    internal void SetRange(bool inRange)
    {
        _inRange = inRange;
        if (inRange)
        {
            _current = this;
        }
        else if (ReferenceEquals(_current, this))
        {
            _current = null;
        }
    }

    /// <summary>Records whether the stylus touches the surface.</summary>
    /// <param name="isDown">Whether the stylus touches the surface.</param>
    internal void SetDown(bool isDown)
    {
        _isDown = isDown;
        _ = SetButton(StylusPointPropertyIds.TipButton, isDown);
    }

    /// <summary>Records the state of a button of the stylus.</summary>
    /// <param name="buttonGuid">The identifier of the button.</param>
    /// <param name="isDown">Whether the button is down.</param>
    /// <returns>The button when its state changed, otherwise null.</returns>
    internal StylusButton SetButton(Guid buttonGuid, bool isDown)
    {
        var button = StylusButtons.GetStylusButtonByGuid(buttonGuid);
        var state = isDown ? StylusButtonState.Down : StylusButtonState.Up;
        if (button is null || button.StylusButtonState == state)
        {
            return null;
        }

        button.StylusButtonState = state;
        return button;
    }

    /// <summary>Changes the element the stylus is over, updating the over properties and raising enter and leave.</summary>
    /// <param name="newOver">The element under the stylus, or null.</param>
    /// <param name="timestamp">The time of the change.</param>
    internal void ChangeOver(IInputElement newOver, int timestamp)
    {
        if (ReferenceEquals(newOver, _over))
        {
            return;
        }

        var previous = _over;
        _over = newOver;
        PointerStateProperties.Set(previous, PointerStateProperties.State.StylusDirectlyOver, false);
        PointerStateProperties.Set(newOver, PointerStateProperties.State.StylusDirectlyOver, true);
        var previousChain = _overChain;
        var currentChain = MouseGeometry.HoverChain(newOver);
        _overChain = currentChain;
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!currentChain.Contains(previousChain[index]))
            {
                PointerStateProperties.Set(previousChain[index], PointerStateProperties.State.StylusOver, false);
                RaiseDirect(previousChain[index], Stylus.StylusLeaveEvent, timestamp);
            }
        }

        for (var index = currentChain.Count - 1; index >= 0; index--)
        {
            if (!previousChain.Contains(currentChain[index]))
            {
                PointerStateProperties.Set(currentChain[index], PointerStateProperties.State.StylusOver, true);
                RaiseDirect(currentChain[index], Stylus.StylusEnterEvent, timestamp);
            }
        }
    }

    /// <summary>Changes the captured element, updating the capture properties and raising the capture events.</summary>
    /// <param name="element">The element to capture to, or null.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <param name="timestamp">The time of the change.</param>
    internal void ChangeCapture(IInputElement element, CaptureMode captureMode, int timestamp)
    {
        _captureMode = captureMode;
        if (ReferenceEquals(element, _captured))
        {
            return;
        }

        var previous = _captured;
        _captured = element;

        // As WPF does, IsStylusCaptureWithin is updated first, so callbacks see the more common property already changed.
        var previousChain = _captureChain;
        var currentChain = MouseGeometry.HoverChain(element);
        _captureChain = currentChain;
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!currentChain.Contains(previousChain[index]))
            {
                PointerStateProperties.Set(previousChain[index], PointerStateProperties.State.StylusCaptureWithin, false);
            }
        }

        for (var index = 0; index < currentChain.Count; index++)
        {
            PointerStateProperties.Set(currentChain[index], PointerStateProperties.State.StylusCaptureWithin, true);
        }

        PointerStateProperties.Set(previous, PointerStateProperties.State.StylusCaptured, false);
        PointerStateProperties.Set(element, PointerStateProperties.State.StylusCaptured, true);

        if (previous is not null)
        {
            _ = Stage(new(this, timestamp) { RoutedEvent = Stylus.LostStylusCaptureEvent }, previous);
        }

        if (element is not null)
        {
            _ = Stage(new(this, timestamp) { RoutedEvent = Stylus.GotStylusCaptureEvent }, element);
        }

        if (_inRange)
        {
            RefreshOver(timestamp);
        }
    }

    /// <summary>Moves the element under the stylus to the element that the stylus input goes to, at the last position of the stylus.</summary>
    /// <param name="timestamp">The time of the change.</param>
    internal void RefreshOver(int timestamp)
    {
        if (_root is null)
        {
            return;
        }

        ChangeOver(FindTarget(), timestamp);
    }

    /// <summary>
    /// Finds the element that input goes to at the last position of the stylus. Without a capture it is the element under the stylus;
    /// element capture sends all input to the captured element; sub tree capture sends it to the enabled element under the stylus
    /// when that element is inside the captured sub tree, and to the captured element otherwise, as the mouse does.
    /// </summary>
    /// <returns>The element, or the root element when the stylus is over none.</returns>
    internal IInputElement FindTarget()
    {
        if (_captured is null || _captureMode == CaptureMode.None)
        {
            return _root.InputHitTest(_rootPosition) ?? _root;
        }

        if (_captureMode != CaptureMode.SubTree)
        {
            return _captured;
        }

        var hit = MouseDevice.EnabledHit(_root, _rootPosition);
        return hit is not null && MouseDevice.IsInputDescendantOrSelf(_captured, hit) ? hit : _captured;
    }

    /// <summary>Follows a change of the mouse capture, which is how an element that captures the mouse while handling a promoted event captures the stylus.</summary>
    /// <param name="timestamp">The time of the change.</param>
    internal void SyncCaptureFromMouse(int timestamp)
    {
        if (!_inRange)
        {
            return;
        }

        var captured = Mouse.Captured;
        if (ReferenceEquals(captured, _captured))
        {
            return;
        }

        ChangeCapture(captured, captured is null ? CaptureMode.None : Mouse.PrimaryDevice.CaptureMode, timestamp);
    }

    /// <summary>Clears the state of a stylus that is no longer part of its tablet.</summary>
    internal void Retire()
    {
        ChangeCapture(null, CaptureMode.None, Environment.TickCount);
        ChangeOver(null, Environment.TickCount);
        SetRange(false);
        _isDown = false;
        _root = null;
        _points = null;
    }

    /// <summary>Validates the arguments of a capture request and turns a release into the mode that releases.</summary>
    /// <param name="element">The element to capture to; set to null when the mode releases.</param>
    /// <param name="captureMode">The requested mode.</param>
    /// <returns>The mode to apply.</returns>
    /// <exception cref="ArgumentException">The element is not a UIElement, a ContentElement or a UIElement3D.</exception>
    /// <exception cref="InvalidEnumArgumentException">The capture mode is not one of the enumeration.</exception>
    private static CaptureMode NormalizeCapture(ref IInputElement element, CaptureMode captureMode)
    {
        if (captureMode is not (CaptureMode.None or CaptureMode.Element or CaptureMode.SubTree))
        {
            throw new InvalidEnumArgumentException(nameof(captureMode), (int)captureMode, typeof(CaptureMode));
        }

        if (element is not null && element is not (UIElement or ContentElement or UIElement3D))
        {
            throw new ArgumentException("The element must be a UIElement, a ContentElement or a UIElement3D.", nameof(element));
        }

        if (element is not null && captureMode != CaptureMode.None)
        {
            return captureMode;
        }

        element = null;
        return CaptureMode.None;
    }

    /// <summary>Checks that an element can be captured: it must be enabled and, for visual elements, visible.</summary>
    /// <param name="element">The element, or null to release the capture.</param>
    /// <returns>Whether the element can be captured.</returns>
    private static bool CanCapture(IInputElement element) => element switch
    {
        null => true,
        UIElement visual => visual.IsEnabled && visual.Visibility == Visibility.Visible,
        UIElement3D visual3D => visual3D.IsEnabled && visual3D.Visibility == Visibility.Visible,
        ContentElement content => content.IsEnabled,
        _ => false,
    };

    /// <summary>Raises a direct enter or leave event on one element.</summary>
    /// <param name="element">The element entered or left.</param>
    /// <param name="routedEvent">The enter or leave event.</param>
    /// <param name="timestamp">The time of the change.</param>
    private void RaiseDirect(DependencyObject element, RoutedEvent routedEvent, int timestamp)
    {
        var args = new StylusEventArgs(this, timestamp) { RoutedEvent = routedEvent };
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
}

#nullable restore annotations
