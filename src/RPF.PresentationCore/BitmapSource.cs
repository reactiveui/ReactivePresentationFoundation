// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Stores an immutable snapshot of encoded bitmap data.</summary>
public class BitmapSource : ImageSource
{
    /// <summary>The device independent resolution.</summary>
    private const double DefaultDpi = 96;

    /// <summary>Stores initialization state or image data.</summary>
    private byte[] _encodedBytes = [];

    /// <summary>Prevents replacing a snapshot after initialization.</summary>
    private bool _hasData;

    /// <summary>Initializes a new instance of the <see cref="BitmapSource"/> class.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <param name="pixelWidth">Pixel width.</param>
    /// <param name="pixelHeight">Pixel height.</param>
    /// <param name="dpiX">Horizontal resolution.</param>
    /// <param name="dpiY">Vertical resolution.</param>
    public BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        if (!double.IsFinite(dpiX) || dpiX <= 0 || !double.IsFinite(dpiY) || dpiY <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dpiX));
        }

        _encodedBytes = encodedBytes.ToArray();
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        DpiX = dpiX;
        DpiY = dpiY;
        Width = pixelWidth * DefaultDpi / dpiX;
        Height = pixelHeight * DefaultDpi / dpiY;
        _hasData = true;
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapSource"/> class.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <param name="pixelWidth">Pixel width.</param>
    /// <param name="pixelHeight">Pixel height.</param>
    public BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight)
        : this(encodedBytes, pixelWidth, pixelHeight, DefaultDpi, DefaultDpi)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapSource"/> class.</summary>
    protected BitmapSource()
    {
    }

    /// <summary>Gets the width in pixels.</summary>
    public int PixelWidth { get; private set; }

    /// <summary>Gets the height in pixels.</summary>
    public int PixelHeight { get; private set; }

    /// <summary>Gets the horizontal resolution.</summary>
    public double DpiX { get; private set; } = 96;

    /// <summary>Gets the vertical resolution.</summary>
    public double DpiY { get; private set; } = 96;

    /// <summary>Decodes a bitmap using the host's image decoder.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <returns>The bitmap snapshot.</returns>
    public static BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => ImageServices.Decoder.Decode(encodedBytes);

    /// <summary>Returns a copy of the encoded data.</summary>
    /// <returns>The independent byte array.</returns>
    public byte[] GetEncodedBytes() => (byte[])_encodedBytes.Clone();

    /// <summary>Copies an initialized snapshot into a derived bitmap.</summary>
    /// <param name="source">The decoded snapshot.</param>
    protected void InitializeFrom(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (_hasData)
        {
            throw new InvalidOperationException("A bitmap snapshot cannot be replaced.");
        }

        _encodedBytes = source.GetEncodedBytes();
        PixelWidth = source.PixelWidth;
        PixelHeight = source.PixelHeight;
        DpiX = source.DpiX;
        DpiY = source.DpiY;
        Width = source.Width;
        Height = source.Height;
        _hasData = true;
    }
}
