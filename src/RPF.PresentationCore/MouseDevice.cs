// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a mouse device, its buttons, its capture and the element under the pointer.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract mouse device base whose implementation is supplied by the framework.")]
public abstract partial class MouseDevice : InputDevice
{
    /// <summary>The number of mouse buttons the device reports.</summary>
    private const int ButtonCount = 5;

    /// <summary>Stores the state of each button, indexed by button.</summary>
    private readonly MouseButtonState[] _buttons = new MouseButtonState[ButtonCount];

    /// <summary>Stores the element that captured the mouse.</summary>
    private IInputElement _captured;

    /// <summary>Stores the element directly under the pointer.</summary>
    private IInputElement _directlyOver;

    /// <summary>Stores whether a synchronize after layout is queued, so that one layout pass or many cause one hit test.</summary>
    private bool _synchronizePosted;

    /// <summary>Stores the element that most recently received mouse input.</summary>
    private IInputElement _target;

    /// <summary>Stores the deepest element under the pointer, which a platform window found by hit testing, or null.</summary>
    private IInputElement _cursorTarget;

    /// <summary>Stores the cursor that overrides the cursors of elements.</summary>
    private Cursor _overrideCursor;

    /// <summary>Stores the top of the visual tree the pointer was last over, which a tree change is checked against.</summary>
    private Visual _hoverRoot;

    /// <summary>Stores the pointer position in the coordinates of the top of the visual tree.</summary>
    private Point _rootPosition;

    /// <summary>Stores the elements the pointer is over, deepest first, as they were when the pointer entered the deepest one.</summary>
    private List<DependencyObject> _hoverChain = [];

    /// <summary>Initializes a new instance of the <see cref="MouseDevice"/> class.</summary>
    internal MouseDevice()
    {
    }

    /// <summary>Gets the presentation source that presents the element under the pointer.</summary>
    public override PresentationSource ActiveSource
    {
        get
        {
            if (_providerSourceTrackingStarted)
            {
                return _activeCaptureSource;
            }

            var source = LastSource;
            return source is null ? null : PresentationSource.FromVisual(source);
        }
    }

    /// <summary>Gets the element that captured the mouse, or null when there is no capture.</summary>
    public IInputElement Captured => _providerCaptureInProgress ? null : _captured;

    /// <summary>Gets the element directly under the pointer.</summary>
    public IInputElement DirectlyOver => _directlyOver;

    /// <summary>Gets the left button state.</summary>
    public MouseButtonState LeftButton => _buttons[ButtonIndex(MouseButton.Left)];

    /// <summary>Gets the middle button state.</summary>
    public MouseButtonState MiddleButton => _buttons[ButtonIndex(MouseButton.Middle)];

    /// <summary>Gets the right button state.</summary>
    public MouseButtonState RightButton => _buttons[ButtonIndex(MouseButton.Right)];

    /// <summary>Gets the state of the first extra button.</summary>
    public MouseButtonState XButton1 => _buttons[ButtonIndex(MouseButton.XButton1)];

    /// <summary>Gets the state of the second extra button.</summary>
    public MouseButtonState XButton2 => _buttons[ButtonIndex(MouseButton.XButton2)];

    /// <summary>Gets or sets the cursor that overrides the cursors of elements.</summary>
    public Cursor OverrideCursor
    {
        get => _overrideCursor;
        set
        {
            _overrideCursor = value;
            _ = UpdateCursorPrivate();
        }
    }

    /// <summary>Gets the element that most recently received mouse input.</summary>
    public override IInputElement Target => _target;

    /// <summary>Gets the element that most recently received the pointer.</summary>
    internal UIElement LastSource { get; private set; }

    /// <summary>Gets the mode of the current capture.</summary>
    internal CaptureMode CaptureMode { get; private set; }

    /// <summary>Gets the element-local position of the pointer on the last recorded event.</summary>
    internal Point LastLocalPosition { get; private set; }

    /// <summary>Gets the cursor most recently requested with SetCursor.</summary>
    internal Cursor CurrentCursor { get; private set; }

    /// <summary>Captures the mouse to an element.</summary>
    /// <param name="element">The element to capture the mouse to, or null to release the capture.</param>
    /// <returns>Whether the capture was applied.</returns>
    public bool Capture(IInputElement element) => Capture(element, CaptureMode.Element);

    /// <summary>Captures the mouse to an element in the given mode.</summary>
    /// <param name="element">The element to capture the mouse to, or null to release the capture.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>Whether the capture was applied.</returns>
    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        if (TryProviderCapture(element, captureMode, out var providerResult))
        {
            return providerResult;
        }

        var previous = _captured;
        _captured = captureMode == CaptureMode.None ? null : element;
        CaptureMode = _captured is null ? CaptureMode.None : captureMode;
        if (ReferenceEquals(previous, _captured))
        {
            return true;
        }

        ApplyCaptureState(previous, _captured);
        RaiseCaptureEvent(previous, Mouse.LostMouseCaptureEvent);
        RaiseCaptureEvent(_captured, Mouse.GotMouseCaptureEvent);
        SynchronizeOver();
        return true;
    }

    /// <summary>Gets the pointer position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    /// <exception cref="InvalidOperationException">No pointer position has been recorded.</exception>
    public Point GetPosition(IInputElement relativeTo)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        return MouseGeometry.Transform(RequireSource(), LastLocalPosition, relativeTo);
    }

    /// <summary>Requests a cursor for the pointer, which applies to the whole desktop.</summary>
    /// <param name="cursor">The cursor to show, or null to hide the cursor. The override cursor replaces it when one is set.</param>
    /// <returns>Whether the window under the pointer applied the cursor.</returns>
    public bool SetCursor(Cursor cursor)
    {
        cursor = _overrideCursor ?? cursor ?? Cursors.None;
        CurrentCursor = cursor;
        var source = LastSource is null ? null : PresentationSource.FromVisual(LastSource);
        return source?.SetCursor(cursor) == true;
    }

    /// <summary>Asks the elements under the pointer again, so that content elements that changed or lost the capture take their mouse over state.</summary>
    public void Synchronize() => SynchronizeOver();

    /// <summary>Asks the element under the pointer for its cursor and shows it.</summary>
    public void UpdateCursor() => _ = UpdateCursorPrivate();

    /// <summary>Records the deepest element under the pointer, so that the cursor is queried from it again later.</summary>
    /// <param name="target">The element, or null.</param>
    internal void RecordCursorTarget(IInputElement target) => _cursorTarget = target;

    /// <summary>Asks an element for its cursor with a query cursor event and shows the answer.</summary>
    /// <param name="target">The element the pointer is over, or the element that captured the mouse.</param>
    /// <returns>Whether an element handled the query.</returns>
    internal bool QueryCursorOver(IInputElement target)
    {
        var cursor = ResolveCursor(target, out var handled);
        _ = SetCursor(cursor);
        return handled;
    }

    /// <summary>Asks an element for its cursor with a query cursor event, without showing the answer.</summary>
    /// <param name="target">The element the pointer is over, or the element that captured the mouse.</param>
    /// <param name="handled">Whether an element handled the query.</param>
    /// <returns>The cursor to show, which is the override cursor when one is set.</returns>
    internal Cursor ResolveCursor(IInputElement target, out bool handled)
    {
        var query = new QueryCursorEventArgs(this, Environment.TickCount) { RoutedEvent = Mouse.QueryCursorEvent, Cursor = Cursors.Arrow };
        if (target is UIElement element)
        {
            element.RaiseEvent(query);
        }
        else if (target is ContentElement content)
        {
            content.RaiseEvent(query);
        }
        else if (target is UIElement3D visual3D)
        {
            visual3D.RaiseEvent(query);
        }

        handled = query.Handled;
        return _overrideCursor ?? query.Cursor ?? Cursors.None;
    }

    /// <summary>Gets the state of a mouse button for the framework's event data.</summary>
    /// <param name="mouseButton">The button.</param>
    /// <returns>The button state.</returns>
    internal MouseButtonState ButtonStateOf(MouseButton mouseButton) => GetButtonState(mouseButton);

    /// <summary>Records the element that received the pointer and its element-local position.</summary>
    /// <param name="source">The element that received the pointer.</param>
    /// <param name="localPosition">The element-local position.</param>
    internal void RecordPointer(UIElement source, Point localPosition) => RecordPointer(source, source, source, localPosition);

    /// <summary>Records the element that receives the pointer events, the element the pointer is over and the position of the pointer.</summary>
    /// <param name="target">The element that receives the events, which is the element under the pointer unless the mouse is captured.</param>
    /// <param name="over">The element the pointer is directly over, or null when it is over none.</param>
    /// <param name="host">The visual element the position is local to.</param>
    /// <param name="hostPosition">The position of the pointer in the coordinates of the host.</param>
    internal void RecordPointer(IInputElement target, IInputElement over, UIElement host, Point hostPosition)
    {
        RecordPortableCaptureSource(host);
        var previous = _directlyOver;
        LastSource = host;
        LastLocalPosition = hostPosition;
        _directlyOver = over;
        _cursorTarget = null;
        _target = target;
        _hoverRoot = MouseGeometry.TopVisual(host);
        _rootPosition = MouseGeometry.ToRoot(host, hostPosition);
        RecordHistory(_hoverRoot, _rootPosition);
        if (ReferenceEquals(previous, over))
        {
            return;
        }

        RaiseHoverChange(previous, over);
    }

    /// <summary>Sets the state of a mouse button.</summary>
    /// <param name="mouseButton">The button.</param>
    /// <param name="state">The new state.</param>
    internal void SetButtonState(MouseButton mouseButton, MouseButtonState state) => _buttons[ButtonIndex(mouseButton)] = state;

    /// <summary>Gets the pointer position in the coordinates of the window that received it.</summary>
    /// <returns>The client position.</returns>
    protected Point GetClientPosition() => MouseGeometry.ToRoot(RequireSource(), LastLocalPosition);

    /// <summary>Gets the pointer position in the coordinates of a presentation source.</summary>
    /// <param name="presentationSource">The presentation source.</param>
    /// <returns>The client position.</returns>
    protected Point GetClientPosition(PresentationSource presentationSource)
    {
        ArgumentNullException.ThrowIfNull(presentationSource);
        return GetClientPosition();
    }

    /// <summary>Gets the pointer position in screen coordinates.</summary>
    /// <returns>The screen position, which is the window position until the platform reports screen coordinates.</returns>
    protected Point GetScreenPosition() => GetClientPosition();

    /// <summary>Gets the state of a mouse button.</summary>
    /// <param name="mouseButton">The button.</param>
    /// <returns>The button state.</returns>
    protected MouseButtonState GetButtonState(MouseButton mouseButton) => _buttons[ButtonIndex(mouseButton)];

    /// <summary>Publishes the capture state of the elements that lost and gained the mouse.</summary>
    /// <param name="previous">The element that had the capture, or null.</param>
    /// <param name="current">The element that now has the capture, or null.</param>
    private static void ApplyCaptureState(IInputElement previous, IInputElement current)
    {
        var previousChain = CaptureChain(previous);
        var currentChain = CaptureChain(current);
        SetCaptured(previous, false);
        SetCaptured(current, true);
        for (var index = 0; index < previousChain.Count; index++)
        {
            if (!currentChain.Contains(previousChain[index]))
            {
                SetCaptureWithin(previousChain[index], false);
            }
        }

        for (var index = 0; index < currentChain.Count; index++)
        {
            if (!previousChain.Contains(currentChain[index]))
            {
                SetCaptureWithin(currentChain[index], true);
            }
        }
    }

    /// <summary>Publishes whether the mouse is captured by an element or by an element inside it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether the capture is within the element.</param>
    private static void SetCaptureWithin(DependencyObject element, bool value)
    {
        if (element is UIElement visual)
        {
            visual.SetMouseCaptureWithin(value);
        }
        else if (element is ContentElement content)
        {
            content.SetMouseCaptureWithin(value);
        }
    }

    /// <summary>Lists the elements that report the capture within them: the captured element, its content parents and the visual elements above.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>The chain of elements, deepest first.</returns>
    private static List<DependencyObject> CaptureChain(IInputElement element) => element is UIElement3D ? [] : MouseGeometry.HoverChain(element);

    /// <summary>Publishes the capture state of an element that supports it.</summary>
    /// <param name="element">The element, or null.</param>
    /// <param name="captured">Whether the element has captured the mouse.</param>
    private static void SetCaptured(IInputElement element, bool captured)
    {
        if (element is UIElement visual)
        {
            visual.SetMouseCaptured(captured);
        }
        else if (element is ContentElement content)
        {
            content.SetMouseCaptured(captured);
        }
        else if (element is UIElement3D visual3D)
        {
            visual3D.SetMouseCaptured(captured);
        }
    }

    /// <summary>Maps a mouse button to its slot in the button state storage.</summary>
    /// <param name="mouseButton">The button.</param>
    /// <returns>The slot index.</returns>
    private static int ButtonIndex(MouseButton mouseButton) => (uint)mouseButton <= (uint)MouseButton.XButton2
        ? (int)mouseButton
        : throw new ArgumentOutOfRangeException(nameof(mouseButton));

    /// <summary>Raises a direct hover event on one element.</summary>
    /// <param name="element">The element entered or left.</param>
    /// <param name="routedEvent">The hover event.</param>
    private void RaiseHoverEvent(DependencyObject element, RoutedEvent routedEvent)
    {
        var args = new MouseEventArgs(this, Environment.TickCount, StylusPromotion.Current) { RoutedEvent = routedEvent };
        if (element is UIElement visual)
        {
            visual.RaiseEvent(args);
            return;
        }

        (element as ContentElement)?.RaiseEvent(args);
    }

    /// <summary>Raises a capture change on an element that can receive routed events.</summary>
    /// <param name="element">The element whose capture changed, or null.</param>
    /// <param name="routedEvent">The capture event to raise.</param>
    private void RaiseCaptureEvent(IInputElement element, RoutedEvent routedEvent)
    {
        var args = new MouseEventArgs(this, Environment.TickCount, StylusPromotion.Current) { RoutedEvent = routedEvent };
        if (element is UIElement target)
        {
            target.RaiseEvent(args);
            return;
        }

        if (element is UIElement3D target3D)
        {
            target3D.RaiseEvent(args);
            return;
        }

        (element as ContentElement)?.RaiseEvent(args);
    }

    /// <summary>Queries the cursor of the element that captured the mouse, or of the element under the pointer.</summary>
    /// <returns>Whether an element handled the query.</returns>
    private bool UpdateCursorPrivate() => QueryCursorOver(_captured ?? _cursorTarget ?? _directlyOver);

    /// <summary>Gets the recorded source, failing when no pointer has produced input yet.</summary>
    /// <returns>The source element.</returns>
    private UIElement RequireSource() => LastSource ?? throw new InvalidOperationException("No pointer position has been recorded.");
}

#nullable restore annotations
