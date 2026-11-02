// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a touch device, its active contact and the element that receives its input.</summary>
public abstract class TouchDevice : InputDevice, IManipulator
{
    /// <summary>Stores the element that captured the device.</summary>
    private IInputElement _captured;

    /// <summary>Stores the capture mode in effect.</summary>
    private CaptureMode _captureMode;

    /// <summary>Stores the element directly under the contact.</summary>
    private IInputElement _directlyOver;

    /// <summary>Stores the element that most recently received the device's input.</summary>
    private IInputElement _target;

    /// <summary>Initializes a new instance of the <see cref="TouchDevice"/> class.</summary>
    /// <param name="id">The device identifier.</param>
    internal TouchDevice(int id)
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
    public PresentationSource ActiveSource
    {
        get
        {
            var visual = _target as Visual;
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

    /// <summary>Gets the element that most recently received the device's input.</summary>
    public override IInputElement Target => _target;

    /// <summary>Captures the device to an element.</summary>
    /// <param name="element">The element to capture the device to, or null to release the capture.</param>
    /// <returns>Whether the capture was applied, which requires an active contact.</returns>
    public bool Capture(IInputElement element) => Capture(element, CaptureMode.Element);

    /// <summary>Captures the device to an element in the given mode.</summary>
    /// <param name="element">The element to capture the device to, or null to release the capture.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>Whether the capture was applied, which requires an active contact.</returns>
    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        if (!IsActive && element is not null)
        {
            return false;
        }

        _captured = captureMode == CaptureMode.None ? null : element;
        _captureMode = captureMode;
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

    /// <summary>Synchronizes the device state with the platform; the state is updated as contacts are reported.</summary>
    public void Synchronize()
    {
        // Contact state is updated as the platform reports it, so there is nothing further to read.
    }

    /// <summary>Gets the contact position for the manipulation system.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    Point IManipulator.GetPosition(IInputElement relativeTo) =>
        GetTouchPoint(relativeTo)?.Position ?? throw new InvalidOperationException("The touch device has no current contact.");

    /// <summary>Notifies the device that a manipulation has ended; touch contacts end on their own, so nothing is changed here.</summary>
    /// <param name="cancel">Whether the manipulation was cancelled.</param>
    void IManipulator.ManipulationEnded(bool cancel)
    {
        // Contact lifetime is owned by the platform, so ending a manipulation does not change the device.
    }

    /// <summary>Gets the identifier used by the manipulation system.</summary>
    int IManipulator.Id => Id;

    /// <summary>Raises the activated notification.</summary>
    internal void RaiseActivated() => Activated?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises the deactivated notification.</summary>
    internal void RaiseDeactivated() => Deactivated?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises the updated notification.</summary>
    internal void RaiseUpdated() => Updated?.Invoke(this, EventArgs.Empty);

    /// <summary>Records the element directly under the contact.</summary>
    /// <param name="element">The element under the contact.</param>
    internal void SetDirectlyOver(IInputElement element)
    {
        _directlyOver = element;
        _target = element;
    }
}

#nullable restore annotations
