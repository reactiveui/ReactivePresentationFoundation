// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes touch input and the device that produced it.</summary>
public class TouchEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="TouchEventArgs"/> class.</summary>
    /// <param name="touchDevice">The touch device that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public TouchEventArgs(TouchDevice touchDevice, int timestamp)
        : base(touchDevice, timestamp)
    {
        TouchDevice = touchDevice;
    }

    /// <summary>Gets the touch device that produced the input.</summary>
    public TouchDevice TouchDevice { get; }

    /// <summary>Gets the intermediate contact points for an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The intermediate contact points.</returns>
    public TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo) => TouchDevice.GetIntermediateTouchPoints(relativeTo);

    /// <summary>Gets the current contact point for an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The current contact point.</returns>
    public TouchPoint GetTouchPoint(IInputElement relativeTo) => TouchDevice.GetTouchPoint(relativeTo);
}

#nullable restore annotations
