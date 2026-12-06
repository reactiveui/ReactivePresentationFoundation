// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the size, resolution and native pixel format of PNG, JPEG, BMP, GIF, TIFF and single-entry icon images from their headers.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The number of leading bytes that identify a container.</summary>
    private const int SignatureLength = 4;

    /// <summary>The largest side the image host accepts; larger images are left to its own diagnostics.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The resolution of an image that does not state one.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The number of inches in a meter.</summary>
    private const double InchesPerMeter = 0.0254;

    /// <summary>Reads the header of an encoded image.</summary>
    /// <param name="bytes">The encoded image, or its first bytes.</param>
    /// <param name="complete">Whether <paramref name="bytes"/> is the whole image, so that missing bytes mean damaged data.</param>
    /// <param name="header">The header, when the result is <see cref="ImageHeaderStatus.Ready"/>.</param>
    /// <returns>Whether the header was read, needs more bytes, belongs to an unsupported container or is damaged.</returns>
    internal static ImageHeaderStatus TryRead(ReadOnlySpan<byte> bytes, bool complete, out ImageHeader? header)
    {
        header = null;
        var status = BitmapContainers.Detect(bytes) switch
        {
            BitmapContainerFormat.Png => ReadPng(bytes, out header),
            BitmapContainerFormat.Jpeg => ReadJpeg(bytes, out header),
            BitmapContainerFormat.Bmp => ReadBmp(bytes, out header),
            BitmapContainerFormat.Gif => ReadGif(bytes, out header),
            BitmapContainerFormat.Tiff => ReadTiff(bytes, out header),
            BitmapContainerFormat.Icon => ReadIco(bytes, complete, out header),
            _ => bytes.Length < SignatureLength ? ImageHeaderStatus.NeedMore : ImageHeaderStatus.Unsupported,
        };

        if (status == ImageHeaderStatus.Ready && header is { } read && !HasSupportedSize(read.Width, read.Height))
        {
            header = null;
            return ImageHeaderStatus.Unsupported;
        }

        return status == ImageHeaderStatus.NeedMore && complete ? ImageHeaderStatus.Invalid : status;
    }

    /// <summary>Reads the header of a complete encoded image.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The header, or null when the container is unsupported or damaged.</returns>
    internal static ImageHeader? TryReadComplete(ReadOnlySpan<byte> bytes) => TryRead(bytes, true, out var header) == ImageHeaderStatus.Ready ? header : null;

    /// <summary>Converts a density in pixels per meter to dots per inch, as the image host does.</summary>
    /// <param name="pixelsPerMeter">The density.</param>
    /// <returns>The density in dots per inch.</returns>
    private static double ToDpi(double pixelsPerMeter) => (float)(pixelsPerMeter * InchesPerMeter);

    /// <summary>Tells whether the host decodes images of a size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>Whether both sides are positive and not above the host limit.</returns>
    private static bool HasSupportedSize(int width, int height) => width is > 0 and <= MaximumDimension && height is > 0 and <= MaximumDimension;

    /// <summary>Creates the header of an image without a stated resolution.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="format">The native pixel format.</param>
    /// <returns>The header.</returns>
    private static ImageHeader WithoutDpi(int width, int height, PixelFormat format) => new(width, height, format, null, DefaultDpi, DefaultDpi, false);
}
