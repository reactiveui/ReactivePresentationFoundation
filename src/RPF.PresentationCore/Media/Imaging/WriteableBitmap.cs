// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Imaging;

/// <summary>Provides a <see cref="BitmapSource"/> whose pixels can be written and updated.</summary>
public sealed class WriteableBitmap : BitmapSource
{
    /// <summary>The row alignment in bytes.</summary>
    private const int StrideAlignment = 4;

    /// <summary>The width in pixels.</summary>
    private int _width;

    /// <summary>The height in pixels.</summary>
    private int _height;

    /// <summary>The horizontal resolution.</summary>
    private double _dpiX;

    /// <summary>The vertical resolution.</summary>
    private double _dpiY;

    /// <summary>The pixel format.</summary>
    private PixelFormat _pixelFormat;

    /// <summary>The palette for indexed formats.</summary>
    private BitmapPalette? _palette;

    /// <summary>The back buffer row size in bytes.</summary>
    private int _stride;

    /// <summary>The back buffer.</summary>
    private byte[] _buffer;

    /// <summary>The outstanding lock count.</summary>
    private int _lockCount;

    /// <summary>Whether the snapshot is stale.</summary>
    private bool _dirty;

    /// <summary>Initializes a new instance of the <see cref="WriteableBitmap"/> class.</summary>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="pixelFormat">The pixel format.</param>
    /// <param name="palette">The palette for indexed formats.</param>
    public WriteableBitmap(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette)
    {
        ValidateConstruction(pixelWidth, pixelHeight, pixelFormat, palette);

        _width = pixelWidth;
        _height = pixelHeight;
        _dpiX = dpiX <= 0 ? BitmapPixelOperations.DefaultDpi : dpiX;
        _dpiY = dpiY <= 0 ? BitmapPixelOperations.DefaultDpi : dpiY;
        _pixelFormat = pixelFormat;
        _palette = palette;
        _stride = BitmapPixelOperations.RowBytes(pixelWidth, pixelFormat.BitsPerPixel);
        _stride = ((_stride + StrideAlignment - 1) / StrideAlignment) * StrideAlignment;
        _buffer = GC.AllocateArray<byte>(checked(_stride * pixelHeight), pinned: true);
        _dirty = true;
    }

    /// <summary>Initializes a new instance of the <see cref="WriteableBitmap"/> class from another bitmap.</summary>
    /// <param name="source">The source bitmap.</param>
    public WriteableBitmap(BitmapSource source)
        : this(
            (source ?? throw new ArgumentNullException(nameof(source))).PixelWidth,
            source.PixelHeight,
            source.DpiX,
            source.DpiY,
            source.Format,
            source.Palette)
    {
        var rowBytes = BitmapPixelOperations.RowBytes(_width, _pixelFormat.BitsPerPixel);
        var pixels = new byte[rowBytes * _height];
        source.CopyPixels(pixels, rowBytes, 0);
        var span = _buffer.AsSpan();
        for (var y = 0; y < _height; y++)
        {
            pixels.AsSpan(y * rowBytes, rowBytes).CopyTo(span.Slice(y * _stride, rowBytes));
        }
    }

    /// <summary>Gets the address of the back buffer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SST2328", Justification = "Exact WPF API exposes the back buffer pointer.")]
    public IntPtr BackBuffer
    {
        get
        {
            ReadPreamble();
            return Marshal.UnsafeAddrOfPinnedArrayElement(_buffer, 0);
        }
    }

    /// <summary>Gets the stride of the back buffer in bytes.</summary>
    public int BackBufferStride
    {
        get
        {
            ReadPreamble();
            return _stride;
        }
    }

    /// <inheritdoc/>
    public override int PixelWidth => _width;

    /// <inheritdoc/>
    public override int PixelHeight => _height;

    /// <inheritdoc/>
    public override double DpiX => _dpiX;

    /// <inheritdoc/>
    public override double DpiY => _dpiY;

    /// <summary>Marks a region of the back buffer as changed.</summary>
    /// <param name="dirtyRect">The changed region.</param>
    public void AddDirtyRect(Int32Rect dirtyRect)
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The bitmap must be locked before adding a dirty rectangle.");
        }

        if (!IsInside(dirtyRect))
        {
            throw new ArgumentOutOfRangeException(nameof(dirtyRect));
        }

        _dirty = true;
        WritePostscript();
    }

    /// <summary>Reserves the back buffer for updates.</summary>
    public void Lock()
    {
        WritePreamble();
        _lockCount++;
    }

    /// <summary>Attempts to reserve the back buffer for updates.</summary>
    /// <param name="timeout">The time to wait.</param>
    /// <returns>Whether the lock was acquired.</returns>
    public bool TryLock(Duration timeout)
    {
        Lock();
        return true;
    }

    /// <summary>Releases the back buffer.</summary>
    public void Unlock()
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The bitmap is not locked.");
        }

        _lockCount--;
        WritePostscript();
    }

    /// <summary>Writes pixels from an array.</summary>
    /// <param name="sourceRect">The destination rectangle; its size is the region copied.</param>
    /// <param name="pixels">The source array.</param>
    /// <param name="stride">The source stride.</param>
    /// <param name="offset">The element offset of the first pixel.</param>
    public void WritePixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        Int32Rect region = new(0, 0, sourceRect.Width, sourceRect.Height);
        WriteFromArray(region, pixels, stride, offset, sourceRect.X, sourceRect.Y);
    }

    /// <summary>Writes pixels from an array to a destination location.</summary>
    /// <param name="sourceRect">The region of the source to copy.</param>
    /// <param name="sourceBuffer">The source array.</param>
    /// <param name="sourceBufferStride">The source stride.</param>
    /// <param name="destinationX">The destination X.</param>
    /// <param name="destinationY">The destination Y.</param>
    public void WritePixels(Int32Rect sourceRect, Array sourceBuffer, int sourceBufferStride, int destinationX, int destinationY)
    {
        ArgumentNullException.ThrowIfNull(sourceBuffer);
        WriteFromArray(sourceRect, sourceBuffer, sourceBufferStride, 0, destinationX, destinationY);
    }

    /// <summary>Writes pixels from native memory.</summary>
    /// <param name="sourceRect">The destination rectangle; its size is the region copied.</param>
    /// <param name="buffer">The source memory.</param>
    /// <param name="bufferSize">The source size in bytes.</param>
    /// <param name="stride">The source stride.</param>
    public void WritePixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride) =>
        WriteFromMemory(new(0, 0, sourceRect.Width, sourceRect.Height), buffer, bufferSize, stride, sourceRect.X, sourceRect.Y);

    /// <summary>Writes pixels from native memory to a destination location.</summary>
    /// <param name="sourceRect">The region of the source to copy.</param>
    /// <param name="sourceBuffer">The source memory.</param>
    /// <param name="sourceBufferSize">The source size in bytes.</param>
    /// <param name="sourceBufferStride">The source stride.</param>
    /// <param name="destinationX">The destination X.</param>
    /// <param name="destinationY">The destination Y.</param>
    public void WritePixels(Int32Rect sourceRect, IntPtr sourceBuffer, int sourceBufferSize, int sourceBufferStride, int destinationX, int destinationY) =>
        WriteFromMemory(sourceRect, sourceBuffer, sourceBufferSize, sourceBufferStride, destinationX, destinationY);

    /// <summary>Creates a modifiable copy of this bitmap.</summary>
    /// <returns>The copy.</returns>
    public new WriteableBitmap Clone() => (WriteableBitmap)base.Clone();

    /// <summary>Creates a modifiable copy using current values.</summary>
    /// <returns>The copy.</returns>
    public new WriteableBitmap CloneCurrentValue() => (WriteableBitmap)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override void EnsureImageCreated()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        var rowBytes = BitmapPixelOperations.RowBytes(_width, _pixelFormat.BitsPerPixel);
        var pixels = new byte[rowBytes * _height];
        var span = _buffer.AsSpan();
        for (var y = 0; y < _height; y++)
        {
            span.Slice(y * _stride, rowBytes).CopyTo(pixels.AsSpan(y * rowBytes, rowBytes));
        }

        SetDeferredSnapshot(Create(_width, _height, _dpiX, _dpiY, _pixelFormat, _palette, pixels, rowBytes));
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new WriteableBitmap(1, 1, BitmapPixelOperations.DefaultDpi, BitmapPixelOperations.DefaultDpi, PixelFormats.Pbgra32, null);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrom((WriteableBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrom((WriteableBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFrom((WriteableBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFrom((WriteableBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _lockCount == 0 && base.FreezeCore(isChecking);

    /// <summary>Validates constructor arguments in the order WPF checks them.</summary>
    /// <param name="pixelWidth">The width.</param>
    /// <param name="pixelHeight">The height.</param>
    /// <param name="pixelFormat">The format.</param>
    /// <param name="palette">The palette.</param>
    private static void ValidateConstruction(int pixelWidth, int pixelHeight, PixelFormat pixelFormat, BitmapPalette? palette)
    {
        if (palette is null && pixelFormat.Id is PixelFormatId.Indexed1 or PixelFormatId.Indexed2 or PixelFormatId.Indexed4 or PixelFormatId.Indexed8)
        {
            throw new InvalidOperationException("An indexed bitmap requires a palette.");
        }

        if (pixelWidth < 0 || pixelHeight < 0)
        {
            throw new OverflowException();
        }

        if (pixelWidth == 0 || pixelHeight == 0)
        {
            throw new ArgumentException("The bitmap dimensions must be greater than zero.");
        }

        _ = pixelFormat.BitsPerPixel;
    }

    /// <summary>Adopts the geometry and pixels of another instance.</summary>
    /// <param name="source">The bitmap to copy.</param>
    private void CopyFrom(WriteableBitmap source)
    {
        _width = source._width;
        _height = source._height;
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
        _pixelFormat = source._pixelFormat;
        _palette = source._palette;
        _stride = source._stride;
        _buffer = GC.AllocateArray<byte>(source._buffer.Length, pinned: true);
        source._buffer.CopyTo(_buffer, 0);
        _dirty = true;
    }

    /// <summary>Checks whether a region lies within the bitmap.</summary>
    /// <param name="rect">The region.</param>
    /// <returns>Whether the region is inside.</returns>
    private bool IsInside(Int32Rect rect) =>
        rect.X >= 0 && rect.Y >= 0 && rect.Width >= 0 && rect.Height >= 0 && rect.X <= _width - rect.Width && rect.Y <= _height - rect.Height;

    /// <summary>Writes pixels from a pinned array.</summary>
    /// <param name="sourceRect">The source region.</param>
    /// <param name="pixels">The source array.</param>
    /// <param name="stride">The source stride.</param>
    /// <param name="offset">The element offset.</param>
    /// <param name="destinationX">The destination X.</param>
    /// <param name="destinationY">The destination Y.</param>
    private void WriteFromArray(Int32Rect sourceRect, Array pixels, int stride, int offset, int destinationX, int destinationY)
    {
        var elementSize = Buffer.ByteLength(pixels) / Math.Max(pixels.Length, 1);
        var byteOffset = checked(offset * elementSize);
        var size = Buffer.ByteLength(pixels) - byteOffset;
        if (byteOffset < 0 || size < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            WriteFromMemory(sourceRect, handle.AddrOfPinnedObject() + byteOffset, size, stride, destinationX, destinationY);
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>Writes pixels from native memory.</summary>
    /// <param name="sourceRect">The source region.</param>
    /// <param name="buffer">The source memory.</param>
    /// <param name="bufferSize">The source size.</param>
    /// <param name="stride">The source stride.</param>
    /// <param name="destinationX">The destination X.</param>
    /// <param name="destinationY">The destination Y.</param>
    private void WriteFromMemory(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride, int destinationX, int destinationY)
    {
        WritePreamble();
        ArgumentOutOfRangeException.ThrowIfEqual(buffer, IntPtr.Zero);
        var bitsPerPixel = _pixelFormat.BitsPerPixel;
        var destination = new Int32Rect(destinationX, destinationY, sourceRect.Width, sourceRect.Height);
        if (sourceRect.X < 0 || sourceRect.Y < 0 || sourceRect.Width < 0 || sourceRect.Height < 0 || stride <= 0 || !IsInside(destination))
        {
            throw new ArgumentOutOfRangeException(nameof(sourceRect));
        }

        var rowBytes = BitmapPixelOperations.RowBytes(sourceRect.Width, bitsPerPixel);
        var required = rowBytes == 0 ? 0 : checked(((sourceRect.Y + sourceRect.Height - 1) * stride) + BitmapPixelOperations.RowBytes(sourceRect.X + sourceRect.Width, bitsPerPixel));
        if (stride < rowBytes || required > bufferSize)
        {
            throw new ArgumentException("The source buffer is too small.", nameof(bufferSize));
        }

        CopyRows(buffer, bufferSize, stride, (sourceRect, destination), bitsPerPixel);
        _dirty = true;
        WritePostscript();
    }

    /// <summary>Copies validated rows into the back buffer.</summary>
    /// <param name="buffer">The source memory.</param>
    /// <param name="bufferSize">The source size.</param>
    /// <param name="stride">The source stride.</param>
    /// <param name="regions">The source and destination regions.</param>
    /// <param name="bitsPerPixel">The pixel size in bits.</param>
    private unsafe void CopyRows(IntPtr buffer, int bufferSize, int stride, (Int32Rect Source, Int32Rect Destination) regions, int bitsPerPixel)
    {
        var source = new ReadOnlySpan<byte>((void*)buffer, bufferSize);
        var target = _buffer.AsSpan();
        var bits = regions.Source.Width * bitsPerPixel;
        for (var y = 0; y < regions.Source.Height; y++)
        {
            BitmapPixelOperations.CopyBits(
                source.Slice((regions.Source.Y + y) * stride),
                regions.Source.X * bitsPerPixel,
                target.Slice((regions.Destination.Y + y) * _stride),
                regions.Destination.X * bitsPerPixel,
                bits);
        }
    }
}
