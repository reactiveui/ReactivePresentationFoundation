// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Input;

/// <summary>One ordered input event in the host's fixed packet shape.</summary>
internal record struct InputPacket
{
    /// <summary>The category value for keyboard events.</summary>
    internal const uint KeyboardCategory = 1;

    /// <summary>The category value for pointer events.</summary>
    internal const uint PointerCategory = 2;

    /// <summary>The category value for wheel events.</summary>
    internal const uint WheelCategory = 3;

    /// <summary>The keyboard kind for a key press.</summary>
    internal const uint KeyPressed = 1;

    /// <summary>The keyboard kind for a key release.</summary>
    internal const uint KeyReleased = 2;

    /// <summary>The keyboard kind for committed text.</summary>
    internal const uint TextCommitted = 3;

    /// <summary>The keyboard kind for the accent of a dead key, which the character typed next completes.</summary>
    internal const uint DeadTextCommitted = 4;

    /// <summary>The pointer kind for motion.</summary>
    internal const uint PointerMoved = 3;

    /// <summary>The pointer kind for a button press.</summary>
    internal const uint PointerPressed = 4;

    /// <summary>The pointer kind for a button release.</summary>
    internal const uint PointerReleased = 5;

    /// <summary>The pointer kind for leaving the window.</summary>
    internal const uint PointerExited = 6;

    /// <summary>The pointer kind for a cancelled gesture.</summary>
    internal const uint PointerCanceled = 7;

    /// <summary>The pointer kind for a pen coming into the range of the tablet.</summary>
    internal const uint PointerProximityEntered = 8;

    /// <summary>The pointer kind for a pen leaving the range of the tablet.</summary>
    internal const uint PointerProximityLeft = 9;

    /// <summary>The device value for a mouse, which is the default so existing mouse packets keep their meaning.</summary>
    internal const uint DeviceMouse = 0;

    /// <summary>The device value for a pen.</summary>
    internal const uint DevicePen = 1;

    /// <summary>The device value for a touch contact.</summary>
    internal const uint DeviceTouch = 2;

    /// <summary>The pen flag set while the eraser end of the pen is the active end.</summary>
    internal const uint PenInverted = 1;

    /// <summary>The pen flag set while the barrel button of the pen is held.</summary>
    internal const uint PenBarrel = 2;

    /// <summary>Gets or sets the keyboard, pointer or wheel category.</summary>
    internal uint Category { get; set; }

    /// <summary>Gets or sets the category-specific kind.</summary>
    internal uint Kind { get; set; }

    /// <summary>Gets or sets the portable key code.</summary>
    internal uint Key { get; set; }

    /// <summary>Gets or sets the committed Unicode scalar.</summary>
    internal uint Scalar { get; set; }

    /// <summary>Gets or sets the held modifier flags.</summary>
    internal uint Modifiers { get; set; }

    /// <summary>Gets or sets one when a key press is an auto-repeat.</summary>
    internal uint Repeat { get; set; }

    /// <summary>Gets or sets the pointer x position in buffer pixels.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the pointer y position in buffer pixels.</summary>
    internal float Y { get; set; }

    /// <summary>Gets or sets the pointer button identity.</summary>
    internal uint Button { get; set; }

    /// <summary>Gets or sets the horizontal wheel delta.</summary>
    internal int Horizontal { get; set; }

    /// <summary>Gets or sets the vertical wheel delta.</summary>
    internal int Vertical { get; set; }

    /// <summary>Gets or sets the device kind of a pointer event: mouse, pen or touch.</summary>
    internal uint Device { get; set; }

    /// <summary>Gets or sets the stable identifier of the pen or touch contact.</summary>
    internal uint PointerId { get; set; }

    /// <summary>Gets or sets managed sideband provenance for an explicit native mouse capture request.</summary>
    internal ulong MouseCaptureGeneration { get; set; }

    /// <summary>Gets or sets managed sideband provenance for an implicit native mouse button gesture.</summary>
    internal ulong MouseGestureGeneration { get; set; }

    /// <summary>Gets or sets the pressure from 0 to 1.</summary>
    internal float Pressure { get; set; }

    /// <summary>Gets or sets the pen tilt along the x axis in degrees from -90 to 90.</summary>
    internal float TiltX { get; set; }

    /// <summary>Gets or sets the pen tilt along the y axis in degrees from -90 to 90.</summary>
    internal float TiltY { get; set; }

    /// <summary>Gets or sets the pen flags: inverted and barrel button.</summary>
    internal uint PenFlags { get; set; }

    /// <summary>Gets or sets the width of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactWidth { get; set; }

    /// <summary>Gets or sets the height of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactHeight { get; set; }
}
