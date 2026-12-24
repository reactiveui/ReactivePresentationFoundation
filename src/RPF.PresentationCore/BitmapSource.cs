// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Stores an immutable bitmap snapshot.</summary>
public abstract partial class BitmapSource : ImageSource, RPF.Presentation.IBgraBitmapPixels
{
    /// <summary>The device independent resolution.</summary>
    private const double DefaultDpi = 96;

    /// <summary>Serializes the decoding of encoded bytes on first use.</summary>
    private readonly Lock _decodeGate = new();

    /// <summary>Stores privately owned encoded data, which snapshots can share without exposing it.</summary>
    private byte[] _encodedBytes = [];

    /// <summary>The decoder known to return an encoded-only result for this snapshot.</summary>
    private IImageDecoder? _encodedOnlyDecoder;

    /// <summary>The optional straight-alpha BGRA pixels; null when the snapshot holds no pixels.</summary>
    private BgraPixels? _bgraPixels;

    /// <summary>The native pixels when their storage differs from BGRA32.</summary>
    private byte[]? _nativePixels;

    /// <summary>The native storage format associated with <see cref="_nativePixels"/>.</summary>
    private PixelFormat _nativeFormat;

    /// <summary>The palette of an indexed snapshot.</summary>
    private BitmapPalette? _nativePalette;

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
    protected BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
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
        if (!BmpNativePixels.TryRead(encodedBytes, pixelWidth, pixelHeight, out var nativePixels))
        {
            return;
        }

        var bgra = RawBitmapConversion.ToBgra(nativePixels, PixelFormats.Bgr24, pixelWidth);
        _bgraPixels = BgraPixels.FromBgra(bgra);
        _nativePixels = bgra;
        _nativeFormat = PixelFormats.Bgr32;
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapSource"/> class.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <param name="pixelWidth">Pixel width.</param>
    /// <param name="pixelHeight">Pixel height.</param>
    protected BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight)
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
            return PixelsToDIPs(DpiX, PixelWidth);
        }
    }

    /// <inheritdoc/>
    public override double Height
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(DpiY, PixelHeight);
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
    public virtual int PixelWidth
    {
        get
        {
            ReadPreamble();
            if (!HeaderKnowsSize)
            {
                EnsureHeaderCreated();
            }

            return _pixelWidth;
        }
    }

    /// <summary>Gets the height in pixels.</summary>
    public virtual int PixelHeight
    {
        get
        {
            ReadPreamble();
            if (!HeaderKnowsSize)
            {
                EnsureHeaderCreated();
            }

            return _pixelHeight;
        }
    }

    /// <summary>Gets the horizontal resolution.</summary>
    public virtual double DpiX
    {
        get
        {
            ReadPreamble();
            if (!HeaderKnowsDpi)
            {
                EnsureDpiCreated();
            }

            return _dpiX;
        }
    }

    /// <summary>Gets the vertical resolution.</summary>
    public virtual double DpiY
    {
        get
        {
            ReadPreamble();
            if (!HeaderKnowsDpi)
            {
                EnsureDpiCreated();
            }

            return _dpiY;
        }
    }

    /// <summary>Gets whether the snapshot contains straight-alpha BGRA pixels.</summary>
    bool RPF.Presentation.IBgraBitmapPixels.HasBgra32Pixels => HasBgraPixelsCore();

    /// <summary>Gets the encoded bytes the snapshot holds, which are shared and must not be changed.</summary>
    internal byte[] EncodedBytesView => _encodedBytes;

    /// <summary>Gets whether the width and height are known from the header of an image whose pixels are not decoded yet.</summary>
    internal virtual bool HeaderKnowsSize => false;

    /// <summary>Gets whether the resolution is known from the header of an image whose pixels are not decoded yet.</summary>
    internal virtual bool HeaderKnowsDpi => false;

    /// <summary>Decodes a bitmap using the host's image decoder, or the managed JPEG XR decoder for JPEG XR data.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <returns>The bitmap snapshot.</returns>
    public static BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) =>
        JpegXrContainer.IsJpegXr(encodedBytes) ? JpegXrDecoder.Decode(encodedBytes) : ImageServices.Decoder.Decode(encodedBytes);

    /// <summary>Returns encoded image data, encoding raw snapshots as PNG.</summary>
    /// <returns>The independent byte array.</returns>
    public byte[] GetEncodedBytes()
    {
        ReadPreamble();
        EnsureImageCreated();
        return _encodedBytes.Length != 0 || _bgraPixels is null
            ? (byte[])_encodedBytes.Clone()
            : BgraPngEncoder.Encode(_bgraPixels.Pixels, _pixelWidth, _pixelHeight, _dpiX, _dpiY);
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
        var result = new SnapshotBitmapSource(ReadOnlySpan<byte>.Empty, width, height, dpiX, dpiY);
        if (pixels.Length != checked(width * height * BytesPerPixel))
        {
            throw new ArgumentException("The buffer must contain exactly four bytes per pixel.", nameof(pixels));
        }

        result._bgraPixels = BgraPixels.FromBgra((byte[])pixels.Clone());
        return result;
    }

    /// <summary>Creates an independently owned encoded and decoded bitmap snapshot.</summary>
    /// <param name="encodedBytes">The original encoded data.</param>
    /// <param name="decodedPixels">The native decoded pixel snapshot.</param>
    /// <returns>The combined snapshot.</returns>
    internal static BitmapSource CreateEncodedSnapshot(ReadOnlySpan<byte> encodedBytes, BitmapSource decodedPixels)
    {
        ArgumentNullException.ThrowIfNull(decodedPixels);
        decodedPixels.VerifySnapshotInitialized();
        BitmapSource result = decodedPixels.Clone();
        result._encodedBytes = encodedBytes.ToArray();
        return result;
    }

    /// <summary>Creates a snapshot whose decoder has already attempted to produce native pixels.</summary>
    /// <param name="encodedBytes">The validated encoded image.</param>
    /// <param name="pixelWidth">The pixel width.</param>
    /// <param name="pixelHeight">The pixel height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="decoder">The decoder which returned only encoded data.</param>
    /// <returns>The encoded snapshot.</returns>
    internal static BitmapSource CreateEncodedOnly(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY, IImageDecoder decoder) =>
        new SnapshotBitmapSource(encodedBytes, pixelWidth, pixelHeight, dpiX, dpiY) { _encodedOnlyDecoder = decoder };

    /// <summary>Creates a snapshot that holds the encoded bytes and the size of an image but no pixels, for an image that is decoded again for every request.</summary>
    /// <param name="encodedBytes">The encoded image, which the snapshot shares and which must not be changed.</param>
    /// <param name="pixelWidth">The pixel width of the decoded image.</param>
    /// <param name="pixelHeight">The pixel height of the decoded image.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The snapshot without pixels.</returns>
    internal static BitmapSource CreateEncodedHeader(byte[] encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
    {
        var result = new SnapshotBitmapSource(ReadOnlySpan<byte>.Empty, pixelWidth, pixelHeight, dpiX, dpiY);
        result._encodedBytes = encodedBytes;
        return result;
    }

    /// <summary>Copies the internal tightly packed pixel snapshot.</summary>
    /// <param name="destination">The destination pixel buffer.</param>
    void RPF.Presentation.IBgraBitmapPixels.CopyBgra32Pixels(Span<byte> destination) => CopyBgraPixelsCore(destination);

    /// <summary>Tells whether the snapshot has straight-alpha BGRA pixels, realizing and decoding them first.</summary>
    /// <returns>Whether BGRA pixels are available.</returns>
    internal virtual bool HasBgraPixelsCore()
    {
        ReadPreamble();
        EnsureImageCreated();
        EnsureDecodedPixels();
        return _bgraPixels is not null;
    }

    /// <summary>Copies the straight-alpha BGRA pixels, realizing and decoding them first.</summary>
    /// <param name="destination">The destination pixel buffer.</param>
    internal virtual void CopyBgraPixelsCore(Span<byte> destination)
    {
        ReadPreamble();
        EnsureImageCreated();
        EnsureDecodedPixels();
        (_bgraPixels ?? throw new InvalidOperationException("This bitmap snapshot stores encoded data.")).Pixels.CopyTo(destination);
    }

    /// <summary>Gives the snapshot the size and resolution of an image that was read from its header, before any pixels exist.</summary>
    /// <param name="pixelWidth">The width.</param>
    /// <param name="pixelHeight">The height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    internal void SetHeaderSnapshot(int pixelWidth, int pixelHeight, double dpiX, double dpiY)
    {
        _pixelWidth = pixelWidth;
        _pixelHeight = pixelHeight;
        _dpiX = dpiX;
        _dpiY = dpiY;
        _hasData = true;
    }

    /// <summary>Verifies that an immutable bitmap snapshot is available.</summary>
    internal void VerifySnapshotInitialized()
    {
        ReadPreamble();
        EnsureImageCreated();
        if (_hasData)
        {
            return;
        }

        throw new InvalidOperationException("The bitmap source has not been initialized.");
    }

    /// <summary>Realizes deferred pixel data before it is observed.</summary>
    internal virtual void EnsureImageCreated()
    {
    }

    /// <summary>Realizes as much of a delayed image as the size needs, which may be only its header.</summary>
    internal virtual void EnsureHeaderCreated() => EnsureImageCreated();

    /// <summary>Realizes as much of a delayed image as the resolution needs; the pixels when the header does not give the resolution.</summary>
    internal void EnsureDpiCreated()
    {
        EnsureHeaderCreated();
        if (!HeaderKnowsDpi)
        {
            EnsureImageCreated();
        }
    }

    /// <summary>Gives the pixel format of an image that is known from its header or that is decoded again for every request.</summary>
    /// <returns>The format, or null when the stored snapshot has it.</returns>
    internal virtual PixelFormat? GetPixelFormatOverride() => null;

    /// <summary>Gives the palette of an image that is decoded again for every request.</summary>
    /// <param name="palette">The palette of a fresh decode.</param>
    /// <returns>True when the palette comes from a fresh decode and not from the stored snapshot.</returns>
    internal virtual bool TryGetFreshPalette(out BitmapPalette? palette)
    {
        palette = null;
        return false;
    }

    /// <summary>Replaces a deferred snapshot, including on a frozen bitmap under its realization lock.</summary>
    /// <param name="source">The realized snapshot.</param>
    internal void SetDeferredSnapshot(BitmapSource source) => CopySnapshot(source);

    /// <summary>Prepares any deferred pixel source for access from another dispatcher.</summary>
    internal virtual void PrepareFrozenSource()
    {
    }

    /// <summary>Uses the file's supported native BMP pixels while retaining its display pixels.</summary>
    internal void PreserveBmpNativeFormat()
    {
        WritePreamble();
        PreserveDeferredBmpNativeFormat();
    }

    /// <summary>Uses supported native BMP pixels while realizing a deferred snapshot.</summary>
    internal void PreserveDeferredBmpNativeFormat()
    {
        if (!BmpNativePixels.TryRead(_encodedBytes, _pixelWidth, _pixelHeight, out var pixels))
        {
            return;
        }

        _nativePixels = pixels;
        _nativeFormat = PixelFormats.Bgr24;
    }

    /// <summary>Replaces a clone's copied snapshot after its dependency properties are cloned.</summary>
    /// <param name="source">The newly generated snapshot.</param>
    internal void ReplaceClonedSnapshot(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        WritePreamble();
        CopySnapshot(source);
    }

    /// <inheritdoc/>
    protected abstract override Freezable CreateInstanceCore();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
        CopyDownloadHandlers((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
        CopyDownloadHandlers((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
        CopyDownloadHandlers((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySnapshot((BitmapSource)sourceFreezable);
        CopyDownloadHandlers((BitmapSource)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        if (!base.FreezeCore(isChecking) || IsDownloading)
        {
            return false;
        }

        if (!isChecking)
        {
            PrepareFrozenSource();
        }

        return true;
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

    /// <summary>Copies the snapshot and initialization state.</summary>
    /// <param name="source">The source snapshot.</param>
    /// <remarks>The pixel arrays are shared, not copied: a snapshot never writes into them after they are stored, it only replaces them.</remarks>
    private void CopySnapshot(BitmapSource source)
    {
        source.ReadPreamble();
        source.EnsureImageCreated();
        _encodedBytes = source._encodedBytes;
        _encodedOnlyDecoder = source._encodedOnlyDecoder;
        _bgraPixels = source._bgraPixels;
        _nativePixels = source._nativePixels;
        _nativeFormat = source._nativeFormat;
        _nativePalette = source._nativePalette;
        _pixelWidth = source._pixelWidth;
        _pixelHeight = source._pixelHeight;
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
        _hasData = source._hasData;
    }

    /// <summary>Decodes the encoded bytes of a snapshot that holds no pixels yet, so that the pixel format, palette and pixels can be read.</summary>
    private void EnsureDecodedPixels()
    {
        if (_bgraPixels is not null || _encodedBytes.Length == 0)
        {
            return;
        }

        lock (_decodeGate)
        {
            if (Volatile.Read(ref _bgraPixels) is not null)
            {
                return;
            }

            var decoded = TryDecodeEncodedBytes();
            if (decoded?._bgraPixels is null || decoded._pixelWidth != _pixelWidth || decoded._pixelHeight != _pixelHeight)
            {
                return;
            }

            _nativePixels = decoded._nativePixels;
            _nativeFormat = decoded._nativeFormat;
            _nativePalette = decoded._nativePalette;
            _bgraPixels = decoded._bgraPixels;
        }
    }

    /// <summary>Decodes the encoded bytes with the registered decoder.</summary>
    /// <returns>The decoded snapshot, or null when no decoder is registered or it rejects the data.</returns>
    private BitmapSource? TryDecodeEncodedBytes()
    {
        try
        {
            var decoder = ImageServices.Decoder;
            if (ReferenceEquals(decoder, _encodedOnlyDecoder))
            {
                return null;
            }

            var decoded = BuiltInImageDecoding.Decode(decoder, _encodedBytes);
            decoded.VerifySnapshotInitialized();
            return decoded;
        }
        catch (Exception failure) when (failure is InvalidOperationException or NotSupportedException or InvalidDataException or ArgumentException or FormatException or IOException)
        {
            return null;
        }
    }
}
