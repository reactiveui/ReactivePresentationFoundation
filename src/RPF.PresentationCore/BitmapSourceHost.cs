// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation;

/// <summary>Provides bitmap snapshot services for RPF image decoder hosts.</summary>
/// <remarks>This is an additive RPF host extension, not a WPF API.</remarks>
public static class BitmapSourceHost
{
    /// <summary>The device independent resolution of a snapshot created without one.</summary>
    private const double DefaultDpi = 96;

    /// <summary>Combines original encoded bytes with an independently owned native pixel snapshot.</summary>
    /// <param name="encodedBytes">The original encoded image.</param>
    /// <param name="decodedPixels">The initialized native pixel snapshot.</param>
    /// <returns>An independent bitmap preserving both encoded bytes and native pixels.</returns>
    public static BitmapSource CreateEncodedSnapshot(ReadOnlySpan<byte> encodedBytes, BitmapSource decodedPixels) =>
        BitmapSource.CreateEncodedSnapshot(encodedBytes, decodedPixels);

    /// <summary>Creates a bitmap snapshot that retains encoded image data and its declared dimensions at 96 DPI.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="pixelWidth">The pixel width.</param>
    /// <param name="pixelHeight">The pixel height.</param>
    /// <returns>An independent bitmap snapshot.</returns>
    public static BitmapSource CreateEncoded(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight) =>
        new SnapshotBitmapSource(encodedBytes, pixelWidth, pixelHeight, DefaultDpi, DefaultDpi);

    /// <summary>Creates a bitmap snapshot that retains encoded image data and its declared dimensions and resolution.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="pixelWidth">The pixel width.</param>
    /// <param name="pixelHeight">The pixel height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>An independent bitmap snapshot.</returns>
    public static BitmapSource CreateEncoded(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY) =>
        new SnapshotBitmapSource(encodedBytes, pixelWidth, pixelHeight, dpiX, dpiY);
}
