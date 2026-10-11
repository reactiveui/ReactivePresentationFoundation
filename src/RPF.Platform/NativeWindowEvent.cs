// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Describes the 48-byte version-one ordered native input packet.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWindowEvent
{
    /// <summary>Gets or sets the ABI version.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the keyboard, pointer or wheel category.</summary>
    internal uint Category { get; set; }

    /// <summary>Gets or sets the category-specific event kind.</summary>
    internal uint Kind { get; set; }

    /// <summary>Gets or sets the portable physical-key code.</summary>
    internal uint Key { get; set; }

    /// <summary>Gets or sets the committed Unicode scalar.</summary>
    internal uint Scalar { get; set; }

    /// <summary>Gets or sets the held modifier flags.</summary>
    internal uint Modifiers { get; set; }

    /// <summary>Gets or sets whether the key press repeats.</summary>
    internal uint Repeat { get; set; }

    /// <summary>Gets or sets the client horizontal coordinate.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the client vertical coordinate.</summary>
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

    /// <summary>Gets or sets the pressure from 0 to 1.</summary>
    internal float Pressure { get; set; }

    /// <summary>Gets or sets the pen tilt along the x axis in degrees.</summary>
    internal float TiltX { get; set; }

    /// <summary>Gets or sets the pen tilt along the y axis in degrees.</summary>
    internal float TiltY { get; set; }

    /// <summary>Gets or sets the pen flags: inverted and barrel button.</summary>
    internal uint PenFlags { get; set; }

    /// <summary>Gets or sets the width of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactWidth { get; set; }

    /// <summary>Gets or sets the height of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactHeight { get; set; }
}
