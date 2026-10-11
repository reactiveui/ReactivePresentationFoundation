// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Native;

/// <summary>Calls the portable native geometry ABI. Requires rpf_native in the library search path.</summary>
public static class NativeGeometry
{
    /// <summary>Gets the native ABI version.</summary>
    public static uint AbiVersion => NativeMethods.GetAbiVersion();

    /// <summary>Gets capability flags. Bit 0 means rectangle hit testing; bit 1 is reserved for rendering.</summary>
    public static uint Capabilities => NativeMethods.GetCapabilities();

    /// <summary>Tests half-open rectangle containment. Returns -1 for invalid geometry, 0 outside, or 1 inside.</summary>
    /// <param name = "x">The x value.</param>
    /// <param name = "y">The y value.</param>
    /// <param name = "width">The width value.</param>
    /// <param name = "height">The height value.</param>
    /// <param name = "pointX">The pointX value.</param>
    /// <param name = "pointY">The pointY value.</param>
    /// <returns>The operation result.</returns>
    public static int Contains(double x, double y, double width, double height, double pointX, double pointY) => NativeMethods.RectContains(x, y, width, height, pointX, pointY);
}
