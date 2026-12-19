// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides raw bitmap construction and pixel copying.</summary>
public partial class BitmapSource
{
    /// <summary>Gets the storage format of the bitmap.</summary>
    public virtual PixelFormat Format
    {
        get
        {
            if (GetPixelFormatOverride() is { } overridden)
            {
                return overridden;
            }

            VerifySnapshotInitialized();
            EnsureDecodedPixels();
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
            if (TryGetFreshPalette(out var fresh))
            {
                return fresh;
            }

            VerifySnapshotInitialized();
            EnsureDecodedPixels();
            return _bgraPixels is not null ? _nativePalette : throw new NotSupportedException("The encoded image's native palette is not available.");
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
        int rowBytes = RawRowBytes(pixelWidth, RawBitsPerPixel(pixelFormat));
        byte[] data = new byte[checked(rowBytes * pixelHeight)];
        for (int row = 0; row < pixelHeight; row++)
        {
            Buffer.BlockCopy(pixels, row * stride, data, row * rowBytes, rowBytes);
        }

        return CreateRawSnapshot(data, pixelWidth, pixelHeight, dpiX, dpiY, pixelFormat, palette);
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

        int rowBytes = RawRowBytes(pixelWidth, RawBitsPerPixel(pixelFormat));
        byte[] data = new byte[checked(rowBytes * pixelHeight)];
        for (int row = 0; row < pixelHeight; row++)
        {
            new ReadOnlySpan<byte>((byte*)buffer + ((nint)row * stride), rowBytes).CopyTo(data.AsSpan(row * rowBytes));
        }

        return CreateRawSnapshot(data, pixelWidth, pixelHeight, dpiX, dpiY, pixelFormat, palette);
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
        byte[]? converted = GetCopyPixelsOverride(new(copy.X, copy.Y, copy.Width, copy.Height));
        byte mask = converted is null ? (byte)0 : UnusedBitsMask(copy.Width);
        byte[] previous = mask == 0 ? Array.Empty<byte>() : new byte[1];
        byte[] rowBuffer = new byte[copy.RowBytes];
        int destination = checked(offset * elementSize);
        for (int row = 0; row < copy.Height; row++)
        {
            int destinationRow = checked(destination + (row * stride));
            if (converted is null)
            {
                CopyRawRow(copy.Y + row, copy.X, rowBuffer);
            }
            else
            {
                converted.AsSpan(row * copy.RowBytes, copy.RowBytes).CopyTo(rowBuffer);
                if (mask != 0)
                {
                    Buffer.BlockCopy(pixels, destinationRow + copy.RowBytes - 1, previous, 0, 1);
                    rowBuffer[^1] |= (byte)(previous[0] & mask);
                }
            }

            Buffer.BlockCopy(rowBuffer, 0, pixels, destinationRow, copy.RowBytes);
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
        byte[]? converted = GetCopyPixelsOverride(new(copy.X, copy.Y, copy.Width, copy.Height));
        byte mask = converted is null ? (byte)0 : UnusedBitsMask(copy.Width);
        for (int row = 0; row < copy.Height; row++)
        {
            Span<byte> destination = new((byte*)buffer + ((nint)row * stride), copy.RowBytes);
            if (converted is null)
            {
                CopyRawRow(copy.Y + row, copy.X, destination);
            }
            else
            {
                byte previous = (byte)(destination[^1] & mask);
                converted.AsSpan(row * copy.RowBytes, copy.RowBytes).CopyTo(destination);
                destination[^1] |= previous;
            }
        }
    }

    /// <summary>Creates a frozen-ready bitmap that takes ownership of tightly packed pixels without copying them.</summary>
    /// <param name="pixels">The tightly packed pixels, which the caller must not change afterwards.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="resolution">The horizontal and vertical resolution.</param>
    /// <param name="format">The pixel format, which must not be indexed.</param>
    /// <returns>The bitmap.</returns>
    internal static BitmapSource CreateFromOwnedPixels(byte[] pixels, int width, int height, (double X, double Y) resolution, PixelFormat format)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        int rowBytes = RawRowBytes(width, RawBitsPerPixel(format));
        ValidateCreate(width, height, format, null, pixels.Length, rowBytes);
        if (pixels.Length != (long)rowBytes * height)
        {
            throw new ArgumentException("The buffer must hold exactly the tightly packed rows.", nameof(pixels));
        }

        return CreateRawSnapshot(pixels, width, height, resolution.X, resolution.Y, format, null);
    }

    /// <summary>Provides region-dependent converted pixels when a derived bitmap requires them.</summary>
    /// <param name="region">The validated copy region.</param>
    /// <returns>Tightly packed rows, or null for the stored snapshot.</returns>
    internal virtual byte[]? GetCopyPixelsOverride(Int32Rect region) => null;

    /// <summary>Returns the stored pixels without copying them when they are tightly packed rows in a format, as <see cref="CopyPixels(Array, int, int)"/> would copy them.</summary>
    /// <param name="format">The format the caller needs.</param>
    /// <returns>The stored pixels, which the caller must not change, or null when the bitmap stores another format or computes its pixels on request.</returns>
    internal virtual byte[]? GetStoredPixels(PixelFormat format)
    {
        if (this is not (CachedBitmap or SnapshotBitmapSource))
        {
            return null;
        }

        VerifySnapshotInitialized();
        if (GetPixelFormatOverride() is not null)
        {
            return null;
        }

        EnsureDecodedPixels();
        if (_bgraPixels is null || (_nativePixels is null ? PixelFormats.Bgra32 : _nativeFormat) != format)
        {
            return null;
        }

        var pixels = _nativePixels ?? _bgraPixels;
        return pixels.Length == (long)RawRowBytes(_pixelWidth, RawBitsPerPixel(format)) * _pixelHeight ? pixels : null;
    }

    /// <summary>Creates an independently owned raw cached snapshot.</summary>
    /// <param name="pixels">Tightly packed pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="dpiX">The horizontal DPI.</param>
    /// <param name="dpiY">The vertical DPI.</param>
    /// <param name="format">The native pixel format.</param>
    /// <param name="palette">The indexed palette, if present.</param>
    /// <returns>A cached bitmap.</returns>
    private static CachedBitmap CreateRawSnapshot(byte[] pixels, int width, int height, double dpiX, double dpiY, PixelFormat format, BitmapPalette? palette)
    {
        var source = new SnapshotBitmapSource
        {
            _bgraPixels = palette is not null && IsIndexed(format)
                ? RawBitmapConversion.IndexedToBgra(pixels, width, height, RawBitsPerPixel(format), PaletteColors(palette))
                : RawBitmapConversion.ToBgra(pixels, format, width),
            _nativePixels = format == PixelFormats.Bgra32 ? null : pixels,
            _nativeFormat = format,
            _nativePalette = IsIndexed(format) && palette is not null ? SnapshotPalette(palette) : null,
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
        ValidateCreateBuffer(width, height, size, stride, RawBitsPerPixel(format));
    }

    /// <summary>Validates the requested raw format.</summary>
    /// <param name="format">The requested format.</param>
    /// <param name="palette">The palette for indexed formats.</param>
    private static void ValidateCreateFormat(PixelFormat format, BitmapPalette? palette)
    {
        if (palette is null && IsIndexed(format))
        {
            throw new InvalidOperationException("An indexed bitmap requires a palette.");
        }

        if (format != PixelFormats.Default)
        {
            return;
        }

        throw new ArgumentException("The default pixel format cannot be used to create a bitmap.", "pixelFormat");
    }

    /// <summary>Validates the dimensions and byte span of a source buffer.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="size">The source byte count.</param>
    /// <param name="stride">The source row stride.</param>
    /// <param name="bitsPerPixel">The native pixel size.</param>
    private static void ValidateCreateBuffer(int width, int height, int size, int stride, int bitsPerPixel)
    {
        const int BitsPerByte = 8;
        if (width < 0 || height < 0)
        {
            throw new OverflowException();
        }

        if (width == 0 || height == 0 || stride <= 0 || size < 0)
        {
            throw new ArgumentException("The bitmap dimensions or buffer are invalid.");
        }

        long rowBytes = (((long)width * bitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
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

    /// <summary>Gets the storage size of a raw format.</summary>
    /// <param name="format">The native format.</param>
    /// <returns>Bits per pixel.</returns>
    private static int RawBitsPerPixel(PixelFormat format) => format.BitsPerPixel;

    /// <summary>Reports whether a format stores palette indices.</summary>
    /// <param name="format">The native format.</param>
    /// <returns>Whether the format is indexed.</returns>
    private static bool IsIndexed(PixelFormat format) => format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 ||
        format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8;

    /// <summary>Calculates a packed row's byte count.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="bitsPerPixel">Bits per pixel.</param>
    /// <returns>The minimum row byte count.</returns>
    private static int RawRowBytes(int width, int bitsPerPixel)
    {
        const int BitsPerByte = 8;
        return checked(((width * bitsPerPixel) + BitsPerByte - 1) / BitsPerByte);
    }

    /// <summary>Captures palette colors as ARGB channel values.</summary>
    /// <param name="palette">The source palette.</param>
    /// <returns>The packed colors.</returns>
    private static uint[] PaletteColors(BitmapPalette palette)
    {
        var colors = palette.Colors;
        var result = new uint[colors.Count];
        for (int index = 0; index < result.Length; index++)
        {
            var color = colors[index];
            result[index] = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        }

        return result;
    }

    /// <summary>Captures the byte-channel colors exposed by WPF's bitmap palette.</summary>
    /// <param name="palette">The supplied palette.</param>
    /// <returns>The independently owned palette.</returns>
    private static BitmapPalette SnapshotPalette(BitmapPalette palette)
    {
        var original = palette.Colors;
        var colors = new Color[original.Count];
        for (int index = 0; index < colors.Length; index++)
        {
            var color = original[index];
            colors[index] = Color.FromArgb(color.A, color.R, color.G, color.B);
        }

        return new(colors);
    }

    /// <summary>Validates a raw pixel copy and resolves empty dimensions.</summary>
    /// <param name="rect">The requested source region.</param>
    /// <param name="bufferSize">The destination byte count.</param>
    /// <param name="stride">The destination stride.</param>
    /// <returns>The normalized copy region.</returns>
    private (int X, int Y, int Width, int Height, int RowBytes) ValidateCopy(Int32Rect rect, uint bufferSize, int stride)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);
        int width = rect.Width <= 0 ? _pixelWidth : rect.Width;
        int height = rect.Height <= 0 ? _pixelHeight : rect.Height;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, _pixelWidth, "sourceRect.Width");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, _pixelHeight, "sourceRect.Height");
        int rowBytes = RawRowBytes(width, RawBitsPerPixel(Format));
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

        return (rect.X, rect.Y, width, height, rowBytes);
    }

    /// <summary>Gets the mask of unused low bits in the last byte of a packed row.</summary>
    /// <param name="width">The copied pixel width.</param>
    /// <returns>A mask of bits outside the copied region.</returns>
    private byte UnusedBitsMask(int width)
    {
        const int BitsPerByte = 8;
        int used = (int)(((long)width * RawBitsPerPixel(Format)) % BitsPerByte);
        return used == 0 ? (byte)0 : (byte)((1 << (BitsPerByte - used)) - 1);
    }

    /// <summary>Gets native bytes for a raw snapshot.</summary>
    /// <returns>The internal pixel data.</returns>
    private byte[] GetRawPixels()
    {
        EnsureDecodedPixels();
        return _nativePixels ?? _bgraPixels ?? throw new NotSupportedException("Copying encoded image pixels in their native format is not yet supported.");
    }

    /// <summary>Copies one region row, repacking a non-byte-aligned indexed start.</summary>
    /// <param name="y">The source row.</param>
    /// <param name="x">The source column.</param>
    /// <param name="destination">The complete destination row.</param>
    private void CopyRawRow(int y, int x, Span<byte> destination)
    {
        const int BitsPerByte = 8;
        int bits = RawBitsPerPixel(Format);
        int sourceStride = RawRowBytes(_pixelWidth, bits);
        int bitOffset = checked(x * bits);
        int shift = bitOffset % BitsPerByte;
        int start = checked((y * sourceStride) + (bitOffset / BitsPerByte));
        byte[] source = GetRawPixels();
        if (shift == 0)
        {
            source.AsSpan(start, destination.Length).CopyTo(destination);
            return;
        }

        int end = checked((y + 1) * sourceStride);
        for (int index = 0; index < destination.Length; index++)
        {
            int position = start + index;
            int value = source[position] << shift;
            if (position + 1 < end)
            {
                value |= source[position + 1] >> (BitsPerByte - shift);
            }

            destination[index] = unchecked((byte)value);
        }
    }
}
