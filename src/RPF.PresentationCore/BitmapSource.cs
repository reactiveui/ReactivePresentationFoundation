// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Stores an immutable bitmap snapshot.</summary>
public class BitmapSource : ImageSource, RPF.Presentation.IBgraBitmapPixels
{
    /// <summary>The device independent resolution.</summary>
    private const double DefaultDpi = 96;

    /// <summary>Stores initialization state or image data.</summary>
    private byte[] _encodedBytes = [];

    /// <summary>The optional tightly packed, straight-alpha BGRA snapshot.</summary>
    private byte[]? _bgraPixels;

    /// <summary>Prevents replacing a snapshot after initialization.</summary>
    private bool _hasData;

    /// <summary>The width in pixels.</summary>
    private int _pixelWidth;

    /// <summary>The height in pixels.</summary>
    private int _pixelHeight;

    /// <summary>The horizontal resolution.</summary>
    private double _dpiX = DefaultDpi;

    /// <summary>The vertical resolution.</summary>
    private double _dpiY = DefaultDpi;

    /// <summary>Initializes a new instance of the <see cref="BitmapSource"/> class.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <param name="pixelWidth">Pixel width.</param>
    /// <param name="pixelHeight">Pixel height.</param>
    /// <param name="dpiX">Horizontal resolution; zero represents an unspecified or zero density.</param>
    /// <param name="dpiY">Vertical resolution; zero represents an unspecified or zero density.</param>
    public BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        if (!double.IsFinite(dpiX) || dpiX < 0 || !double.IsFinite(dpiY) || dpiY < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dpiX));
        }

        _encodedBytes = encodedBytes.ToArray();
        _pixelWidth = pixelWidth;
        _pixelHeight = pixelHeight;
        _dpiX = dpiX;
        _dpiY = dpiY;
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

    /// <inheritdoc/>
    public override double Width
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiX, _pixelWidth);
        }
    }

    /// <inheritdoc/>
    public override double Height
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiY, _pixelHeight);
        }
    }

    /// <inheritdoc/>
    public override ImageMetadata? Metadata
    {
        get
        {
            ReadPreamble();
            return null;
        }
    }

    /// <summary>Gets the width in pixels.</summary>
    public int PixelWidth
    {
        get
        {
            ReadPreamble();
            return _pixelWidth;
        }
    }

    /// <summary>Gets the height in pixels.</summary>
    public int PixelHeight
    {
        get
        {
            ReadPreamble();
            return _pixelHeight;
        }
    }

    /// <summary>Gets the horizontal resolution.</summary>
    public double DpiX
    {
        get
        {
            ReadPreamble();
            return _dpiX;
        }
    }

    /// <summary>Gets the vertical resolution.</summary>
    public double DpiY
    {
        get
        {
            ReadPreamble();
            return _dpiY;
        }
    }

    /// <summary>Gets whether the snapshot contains straight-alpha BGRA pixels.</summary>
    bool RPF.Presentation.IBgraBitmapPixels.HasBgra32Pixels
    {
        get
        {
            ReadPreamble();
            return _bgraPixels is not null;
        }
    }

    /// <summary>Decodes a bitmap using the host's image decoder.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <returns>The bitmap snapshot.</returns>
    public static BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => ImageServices.Decoder.Decode(encodedBytes);

    /// <summary>Returns a copy of the encoded data.</summary>
    /// <returns>The independent byte array.</returns>
    /// <exception cref="InvalidOperationException">The snapshot stores raw pixels instead of encoded data.</exception>
    public byte[] GetEncodedBytes()
    {
        ReadPreamble();
        if (_bgraPixels is not null)
        {
            throw new InvalidOperationException("This bitmap snapshot stores raw pixels, not encoded data.");
        }

        return (byte[])_encodedBytes.Clone();
    }

    /// <summary>Creates an internal immutable pixel snapshot for bitmap conversion.</summary>
    /// <param name="pixels">Tightly packed straight-alpha BGRA pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>A bitmap with independently owned pixels.</returns>
    internal static BitmapSource CreateBgra32(byte[] pixels, int width, int height, double dpiX, double dpiY)
    {
        const int BytesPerPixel = 4;
        ArgumentNullException.ThrowIfNull(pixels);
        var result = new BitmapSource(ReadOnlySpan<byte>.Empty, width, height, dpiX, dpiY);
        if (pixels.Length != checked(width * height * BytesPerPixel))
        {
            throw new ArgumentException("The buffer must contain exactly four bytes per pixel.", nameof(pixels));
        }

        result._bgraPixels = (byte[])pixels.Clone();
        return result;
    }

    /// <summary>Copies the internal tightly packed pixel snapshot.</summary>
    /// <param name="destination">The destination pixel buffer.</param>
    void RPF.Presentation.IBgraBitmapPixels.CopyBgra32Pixels(Span<byte> destination)
    {
        ReadPreamble();
        (_bgraPixels ?? throw new InvalidOperationException("This bitmap snapshot stores encoded data.")).CopyTo(destination);
    }

    /// <summary>Verifies that an immutable bitmap snapshot is available.</summary>
    internal void VerifySnapshotInitialized()
    {
        ReadPreamble();
        if (_hasData)
        {
            return;
        }

        throw new InvalidOperationException("The bitmap source has not been initialized.");
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapSource();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
    }

    /// <summary>Copies an initialized snapshot into a derived bitmap.</summary>
    /// <param name="source">The decoded snapshot.</param>
    protected void InitializeFrom(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        WritePreamble();
        if (_hasData)
        {
            throw new InvalidOperationException("A bitmap snapshot cannot be replaced.");
        }

        CopySnapshot(source);
        WritePostscript();
    }

    /// <summary>Copies the independently owned snapshot and initialization state.</summary>
    /// <param name="source">The source snapshot.</param>
    private void CopySnapshot(BitmapSource source)
    {
        source.ReadPreamble();
        _encodedBytes = (byte[])source._encodedBytes.Clone();
        _bgraPixels = source._bgraPixels is null ? null : (byte[])source._bgraPixels.Clone();
        _pixelWidth = source._pixelWidth;
        _pixelHeight = source._pixelHeight;
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
        _hasData = source._hasData;
    }
}
