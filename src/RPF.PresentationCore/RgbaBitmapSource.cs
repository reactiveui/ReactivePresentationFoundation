// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores an immutable, tightly packed RGBA8888 image with unpremultiplied alpha at 96 DPI.</summary>
public sealed class RgbaBitmapSource : System.Windows.Media.ImageSource
{
    /// <summary>The number of channels stored for each pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The independently owned pixel snapshot.</summary>
    private readonly byte[] _pixels;

    /// <summary>Initializes a new instance of the <see cref="RgbaBitmapSource"/> class.</summary>
    /// <param name="pixelWidth">The positive width in pixels.</param>
    /// <param name="pixelHeight">The positive height in pixels.</param>
    /// <param name="pixels">Exactly four bytes per pixel in red, green, blue, alpha order, without row padding or alpha premultiplication.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is not positive.</exception>
    /// <exception cref="OverflowException">The tightly packed pixel buffer exceeds the supported byte length.</exception>
    /// <exception cref="ArgumentException">The pixel buffer length does not match the dimensions.</exception>
    public RgbaBitmapSource(int pixelWidth, int pixelHeight, ReadOnlySpan<byte> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        RowBytes = checked(pixelWidth * BytesPerPixel);
        ByteLength = checked(RowBytes * pixelHeight);
        if (pixels.Length != ByteLength)
        {
            throw new ArgumentException("The buffer must contain exactly four RGBA bytes per pixel without row padding.", nameof(pixels));
        }

        _pixels = pixels.ToArray();
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        Width = pixelWidth;
        Height = pixelHeight;
    }

    /// <summary>Gets the width in pixels, equal to the device independent width at 96 DPI.</summary>
    public int PixelWidth { get; }

    /// <summary>Gets the height in pixels, equal to the device independent height at 96 DPI.</summary>
    public int PixelHeight { get; }

    /// <summary>Gets the total number of bytes in the pixel snapshot.</summary>
    public int ByteLength { get; }

    /// <summary>Gets the number of tightly packed bytes per row.</summary>
    public int RowBytes { get; }

    /// <summary>Copies the RGBA8888 pixels with unpremultiplied alpha, leaving any remaining destination bytes unchanged.</summary>
    /// <param name="destination">A buffer with room for at least <see cref="ByteLength"/> bytes.</param>
    /// <exception cref="ArgumentException">The destination is too short.</exception>
    public void CopyPixels(Span<byte> destination)
    {
        if (destination.Length < ByteLength)
        {
            throw new ArgumentException("The destination must have room for the complete pixel snapshot.", nameof(destination));
        }

        _pixels.AsSpan().CopyTo(destination);
    }
}
