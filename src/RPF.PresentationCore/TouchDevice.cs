// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a touch device, its active contact and the element that receives its input.</summary>
public abstract partial class TouchDevice : InputDevice, IManipulator
{
    /// <summary>Stores the touch devices that are active on this thread, in the order they were activated.</summary>
    [ThreadStatic]
    private static List<TouchDevice> _activeDevices;

    /// <summary>Stores the element that captured the device.</summary>
    private IInputElement _captured;

    /// <summary>Stores the capture mode in effect.</summary>
    private CaptureMode _captureMode;

    /// <summary>Stores the element directly under the contact.</summary>
    private IInputElement _directlyOver;

    /// <summary>Stores the elements the contact is over, deepest first.</summary>
    private List<DependencyObject> _overChain = [];

    /// <summary>Stores the elements that are within the captured element, deepest first.</summary>
    private List<DependencyObject> _captureChain = [];

    /// <summary>Stores the presentation source assigned by the derived device.</summary>
    private PresentationSource _activeSource;

    /// <summary>Stores whether the contact touches the surface.</summary>
    private bool _isDown;

    /// <summary>Stores the element the device is a manipulator of, without keeping it alive.</summary>
    private WeakReference _manipulatingElement;

    /// <summary>Stores the handler that releases the capture when the captured element can no longer be captured.</summary>
    private DependencyPropertyChangedEventHandler _reevaluateCapture;

    /// <summary>Initializes a new instance of the <see cref="TouchDevice"/> class.</summary>
    /// <param name="id">The device identifier.</param>
    protected TouchDevice(int id)
    {
        Id = id;
    }

    /// <summary>Occurs when the device becomes active.</summary>
    public event EventHandler Activated;

    /// <summary>Occurs when the device becomes inactive.</summary>
    public event EventHandler Deactivated;

    /// <summary>Occurs when the device's contact changes.</summary>
    public event EventHandler Updated;

    /// <summary>Gets the presentation source that presents the element under the contact.</summary>
    public override PresentationSource ActiveSource
    {
        get
        {
            if (_activeSource is not null)
            {
                return _activeSource;
            }

            var visual = Target as Visual;
            return visual is null ? null : PresentationSource.FromVisual(visual);
        }
    }

    /// <summary>Gets the element that captured the device, or null when there is no capture.</summary>
    public IInputElement Captured => _captured;

    /// <summary>Gets the capture mode in effect.</summary>
    public CaptureMode CaptureMode => _captureMode;

    /// <summary>Gets the element directly under the contact.</summary>
    public IInputElement DirectlyOver => _directlyOver;

    /// <summary>Gets the device identifier.</summary>
    public int Id { get; }

    /// <summary>Gets whether the device has an active contact.</summary>
    public bool IsActive { get; internal set; }

    /// <summary>Gets the element that receives the device's input: the captured element, or the element under the contact.</summary>
    public override IInputElement Target => _captured ?? _directlyOver;

    /// <summary>Captures the device to an element.</summary>
    /// <param name="element">The element to capture the device to, or null to release the capture.</param>
    /// <returns>Whether the capture was applied.</returns>
    public bool Capture(IInputElement element) => Capture(element, CaptureMode.Element);

    /// <summary>Captures the device to an element in the given mode.</summary>
    /// <param name="element">The element to capture the device to, or null to release the capture.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>Whether the capture was applied, which requires an enabled and visible element.</returns>
    /// <exception cref="ArgumentException">The element is not a UIElement, a ContentElement or a UIElement3D.</exception>
    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        VerifyAccess();
        if (element is null || captureMode == CaptureMode.None)
        {
            element = null;
            captureMode = CaptureMode.None;
        }

        if (element is not null && element is not (UIElement or ContentElement or UIElement3D))
        {
            throw new ArgumentException("The element must be a UIElement, a ContentElement or a UIElement3D.", nameof(element));
        }

        if (ReferenceEquals(_captured, element))
        {
            _captureMode = captureMode;
            return true;
        }

        if (!CanCapture(element))
        {
            return false;
        }

        ApplyCapture(element, captureMode);
        OnCapture(element, captureMode);
        Synchronize();
        return true;
    }

    /// <summary>Gets the intermediate contact points for an element, in the order they were reported.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The intermediate contact points.</returns>
    public abstract TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo);

    /// <summary>Gets the current contact point for an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The current contact point.</returns>
    public abstract TouchPoint GetTouchPoint(IInputElement relativeTo);

    /// <summary>Synchronizes the element under the contact with the position of the contact.</summary>
    public void Synchronize()
    {
        if (!IsActive)
        {
            return;
        }

        UpdateDirectlyOver();
    }

    /// <summary>Gets the active touch devices that match a relation to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="relation">The relation the devices must have to the element.</param>
    /// <returns>The matching devices.</returns>
    internal static List<TouchDevice> FindDevices(DependencyObject element, TouchRelation relation)
    {
        var result = new List<TouchDevice>();
        if (_activeDevices is null)
        {
            return result;
        }

        foreach (var device in _activeDevices)
        {
            if (device.Matches(element, relation))
            {
                result.Add(device);
            }
        }

        return result;
    }

    /// <summary>Raises the activated notification.</summary>
    internal void RaiseActivated() => Activated?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises the deactivated notification.</summary>
    internal void RaiseDeactivated() => Deactivated?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises the updated notification.</summary>
    internal void RaiseUpdated() => Updated?.Invoke(this, EventArgs.Empty);

    /// <summary>Records the element directly under the contact.</summary>
    /// <param name="element">The element under the contact.</param>
    internal void SetDirectlyOver(IInputElement element) => ChangeDirectlyOver(element);

    /// <summary>Gets the root element that is hit tested to find the element under the contact.</summary>
    /// <returns>The root element, or null when the device has none.</returns>
    internal virtual UIElement GetHitTestRoot() => _activeSource?.RootVisual as UIElement;

    /// <summary>Activates the device so that it reports contact.</summary>
    /// <exception cref="InvalidOperationException">The device is already active.</exception>
    protected void Activate()
    {
        VerifyAccess();
        if (IsActive)
        {
            throw new InvalidOperationException("The touch device is already active.");
        }

        PromotingToManipulation = false;
        IsActive = true;
        (_activeDevices ??= []).Add(this);
        RaiseActivated();
    }

    /// <summary>Deactivates the device and releases its capture.</summary>
    /// <exception cref="InvalidOperationException">The device is not active.</exception>
    protected void Deactivate()
    {
        VerifyAccess();
        if (!IsActive)
        {
            throw new InvalidOperationException("The touch device is not active.");
        }

        _isDown = false;
        if (_captured is not null)
        {
            ApplyCapture(null, CaptureMode.None);
        }

        _manipulatingElement = null;
        ChangeDirectlyOver(null);
        _ = _activeDevices?.Remove(this);
        IsActive = false;
        RaiseDeactivated();
    }

    /// <summary>Called when the capture changes.</summary>
    /// <param name="element">The new capture element.</param>
    /// <param name="captureMode">The new capture mode.</param>
    protected virtual void OnCapture(IInputElement element, CaptureMode captureMode)
    {
    }

    /// <summary>Called when a manipulation that uses this device starts.</summary>
    protected virtual void OnManipulationStarted()
    {
    }

    /// <summary>Called when a manipulation that uses this device ends.</summary>
    /// <param name="cancel">Whether the manipulation was cancelled.</param>
    protected virtual void OnManipulationEnded(bool cancel)
    {
        if (!PromotingToManipulation || GetManipulatableElement() is null)
        {
            return;
        }

        _ = Capture(null);
    }

    /// <summary>Reports that the contact went down.</summary>
    /// <returns>Whether a handler handled the touch down; false also when the device is not active.</returns>
    protected bool ReportDown()
    {
        VerifyAccess();
        if (!IsActive)
        {
            return false;
        }

        _isDown = true;
        UpdateDirectlyOver();
        var handled = RaiseTouch(UIElement.PreviewTouchDownEvent, UIElement.TouchDownEvent);
        if (!handled)
        {
            PromoteMainToManipulation(UIElement.TouchDownEvent);
        }

        RaiseUpdated();
        ReportFrame();
        return handled;
    }

    /// <summary>Reports that the contact moved.</summary>
    /// <returns>Whether a handler handled the touch move; false also when the device is not active.</returns>
    protected bool ReportMove()
    {
        VerifyAccess();
        if (!IsActive)
        {
            return false;
        }

        UpdateDirectlyOver();
        var handled = RaiseTouch(UIElement.PreviewTouchMoveEvent, UIElement.TouchMoveEvent);
        RaiseUpdated();
        ReportFrame();
        return handled;
    }

    /// <summary>Reports that the contact went up.</summary>
    /// <returns>Whether a handler handled the touch up; false also when the device is not active.</returns>
    protected bool ReportUp()
    {
        VerifyAccess();
        if (!IsActive)
        {
            return false;
        }

        var handled = RaiseTouch(UIElement.PreviewTouchUpEvent, UIElement.TouchUpEvent);
        if (!handled)
        {
            PromoteMainToManipulation(UIElement.TouchUpEvent);
        }

        _isDown = false;
        UpdateDirectlyOver();
        RaiseUpdated();
        ReportFrame();
        return handled;
    }

    /// <summary>Assigns the presentation source that receives the device's input.</summary>
    /// <param name="activeSource">The presentation source.</param>
    protected void SetActiveSource(PresentationSource activeSource)
    {
        VerifyAccess();
        _activeSource = activeSource;
    }

    /// <summary>Gets the contact position for the manipulation system.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    Point IManipulator.GetPosition(IInputElement relativeTo) =>
        GetTouchPoint(relativeTo)?.Position ?? throw new InvalidOperationException("The touch device has no current contact.");

    /// <summary>Notifies the device that a manipulation has ended; touch contacts end on their own, so nothing is changed here.</summary>
    /// <param name="cancel">Whether the manipulation was cancelled.</param>
    void IManipulator.ManipulationEnded(bool cancel) => OnManipulationEnded(cancel);

    /// <summary>Gets the identifier used by the manipulation system.</summary>
    int IManipulator.Id => Id;
}

#nullable restore annotations
