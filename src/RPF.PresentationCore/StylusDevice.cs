// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Represents a pen or a touch contact that a tablet reports, with its position, state and capture.</summary>
public sealed partial class StylusDevice : InputDevice
{
    /// <summary>Stores the message of the exception that reading the position of a stylus without input throws.</summary>
    private const string NoStylusInputMessage = "No stylus input is active.";

    /// <summary>Stores the element the stylus is directly over.</summary>
    private IInputElement _over;

    /// <summary>Stores the element that captured the stylus.</summary>
    private IInputElement _captured;

    /// <summary>Stores the capture mode in effect.</summary>
    private CaptureMode _captureMode;

    /// <summary>Stores the root element that receives the input of the stylus.</summary>
    private UIElement _root;

    /// <summary>Stores the position relative to the root element.</summary>
    private Point _rootPosition;

    /// <summary>Stores the stylus points of the latest event, relative to the root element.</summary>
    private StylusPointCollection _points;

    /// <summary>Stores whether the stylus is in range of its tablet.</summary>
    private bool _inRange;

    /// <summary>Stores whether the stylus touches the surface.</summary>
    private bool _isDown;

    /// <summary>Stores whether the eraser end is the active end.</summary>
    private bool _inverted;

    /// <summary>Initializes a new instance of the <see cref="StylusDevice"/> class.</summary>
    /// <param name="tabletDevice">The tablet that provides the stylus.</param>
    /// <param name="id">The device identifier.</param>
    /// <param name="name">The device name.</param>
    /// <param name="stylusButtons">The buttons of the stylus.</param>
    internal StylusDevice(TabletDevice tabletDevice, int id, string name, IList<StylusButton> stylusButtons)
    {
        TabletDevice = tabletDevice;
        Id = id;
        Name = name;
        StylusButtons = new(stylusButtons);
    }

    /// <summary>Gets the presentation source that receives the input of the stylus, which is none until the stylus has reported input.</summary>
    public override PresentationSource ActiveSource => _root is null ? null : PresentationSource.FromVisual(_root);

    /// <summary>Gets the element that captured the stylus, or null when the stylus is not captured.</summary>
    public IInputElement Captured => _captured;

    /// <summary>Gets the element directly under the stylus.</summary>
    public IInputElement DirectlyOver => _over;

    /// <summary>Gets the device identifier.</summary>
    public int Id { get; }

    /// <summary>Gets whether the stylus is in range of the tablet without touching it.</summary>
    public bool InAir => _inRange && !_isDown;

    /// <summary>Gets whether the stylus is in range of the tablet.</summary>
    public bool InRange => _inRange;

    /// <summary>Gets whether the eraser end of the stylus is the active end.</summary>
    public bool Inverted => _inverted;

    /// <summary>Gets whether the stylus has reported input.</summary>
    public bool IsValid => _root is not null;

    /// <summary>Gets the device name.</summary>
    public string Name { get; }

    /// <summary>Gets the buttons of the stylus.</summary>
    public StylusButtonCollection StylusButtons { get; }

    /// <summary>Gets the tablet that provides the stylus.</summary>
    public TabletDevice TabletDevice { get; }

    /// <summary>Gets the element that receives the stylus input: the element under the stylus, or the captured element or an element inside its sub tree.</summary>
    public override IInputElement Target => _over ?? _captured;

    /// <summary>Captures the stylus to an element.</summary>
    /// <param name="element">The element to capture the stylus to, or null to release the capture.</param>
    /// <returns>Whether the capture was applied.</returns>
    public bool Capture(IInputElement element) => Capture(element, CaptureMode.Element);

    /// <summary>Captures the stylus to an element in the given mode.</summary>
    /// <param name="element">The element to capture the stylus to, or null to release the capture.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>Whether the capture was applied.</returns>
    /// <exception cref="ArgumentException">The element is not a UIElement, a ContentElement or a UIElement3D.</exception>
    /// <exception cref="InvalidEnumArgumentException">The capture mode is not one of the enumeration.</exception>
    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        captureMode = NormalizeCapture(ref element, captureMode);
        if (!IsValid || !CanCapture(element))
        {
            return false;
        }

        ChangeCapture(element, captureMode, Environment.TickCount);
        if (ReferenceEquals(Mouse.Captured, _captured) && Mouse.PrimaryDevice.CaptureMode == _captureMode)
        {
            return true;
        }

        _ = Mouse.Capture(_captured, _captureMode);
        return true;
    }

    /// <summary>Gets the position of the stylus relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against, or null for the root element.</param>
    /// <returns>The position.</returns>
    /// <exception cref="InvalidOperationException">The stylus has not reported input.</exception>
    public Point GetPosition(IInputElement relativeTo) =>
        _root is null ? throw new InvalidOperationException(NoStylusInputMessage) : PointerGeometry.FromRoot(_rootPosition, relativeTo);

    /// <summary>Gets the stylus points of the latest event relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against, or null for the root element.</param>
    /// <returns>The stylus points.</returns>
    /// <exception cref="InvalidOperationException">The stylus has not reported input.</exception>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo)
    {
        if (_root is null || _points is null)
        {
            throw new InvalidOperationException(NoStylusInputMessage);
        }

        var result = _points.Clone();
        if (relativeTo is null)
        {
            return result;
        }

        for (var index = 0; index < result.Count; index++)
        {
            var point = result[index];
            var converted = PointerGeometry.FromRoot(new(point.X, point.Y), relativeTo);
            point.X = converted.X;
            point.Y = converted.Y;
            result[index] = point;
        }

        return result;
    }

    /// <summary>Gets the stylus points of the latest event relative to an element, limited to the properties of a description.</summary>
    /// <param name="relativeTo">The element to measure against, or null for the root element.</param>
    /// <param name="subsetToReformatTo">The description to reformat the points to.</param>
    /// <returns>The stylus points.</returns>
    /// <exception cref="InvalidOperationException">The stylus has not reported input.</exception>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo, StylusPointDescription subsetToReformatTo)
    {
        ArgumentNullException.ThrowIfNull(subsetToReformatTo);
        return GetStylusPoints(relativeTo).Reformat(subsetToReformatTo);
    }

    /// <summary>Synchronizes the element under the stylus with the position of the stylus.</summary>
    public void Synchronize()
    {
        if (!_inRange)
        {
            return;
        }

        RefreshOver(Environment.TickCount);
    }

    /// <summary>Returns the device name.</summary>
    /// <returns>The device name.</returns>
    public override string ToString() => Name;
}

#nullable restore annotations
