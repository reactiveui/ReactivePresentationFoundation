// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>POINTER_PEN_INFO</c>: the state of a pen pointer.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePointerPenInfo
{
    /// <summary>Gets or sets the common pointer information.</summary>
    internal NativePointerInfo Pointer { get; set; }

    /// <summary>Gets or sets the PEN_FLAG_ values: barrel button, inverted and eraser.</summary>
    internal uint PenFlags { get; set; }

    /// <summary>Gets or sets the PEN_MASK_ values that tell which of the following values are valid.</summary>
    internal uint PenMask { get; set; }

    /// <summary>Gets or sets the pressure from 0 to 1024.</summary>
    internal uint Pressure { get; set; }

    /// <summary>Gets or sets the clockwise rotation of the pen in degrees.</summary>
    internal uint Rotation { get; set; }

    /// <summary>Gets or sets the tilt along the x axis in degrees from -90 to 90.</summary>
    internal int TiltX { get; set; }

    /// <summary>Gets or sets the tilt along the y axis in degrees from -90 to 90.</summary>
    internal int TiltY { get; set; }
}
