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
    private byte[] _pixels = [];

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
        Freeze();
    }

    /// <summary>Initializes a new instance of the <see cref="RgbaBitmapSource"/> class for cloning.</summary>
    private RgbaBitmapSource()
    {
    }

    /// <inheritdoc/>
    public override double Width
    {
        get
        {
            ReadPreamble();
            return PixelWidth;
        }
    }

    /// <inheritdoc/>
    public override double Height
    {
        get
        {
            ReadPreamble();
            return PixelHeight;
        }
    }

    /// <inheritdoc/>
    public override System.Windows.Media.ImageMetadata? Metadata
    {
        get
        {
            ReadPreamble();
            return null;
        }
    }

    /// <summary>Gets the width in pixels, equal to the device independent width at 96 DPI.</summary>
    public int PixelWidth { get; private set; }

    /// <summary>Gets the height in pixels, equal to the device independent height at 96 DPI.</summary>
    public int PixelHeight { get; private set; }

    /// <summary>Gets the total number of bytes in the pixel snapshot.</summary>
    public int ByteLength { get; private set; }

    /// <summary>Gets the number of tightly packed bytes per row.</summary>
    public int RowBytes { get; private set; }

    /// <summary>Copies the RGBA8888 pixels with unpremultiplied alpha, leaving any remaining destination bytes unchanged.</summary>
    /// <param name="destination">A buffer with room for at least <see cref="ByteLength"/> bytes.</param>
    /// <exception cref="ArgumentException">The destination is too short.</exception>
    public void CopyPixels(Span<byte> destination)
    {
        ReadPreamble();
        if (destination.Length < ByteLength)
        {
            throw new ArgumentException("The destination must have room for the complete pixel snapshot.", nameof(destination));
        }

        _pixels.AsSpan().CopyTo(destination);
    }

    /// <inheritdoc/>
    protected override System.Windows.Freezable CreateInstanceCore() => new RgbaBitmapSource();

    /// <inheritdoc/>
    protected override void CloneCore(System.Windows.Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySnapshot((RgbaBitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(System.Windows.Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySnapshot((RgbaBitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(System.Windows.Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySnapshot((RgbaBitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(System.Windows.Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySnapshot((RgbaBitmapSource)sourceFreezable);
    }

    /// <summary>Copies dimensions and independently owned pixel bytes.</summary>
    /// <param name="source">The source snapshot.</param>
    private void CopySnapshot(RgbaBitmapSource source)
    {
        source.ReadPreamble();
        _pixels = (byte[])source._pixels.Clone();
        PixelWidth = source.PixelWidth;
        PixelHeight = source.PixelHeight;
        ByteLength = source.ByteLength;
        RowBytes = source.RowBytes;
    }
}
