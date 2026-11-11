// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a stylus device that provides pen input for a tablet.</summary>
public sealed class StylusDevice : InputDevice
{
    /// <summary>The error reported when a stylus position is requested without active stylus input.</summary>
    private const string NoStylusInputMessage = "No stylus input is active.";

    /// <summary>Initializes a new instance of the <see cref="StylusDevice"/> class.</summary>
    /// <param name="tabletDevice">The tablet that provides the stylus.</param>
    /// <param name="id">The stylus identifier.</param>
    /// <param name="name">The stylus name.</param>
    /// <param name="stylusButtons">The buttons on the stylus.</param>
    internal StylusDevice(TabletDevice tabletDevice, int id, string name, IList<StylusButton> stylusButtons)
    {
        TabletDevice = tabletDevice;
        Id = id;
        Name = name;
        StylusButtons = new(stylusButtons);
    }

    /// <summary>Gets the presentation source that receives this device's input, when it has one.</summary>
    public override PresentationSource ActiveSource => null;

    /// <summary>Gets the element that captured this stylus, which is none while no stylus input is active.</summary>
    public IInputElement Captured => null;

    /// <summary>Gets the element directly under the stylus, which is none while no stylus input is active.</summary>
    public IInputElement DirectlyOver => null;

    /// <summary>Gets the stylus identifier.</summary>
    public int Id { get; }

    /// <summary>Gets whether the stylus is in the air above the tablet.</summary>
    public bool InAir => false;

    /// <summary>Gets whether the stylus is within the tablet's sensing range.</summary>
    public bool InRange => false;

    /// <summary>Gets whether the stylus is inverted.</summary>
    public bool Inverted => false;

    /// <summary>Gets whether the stylus reports valid data.</summary>
    public bool IsValid => false;

    /// <summary>Gets the stylus name.</summary>
    public string Name { get; }

    /// <summary>Gets the buttons on the stylus.</summary>
    public StylusButtonCollection StylusButtons { get; }

    /// <summary>Gets the tablet that provides the stylus.</summary>
    public TabletDevice TabletDevice { get; }

    /// <summary>Gets the element targeted by the stylus, which is none while no stylus input is active.</summary>
    public override IInputElement Target => null;

    /// <summary>Attempts to capture the stylus to an element; no stylus input is active, so capture cannot succeed.</summary>
    /// <param name="element">The element to capture the stylus to.</param>
    /// <returns>False, because no stylus input is active.</returns>
    public bool Capture(IInputElement element) => false;

    /// <summary>Attempts to capture the stylus to an element; no stylus input is active, so capture cannot succeed.</summary>
    /// <param name="element">The element to capture the stylus to.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>False, because no stylus input is active.</returns>
    public bool Capture(IInputElement element, CaptureMode captureMode) => false;

    /// <summary>Gets the stylus position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    /// <exception cref="InvalidOperationException">No stylus input is active.</exception>
    public Point GetPosition(IInputElement relativeTo) => throw new InvalidOperationException(NoStylusInputMessage);

    /// <summary>Gets the stylus points relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The stylus points relative to the element.</returns>
    /// <exception cref="InvalidOperationException">No stylus input is active.</exception>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo) => throw new InvalidOperationException(NoStylusInputMessage);

    /// <summary>Gets the stylus points relative to an element in a subset description.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <param name="subsetToReformatTo">The subset description to convert to.</param>
    /// <returns>The stylus points relative to the element.</returns>
    /// <exception cref="InvalidOperationException">No stylus input is active.</exception>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo, StylusPointDescription subsetToReformatTo) => throw new InvalidOperationException(NoStylusInputMessage);

    /// <summary>Synchronizes the stylus state with the hardware.</summary>
    public void Synchronize()
    {
        // No stylus hardware is connected, so there is no state to synchronize.
    }

    /// <summary>Returns the stylus name.</summary>
    /// <returns>The stylus name.</returns>
    public override string ToString() => Name;
}

#nullable restore annotations
