// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Chooses the logical client size of the window from what the native window reports.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <summary>The largest difference in pixels between the reported logical size at the scale and the framebuffer size for which the logical size is trusted.</summary>
    private const double ClientSizeRoundingTolerance = 1;

    /// <summary>Gets the logical client size: the size the native window reports when it matches the framebuffer at the scale, else the framebuffer size divided by the scale.</summary>
    /// <param name="status">Zero for screen geometry, one for local geometry, or a negative failure.</param>
    /// <param name="clientWidth">The client width the native window reports.</param>
    /// <param name="clientHeight">The client height the native window reports.</param>
    /// <param name="pixelWidth">The width of the framebuffer in pixels.</param>
    /// <param name="pixelHeight">The height of the framebuffer in pixels.</param>
    /// <param name="scale">The device pixels per logical unit.</param>
    /// <returns>The size in logical units. A fractional scale rounds the framebuffer, so dividing it would not give back the size that was asked for.</returns>
    internal static Size ResolveClientSize(int status, double clientWidth, double clientHeight, uint pixelWidth, uint pixelHeight, double scale)
    {
        var reported = status is 0 or 1
            && clientWidth > 0
            && clientHeight > 0
            && Math.Abs((clientWidth * scale) - pixelWidth) <= ClientSizeRoundingTolerance
            && Math.Abs((clientHeight * scale) - pixelHeight) <= ClientSizeRoundingTolerance;
        return reported ? new(clientWidth, clientHeight) : new(pixelWidth / scale, pixelHeight / scale);
    }
}
