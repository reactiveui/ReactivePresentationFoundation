// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RPF.Native;

/// <summary>Provides the stable, allocation-free geometry C ABI.</summary>
public static class NativeExports
{
    /// <summary>Returns ABI version 1.</summary>
    /// <returns>The ABI version.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_abi_version", CallConvs = [typeof(CallConvCdecl)])]
    public static uint AbiVersion() => 1;

    /// <summary>Advertises rectangle hit testing in bit zero.</summary>
    /// <returns>The capability flags.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_capabilities", CallConvs = [typeof(CallConvCdecl)])]
    public static uint Capabilities() => 1;

    /// <summary>Tests half-open rectangle containment, rejecting nonfinite or negative geometry.</summary>
    /// <param name="x">The left coordinate.</param>
    /// <param name="y">The top coordinate.</param>
    /// <param name="width">The nonnegative width.</param>
    /// <param name="height">The nonnegative height.</param>
    /// <param name="px">The point horizontal coordinate.</param>
    /// <param name="py">The point vertical coordinate.</param>
    /// <returns>Minus one for invalid geometry, zero outside, or one inside.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_rect_contains", CallConvs = [typeof(CallConvCdecl)])]
    public static int RectContains(double x, double y, double width, double height, double px, double py)
    {
        if (!AreFinite(x, y, width) || !AreFinite(height, px, py)
            || width < 0.0 || height < 0.0)
        {
            return -1;
        }

        var right = x + width;
        var bottom = y + height;
        if (!double.IsFinite(right) || !double.IsFinite(bottom))
        {
            return -1;
        }

        return IsInside(x, y, right, bottom, px, py) ? 1 : 0;
    }

    /// <summary>Checks three ABI coordinates without allocating an array.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <param name="third">The third value.</param>
    /// <returns>Whether all three values are finite.</returns>
    private static bool AreFinite(double first, double second, double third) =>
        double.IsFinite(first) && double.IsFinite(second) && double.IsFinite(third);

    /// <summary>Checks containment within validated half-open bounds.</summary>
    /// <param name="x">The left bound.</param>
    /// <param name="y">The top bound.</param>
    /// <param name="right">The right bound.</param>
    /// <param name="bottom">The bottom bound.</param>
    /// <param name="px">The point horizontal coordinate.</param>
    /// <param name="py">The point vertical coordinate.</param>
    /// <returns>Whether the point is inside.</returns>
    private static bool IsInside(double x, double y, double right, double bottom, double px, double py) =>
        px >= x && py >= y && px < right && py < bottom;
}
