// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Provides native pointer event behavior.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePointerEvent
{
    /// <summary>Gets or sets the kind.</summary>
    internal int Kind { get; set; }

    /// <summary>Gets or sets the x.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the y.</summary>
    internal float Y { get; set; }

    /// <summary>Gets or sets the button.</summary>
    internal uint Button { get; set; }

    /// <summary>Gets or sets the device kind: mouse, pen or touch.</summary>
    internal uint Device { get; set; }

    /// <summary>Gets or sets the stable pen or touch contact identifier.</summary>
    internal uint PointerId { get; set; }

    /// <summary>Gets or sets the pressure from 0 to 1.</summary>
    internal float Pressure { get; set; }

    /// <summary>Gets or sets the pen tilt along the x axis in degrees.</summary>
    internal float TiltX { get; set; }

    /// <summary>Gets or sets the pen tilt along the y axis in degrees.</summary>
    internal float TiltY { get; set; }

    /// <summary>Gets or sets the pen flags.</summary>
    internal uint PenFlags { get; set; }

    /// <summary>Gets or sets the width of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactWidth { get; set; }

    /// <summary>Gets or sets the height of the contact area of a touch in pixels, or 0 when the device reports none.</summary>
    internal float ContactHeight { get; set; }
}
