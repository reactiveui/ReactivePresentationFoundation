// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>The arithmetic of a fractional scale (wp_fractional_scale_v1): the size of the buffer for a logical size. Nothing here calls the compositor.</summary>
internal static class WaylandFractionalScale
{
    /// <summary>The half of the denominator, which rounds a division by it to the nearest integer.</summary>
    private const uint HalfDenominator = WpFractionalScaleV1.Denominator / 2;

    /// <summary>Gets the length of a buffer for a logical length: the product with the scale, rounded half away from zero as the protocol says.</summary>
    /// <param name="logical">The logical length in surface units.</param>
    /// <param name="scale">The scale in 1/120.</param>
    /// <returns>The length in buffer pixels, at least one for a positive logical length.</returns>
    internal static int BufferLength(int logical, uint scale)
    {
        if (logical <= 0)
        {
            return 0;
        }

        var pixels = ((long)logical * scale) + HalfDenominator;
        return (int)Math.Max(pixels / WpFractionalScaleV1.Denominator, 1);
    }

    /// <summary>Converts the scale of the protocol to a factor.</summary>
    /// <param name="scale">The scale in 1/120.</param>
    /// <returns>The device pixels per surface unit.</returns>
    internal static double ToFactor(uint scale) => (double)scale / WpFractionalScaleV1.Denominator;
}
