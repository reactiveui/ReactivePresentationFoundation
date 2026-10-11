// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>POINTER_TOUCH_INFO</c>: the state of a touch pointer.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePointerTouchInfo
{
    /// <summary>Gets or sets the common pointer information.</summary>
    internal NativePointerInfo Pointer { get; set; }

    /// <summary>Gets or sets the touch flags, which are reserved.</summary>
    internal uint TouchFlags { get; set; }

    /// <summary>Gets or sets the TOUCH_MASK_ values that tell which of the following values are valid.</summary>
    internal uint TouchMask { get; set; }

    /// <summary>Gets or sets the area of the contact in screen pixels.</summary>
    internal NativeRect Contact { get; set; }

    /// <summary>Gets or sets the raw area of the contact in screen pixels.</summary>
    internal NativeRect ContactRaw { get; set; }

    /// <summary>Gets or sets the orientation of the contact in degrees.</summary>
    internal uint Orientation { get; set; }

    /// <summary>Gets or sets the pressure from 0 to 1024.</summary>
    internal uint Pressure { get; set; }
}
