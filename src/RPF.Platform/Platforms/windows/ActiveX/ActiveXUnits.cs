// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/ActiveXHelper.cs.

namespace RPF.Platform.Windows;

/// <summary>Converts between device pixels and the HIMETRIC units (hundredths of a millimetre) that OLE uses for the extent of a control.</summary>
internal static class ActiveXUnits
{
    /// <summary>The HIMETRIC units in one inch.</summary>
    private const int HimetricPerInch = 2540;

    /// <summary>Converts pixels to HIMETRIC units, rounding to the nearest unit.</summary>
    /// <param name="pixels">The length in pixels.</param>
    /// <param name="pixelsPerInch">The pixels per logical inch of the device.</param>
    /// <returns>The length in HIMETRIC units.</returns>
    internal static int PixelsToHimetric(int pixels, int pixelsPerInch) => ((HimetricPerInch * pixels) + (pixelsPerInch >> 1)) / pixelsPerInch;

    /// <summary>Converts HIMETRIC units to pixels, rounding to the nearest pixel.</summary>
    /// <param name="himetric">The length in HIMETRIC units.</param>
    /// <param name="pixelsPerInch">The pixels per logical inch of the device.</param>
    /// <returns>The length in pixels.</returns>
    internal static int HimetricToPixels(int himetric, int pixelsPerInch) => ((pixelsPerInch * himetric) + (HimetricPerInch >> 1)) / HimetricPerInch;
}
