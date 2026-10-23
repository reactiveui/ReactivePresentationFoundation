// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Native;

/// <summary>Geometry helpers with the contract of the portable geometry ABI, implemented in managed code.</summary>
public static class NativeGeometry
{
    /// <summary>The geometry ABI version.</summary>
    private const uint Version = 1;

    /// <summary>The capability flag for rectangle hit testing.</summary>
    private const uint HitTestingCapability = 1;

    /// <summary>The status for invalid geometry.</summary>
    private const int Invalid = -1;

    /// <summary>Gets the geometry ABI version.</summary>
    public static uint AbiVersion => Version;

    /// <summary>Gets capability flags. Bit 0 means rectangle hit testing; bit 1 is reserved for rendering.</summary>
    public static uint Capabilities => HitTestingCapability;

    /// <summary>Tests half-open rectangle containment: left and top are inside, right and bottom are outside.</summary>
    /// <param name = "x">The rectangle left edge.</param>
    /// <param name = "y">The rectangle top edge.</param>
    /// <param name = "width">The rectangle width.</param>
    /// <param name = "height">The rectangle height.</param>
    /// <param name = "pointX">The point x coordinate.</param>
    /// <param name = "pointY">The point y coordinate.</param>
    /// <returns>-1 for invalid geometry, 0 outside, or 1 inside.</returns>
    public static int Contains(double x, double y, double width, double height, double pointX, double pointY)
    {
        if (!AreFinite(x, y, width, height) || !AreFinite(pointX, pointY, 0, 0) || width < 0 || height < 0)
        {
            return Invalid;
        }

        var right = x + width;
        var bottom = y + height;
        if (!AreFinite(right, bottom, 0, 0))
        {
            return Invalid;
        }

        return pointX >= x && pointY >= y && pointX < right && pointY < bottom ? 1 : 0;
    }

    /// <summary>Checks that four values are all finite.</summary>
    /// <param name = "first">The first value.</param>
    /// <param name = "second">The second value.</param>
    /// <param name = "third">The third value.</param>
    /// <param name = "fourth">The fourth value.</param>
    /// <returns>Whether every value is finite.</returns>
    private static bool AreFinite(double first, double second, double third, double fourth) =>
        double.IsFinite(first) && double.IsFinite(second) && double.IsFinite(third) && double.IsFinite(fourth);
}
