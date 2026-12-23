// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Maps nonclient dimension fields returned by Windows.</summary>
internal static partial class WindowsMetricMapping
{
    /// <summary>The byte offset of BorderWidth in NONCLIENTMETRICSW.</summary>
    private const int BorderWidthOffset = 4;

    /// <summary>The byte offset of ScrollWidth in NONCLIENTMETRICSW.</summary>
    private const int ScrollWidthOffset = 8;

    /// <summary>The byte offset of ScrollHeight in NONCLIENTMETRICSW.</summary>
    private const int ScrollHeightOffset = 12;

    /// <summary>The byte offset of CaptionWidth in NONCLIENTMETRICSW.</summary>
    private const int CaptionWidthOffset = 16;

    /// <summary>The byte offset of CaptionHeight in NONCLIENTMETRICSW.</summary>
    private const int CaptionHeightOffset = 20;

    /// <summary>The byte offset of SmallCaptionWidth in NONCLIENTMETRICSW.</summary>
    private const int SmallCaptionWidthOffset = 116;

    /// <summary>The byte offset of SmallCaptionHeight in NONCLIENTMETRICSW.</summary>
    private const int SmallCaptionHeightOffset = 120;

    /// <summary>The byte offset of MenuWidth in NONCLIENTMETRICSW.</summary>
    private const int MenuWidthOffset = 216;

    /// <summary>The byte offset of MenuHeight in NONCLIENTMETRICSW.</summary>
    private const int MenuHeightOffset = 220;

    /// <summary>Reads a nonclient dimension and converts its pixels to WPF units.</summary>
    /// <param name="metrics">The structure returned by Windows.</param>
    /// <param name="offset">The byte offset of the dimension.</param>
    /// <param name="dpi">The system resolution.</param>
    /// <param name="value">The dimension in device-independent units.</param>
    /// <returns>True when the structure contains the requested field.</returns>
    internal static bool TryReadNonClientDimension(ReadOnlySpan<byte> metrics, uint offset, int dpi, out double value)
    {
        value = 0;
        if (metrics.Length < sizeof(int) || offset > (uint)(metrics.Length - sizeof(int)))
        {
            return false;
        }

        value = ToDeviceIndependent(BinaryPrimitives.ReadInt32LittleEndian(metrics[(int)offset..]), dpi);
        return true;
    }

    /// <summary>Maps a nonclient dimension to its structure field.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The field offset, or the next platform mapping.</returns>
    private static WindowsMetricCall GetNonClientMetricCall(SystemMetric metric) => metric switch
    {
        SystemMetric.BorderWidth => new(WindowsMetricKind.NonClientPixels, BorderWidthOffset),
        SystemMetric.ScrollWidth => new(WindowsMetricKind.NonClientPixels, ScrollWidthOffset),
        SystemMetric.ScrollHeight => new(WindowsMetricKind.NonClientPixels, ScrollHeightOffset),
        SystemMetric.CaptionWidth => new(WindowsMetricKind.NonClientPixels, CaptionWidthOffset),
        SystemMetric.CaptionHeight => new(WindowsMetricKind.NonClientPixels, CaptionHeightOffset),
        SystemMetric.SmallCaptionWidth => new(WindowsMetricKind.NonClientPixels, SmallCaptionWidthOffset),
        SystemMetric.SmallCaptionHeight => new(WindowsMetricKind.NonClientPixels, SmallCaptionHeightOffset),
        SystemMetric.MenuWidth => new(WindowsMetricKind.NonClientPixels, MenuWidthOffset),
        SystemMetric.MenuHeight => new(WindowsMetricKind.NonClientPixels, MenuHeightOffset),
        _ => GetParameterCall(metric),
    };
}
