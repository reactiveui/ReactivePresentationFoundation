// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides raw bitmap construction and pixel copying.</summary>
public partial class BitmapSource
{
    /// <summary>The byte count of one BGRA32 pixel.</summary>
    private const int BgraBytesPerPixel = 4;

    /// <summary>Gets the storage format of the bitmap.</summary>
    public virtual PixelFormat Format
    {
        get
        {
            VerifySnapshotInitialized();
            if (_bgraPixels is null)
            {
                throw new NotSupportedException("The encoded image's native pixel format is not available.");
            }

            return _nativePixels is null ? PixelFormats.Bgra32 : _nativeFormat;
        }
    }

    /// <summary>Gets the bitmap palette.</summary>
    public virtual BitmapPalette? Palette
    {
        get
        {
            VerifySnapshotInitialized();
            return _bgraPixels is not null ? null : throw new NotSupportedException("The encoded image's native palette is not available.");
        }
    }

    /// <summary>Creates a cached bitmap from an array of pixel data.</summary>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="pixelFormat">The storage format.</param>
    /// <param name="palette">The palette, if required.</param>
    /// <param name="pixels">The source pixel array.</param>
    /// <param name="stride">The byte distance between rows.</param>
    /// <returns>The bitmap snapshot.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF defines this exact eight-parameter overload.")]
    public static BitmapSource Create(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette, Array pixels, int stride)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        int elementSize = PixelArrayElementSize(pixels);
        int size = checked(elementSize * pixels.Length);
        ValidateCreate(pixelWidth, pixelHeight, pixelFormat, palette, size, stride);
        int rowBytes = checked(pixelWidth * RawBytesPerPixel(pixelFormat));
        byte[] data = new byte[checked(rowBytes * pixelHeight)];
        for (int row = 0; row < pixelHeight; row++)
        {
            Buffer.BlockCopy(pixels, row * stride, data, row * rowBytes, rowBytes);
        }

        return CreateRawSnapshot(data, pixelWidth, pixelHeight, dpiX, dpiY, pixelFormat);
    }

    /// <summary>Creates a cached bitmap from an unmanaged pixel buffer.</summary>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="pixelFormat">The storage format.</param>
    /// <param name="palette">The palette, if required.</param>
    /// <param name="buffer">The source buffer.</param>
    /// <param name="bufferSize">The size of the buffer in bytes.</param>
    /// <param name="stride">The byte distance between rows.</param>
    /// <returns>The bitmap snapshot.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF defines this exact nine-parameter overload.")]
    public static unsafe BitmapSource Create(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette, IntPtr buffer, int bufferSize, int stride)
    {
        ValidateCreate(pixelWidth, pixelHeight, pixelFormat, palette, bufferSize, stride);
        if (buffer == IntPtr.Zero)
        {
            throw new ArgumentException("The pixel buffer cannot be null.");
        }

        int rowBytes = checked(pixelWidth * RawBytesPerPixel(pixelFormat));
        byte[] data = new byte[checked(rowBytes * pixelHeight)];
        for (int row = 0; row < pixelHeight; row++)
        {
            new ReadOnlySpan<byte>((byte*)buffer + ((nint)row * stride), rowBytes).CopyTo(data.AsSpan(row * rowBytes));
        }

        return CreateRawSnapshot(data, pixelWidth, pixelHeight, dpiX, dpiY, pixelFormat);
    }

    /// <summary>Creates a modifiable copy of this bitmap source.</summary>
    /// <returns>The copied bitmap source.</returns>
    public new BitmapSource Clone() => (BitmapSource)base.Clone();

    /// <summary>Creates a modifiable copy using current property values.</summary>
    /// <returns>The copied bitmap source.</returns>
    public new BitmapSource CloneCurrentValue() => (BitmapSource)base.CloneCurrentValue();

    /// <summary>Copies a rectangular pixel region into an array.</summary>
    /// <param name="sourceRect">The source region, or empty for the entire bitmap.</param>
    /// <param name="pixels">The destination array.</param>
    /// <param name="stride">The destination stride in bytes.</param>
    /// <param name="offset">The destination offset in array elements.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "WPF explicitly throws IndexOutOfRangeException for an offset at the array end.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2409", Justification = "WPF explicitly throws IndexOutOfRangeException for an offset at the array end.")]
    public virtual void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
    {
        VerifySnapshotInitialized();
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Rank != 1)
        {
            throw new ArgumentException("The pixel array must have one dimension.", nameof(pixels));
        }

        if (offset < 0)
        {
            throw new OverflowException();
        }

        int elementSize = PixelArrayElementSize(pixels);
        uint bufferSize = checked((uint)elementSize * unchecked((uint)(pixels.Length - offset)));
        if (offset >= pixels.Length)
        {
            throw new IndexOutOfRangeException();
        }

        var copy = ValidateCopy(sourceRect, bufferSize, stride);
        byte[] source = GetRawPixels();
        int destination = checked(offset * elementSize);
        for (int row = 0; row < copy.Height; row++)
        {
            int sourceOffset = checked((((copy.Y + row) * _pixelWidth) + copy.X) * RawBytesPerPixel(Format));
            Buffer.BlockCopy(source, sourceOffset, pixels, checked(destination + (row * stride)), copy.RowBytes);
        }
    }

    /// <summary>Copies the entire bitmap into an array.</summary>
    /// <param name="pixels">The destination array.</param>
    /// <param name="stride">The destination stride in bytes.</param>
    /// <param name="offset">The destination offset in array elements.</param>
    public virtual void CopyPixels(Array pixels, int stride, int offset) => CopyPixels(Int32Rect.Empty, pixels, stride, offset);

    /// <summary>Copies a rectangular pixel region into an unmanaged buffer.</summary>
    /// <param name="sourceRect">The source region, or empty for the entire bitmap.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="bufferSize">The size of the buffer in bytes.</param>
    /// <param name="stride">The destination stride in bytes.</param>
    public virtual unsafe void CopyPixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride)
    {
        VerifySnapshotInitialized();
        ArgumentNullException.ThrowIfNull((void*)buffer, nameof(buffer));
        var copy = ValidateCopy(sourceRect, unchecked((uint)bufferSize), stride);
        byte[] source = GetRawPixels();
        for (int row = 0; row < copy.Height; row++)
        {
            int sourceOffset = checked((((copy.Y + row) * _pixelWidth) + copy.X) * RawBytesPerPixel(Format));
            Span<byte> destination = new((byte*)buffer + ((nint)row * stride), copy.RowBytes);
            source.AsSpan(sourceOffset, copy.RowBytes).CopyTo(destination);
        }
    }

    /// <summary>Creates an independently owned raw cached snapshot.</summary>
    /// <param name="pixels">Tightly packed pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="dpiX">The horizontal DPI.</param>
    /// <param name="dpiY">The vertical DPI.</param>
    /// <param name="format">The native pixel format.</param>
    /// <returns>A cached bitmap.</returns>
    private static CachedBitmap CreateRawSnapshot(byte[] pixels, int width, int height, double dpiX, double dpiY, PixelFormat format)
    {
        var source = new BitmapSource
        {
            _bgraPixels = RawBitmapConversion.ToBgra(pixels, format),
            _nativePixels = format == PixelFormats.Bgra32 ? null : pixels,
            _nativeFormat = format,
            _pixelWidth = width,
            _pixelHeight = height,
            _dpiX = dpiX,
            _dpiY = dpiY,
            _hasData = true,
        };
        return CachedBitmap.FromRawSnapshot(source);
    }

    /// <summary>Checks creation dimensions, format and row storage.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="format">The requested format.</param>
    /// <param name="palette">The requested palette.</param>
    /// <param name="size">The number of available bytes.</param>
    /// <param name="stride">The source row stride.</param>
    private static void ValidateCreate(int width, int height, PixelFormat format, BitmapPalette? palette, int size, int stride)
    {
        ValidateCreateFormat(format, palette);
        ValidateCreateBuffer(width, height, size, stride, RawBytesPerPixel(format));
    }

    /// <summary>Validates the currently supported raw format.</summary>
    /// <param name="format">The requested format.</param>
    /// <param name="palette">The palette for indexed formats.</param>
    private static void ValidateCreateFormat(PixelFormat format, BitmapPalette? palette)
    {
        if (palette is null && (format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 || format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8))
        {
            throw new InvalidOperationException("An indexed bitmap requires a palette.");
        }

        if (format == PixelFormats.Default)
        {
            throw new ArgumentException("The default pixel format cannot be used to create a bitmap.", "pixelFormat");
        }

        if (RawBytesPerPixel(format) != 0)
        {
            return;
        }

        throw new NotSupportedException("The raw pixel format is not yet supported.");
    }

    /// <summary>Validates the dimensions and byte span of a source buffer.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="size">The source byte count.</param>
    /// <param name="stride">The source row stride.</param>
    /// <param name="bytesPerPixel">The native pixel size.</param>
    private static void ValidateCreateBuffer(int width, int height, int size, int stride, int bytesPerPixel)
    {
        if (width < 0 || height < 0)
        {
            throw new OverflowException();
        }

        if (width == 0 || height == 0 || stride <= 0 || size < 0)
        {
            throw new ArgumentException("The bitmap dimensions or buffer are invalid.");
        }

        long rowBytes = (long)width * bytesPerPixel;
        long required = ((long)(height - 1) * stride) + rowBytes;
        if (rowBytes <= stride && required <= size)
        {
            return;
        }

        throw new ArgumentException("The pixel buffer is too small for the bitmap.");
    }

    /// <summary>Returns the WPF-supported primitive array element size.</summary>
    /// <param name="pixels">The pixel array.</param>
    /// <returns>The element size in bytes.</returns>
    private static int PixelArrayElementSize(Array pixels)
    {
        if (pixels.Rank != 1)
        {
            throw new ArgumentException("The pixel array must have one dimension.", nameof(pixels));
        }

        return pixels switch
        {
            byte[] => sizeof(byte),
            short[] or ushort[] => sizeof(short),
            int[] or uint[] or float[] => sizeof(int),
            double[] => sizeof(double),
            _ => throw new ArgumentException("The pixel array type is unsupported."),
        };
    }

    /// <summary>Gets the storage size of a supported byte-aligned raw format.</summary>
    /// <param name="format">The native format.</param>
    /// <returns>Bytes per pixel, or zero when unsupported.</returns>
    private static int RawBytesPerPixel(PixelFormat format)
    {
        const int ThreeBytes = 3;
        if (format == PixelFormats.Gray8)
        {
            return 1;
        }

        if (format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24)
        {
            return ThreeBytes;
        }

        return format == PixelFormats.Bgra32 || format == PixelFormats.Bgr32 ? BgraBytesPerPixel : 0;
    }

    /// <summary>Validates a raw pixel copy and resolves empty dimensions.</summary>
    /// <param name="rect">The requested source region.</param>
    /// <param name="bufferSize">The destination byte count.</param>
    /// <param name="stride">The destination stride.</param>
    /// <returns>The normalized copy region.</returns>
    private (int X, int Y, int Height, int RowBytes) ValidateCopy(Int32Rect rect, uint bufferSize, int stride)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);
        int width = rect.Width <= 0 ? _pixelWidth : rect.Width;
        int height = rect.Height <= 0 ? _pixelHeight : rect.Height;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, _pixelWidth, "sourceRect.Width");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, _pixelHeight, "sourceRect.Height");
        int rowBytes = checked(width * RawBytesPerPixel(Format));
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, rowBytes);
        uint required = checked(((uint)stride * (uint)(height - 1)) + (uint)rowBytes);
        ArgumentOutOfRangeException.ThrowIfLessThan(bufferSize, required);
        if (rect.X < 0 || rect.Y < 0)
        {
            throw new OverflowException();
        }

        if ((long)rect.X + width > _pixelWidth || (long)rect.Y + height > _pixelHeight)
        {
            throw new ArgumentException("The source rectangle is outside the bitmap.");
        }

        return (rect.X, rect.Y, height, rowBytes);
    }

    /// <summary>Gets native bytes for a raw snapshot.</summary>
    /// <returns>The internal pixel data.</returns>
    private byte[] GetRawPixels() => _nativePixels ?? _bgraPixels ?? throw new NotSupportedException("Copying encoded image pixels in their native format is not yet supported.");
}
