// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation.Native;

namespace System.Windows.Interop;

/// <summary>Holds a bitmap that is read from a native bitmap, a native icon or a memory section.</summary>
/// <remarks>A bitmap made from a memory section reads the section live in <c>CopyPixels</c> and draws the section as it was at the last invalidation.</remarks>
public sealed class InteropBitmap : BitmapSource
{
    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bytes in one 32 bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The mask of a full byte.</summary>
    private const int ByteMask = 0xFF;

    /// <summary>The formats that the render thread of WPF reads straight from the bitmap, so that an invalidated rectangle is copied alone.</summary>
    private static readonly PixelFormat[] RenderFormats =
    [
        PixelFormats.Indexed1,
        PixelFormats.BlackWhite,
        PixelFormats.Indexed2,
        PixelFormats.Gray2,
        PixelFormats.Indexed4,
        PixelFormats.Gray4,
        PixelFormats.Indexed8,
        PixelFormats.Gray8,
        PixelFormats.Bgr555,
        PixelFormats.Bgr565,
        PixelFormats.Bgr32,
        PixelFormats.Bgra32,
        PixelFormats.Pbgra32,
    ];

    /// <summary>The mapped section, or null when the bitmap was made from a native bitmap or icon.</summary>
    private SectionView? _section;

    /// <summary>The pixel format of the section.</summary>
    private PixelFormat _sectionFormat;

    /// <summary>The offset of the first row in the section.</summary>
    private int _sectionOffset;

    /// <summary>The distance in bytes between the rows of the section.</summary>
    private int _sectionStride;

    /// <summary>The copy of the section, with the rows packed.</summary>
    private byte[] _pixels = [];

    /// <summary>The width in pixels.</summary>
    private int _width;

    /// <summary>The height in pixels.</summary>
    private int _height;

    /// <summary>Whether the pixels changed since the bitmap snapshot was made.</summary>
    private bool _dirty;

    /// <summary>Initializes a new instance of the <see cref="InteropBitmap"/> class with no image, for the freezable infrastructure.</summary>
    internal InteropBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InteropBitmap"/> class from finished pixels.</summary>
    /// <param name="pixels">The bitmap that holds the pixels.</param>
    private InteropBitmap(BitmapSource pixels)
    {
        _width = pixels.PixelWidth;
        _height = pixels.PixelHeight;
        InitializeFrom(pixels);
    }

    /// <inheritdoc/>
    public override int PixelWidth => _width;

    /// <inheritdoc/>
    public override int PixelHeight => _height;

    /// <inheritdoc/>
    public override double DpiX => BitmapPixelOperations.DefaultDpi;

    /// <inheritdoc/>
    public override double DpiY => BitmapPixelOperations.DefaultDpi;

    /// <summary>Marks the whole bitmap as changed, so it is read again.</summary>
    public void Invalidate() => Invalidate(null);

    /// <summary>Marks part of the bitmap as changed, so that it is read again from the memory section. A bitmap without a section only raises the change.</summary>
    /// <param name="dirtyRect">The changed part of the bitmap, or null for the whole bitmap.</param>
    /// <exception cref="ArgumentOutOfRangeException">The rectangle has a negative part or reaches outside the bitmap.</exception>
    public void Invalidate(Int32Rect? dirtyRect)
    {
        if (dirtyRect is { } rect)
        {
            if (IsOutside(rect))
            {
                throw new ArgumentOutOfRangeException(nameof(dirtyRect));
            }

            if (!rect.HasArea)
            {
                return;
            }
        }

        WritePreamble();
        if (_section is not null)
        {
            CopyFromSection(DirtyArea(dirtyRect));
            _dirty = true;
        }

        WritePostscript();
    }

    /// <summary>Creates a bitmap from a native bitmap handle.</summary>
    /// <param name="bitmap">The native bitmap handle.</param>
    /// <param name="palette">The native palette handle, or zero.</param>
    /// <param name="sourceRect">The part of the bitmap to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options, or null.</param>
    /// <returns>The bitmap.</returns>
    internal static InteropBitmap FromBitmap(IntPtr bitmap, IntPtr palette, Int32Rect sourceRect, BitmapSizeOptions? sizeOptions)
    {
        if (TryFromWic(bitmap, palette, false, sourceRect, sizeOptions) is { } native)
        {
            return native;
        }

        if (!InteropImageReader.TryReadBitmap(InteropNative.Current, bitmap, palette, out var width, out var height, out var format, out var pixels))
        {
            throw new ArgumentException("The handle is not a bitmap that can be read.", nameof(bitmap));
        }

        pixels = InteropBitmapPipeline.Apply(pixels, ref width, ref height, sourceRect, sizeOptions, straightAlpha: false);
        return new(Create(width, height, BitmapPixelOperations.DefaultDpi, BitmapPixelOperations.DefaultDpi, format, null, pixels, width * BytesPerPixel));
    }

    /// <summary>Creates a bitmap from a native icon handle.</summary>
    /// <param name="icon">The native icon handle.</param>
    /// <param name="sourceRect">The part of the icon to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options, or null.</param>
    /// <returns>The bitmap.</returns>
    internal static InteropBitmap FromIcon(IntPtr icon, Int32Rect sourceRect, BitmapSizeOptions? sizeOptions)
    {
        if (TryFromWic(icon, 0, true, sourceRect, sizeOptions) is { } native)
        {
            return native;
        }

        if (!InteropImageReader.TryReadIcon(InteropNative.Current, icon, out var image))
        {
            throw new ArgumentException("The handle is not an icon that can be read.", nameof(icon));
        }

        var width = image.Width;
        var height = image.Height;
        var pixels = InteropBitmapPipeline.Apply(image.Bgra, ref width, ref height, sourceRect, sizeOptions, straightAlpha: true);
        return new(Create(width, height, BitmapPixelOperations.DefaultDpi, BitmapPixelOperations.DefaultDpi, PixelFormats.Bgra32, null, pixels, width * BytesPerPixel));
    }

    /// <summary>Creates a bitmap from a memory section.</summary>
    /// <param name="section">The section handle.</param>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="stride">The distance in bytes between rows.</param>
    /// <param name="offset">The offset of the first row in the section.</param>
    /// <returns>The bitmap.</returns>
    internal static InteropBitmap FromSection(IntPtr section, int pixelWidth, int pixelHeight, PixelFormat format, int stride, int offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        var rowBytes = BitmapPixelOperations.RowBytes(pixelWidth, format.BitsPerPixel);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, rowBytes);
        var length = checked(offset + ((long)(pixelHeight - 1) * stride) + rowBytes);
        var native = InteropNative.Current;
        var view = native.MapSection(section, length);
        if (view == IntPtr.Zero)
        {
            throw new ArgumentException("The memory section cannot be mapped.", nameof(section));
        }

        InteropBitmap bitmap = new()
        {
            _section = new(native, view, length),
            _sectionFormat = format,
            _sectionOffset = offset,
            _sectionStride = stride,
            _width = pixelWidth,
            _height = pixelHeight,
            _pixels = new byte[checked(rowBytes * pixelHeight)],
        };
        bitmap.CopyFromSection(new(0, 0, pixelWidth, pixelHeight));
        bitmap._dirty = true;
        return bitmap;
    }

    /// <inheritdoc/>
    internal override void EnsureImageCreated()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        SetDeferredSnapshot(Create(_width, _height, DpiX, DpiY, _sectionFormat, DefaultPalette(_sectionFormat), _pixels, BitmapPixelOperations.RowBytes(_width, _sectionFormat.BitsPerPixel)));
    }

    /// <inheritdoc/>
    internal override byte[]? GetCopyPixelsOverride(Int32Rect region)
    {
        if (_section is null)
        {
            return null;
        }

        var bitsPerPixel = _sectionFormat.BitsPerPixel;
        var rowBytes = BitmapPixelOperations.RowBytes(region.Width, bitsPerPixel);
        var rows = new byte[checked(rowBytes * region.Height)];
        for (var row = 0; row < region.Height; row++)
        {
            ReadSectionRow(region.Y + row, region.X, rows.AsSpan(row * rowBytes, rowBytes));
        }

        var unusedBits = (region.Width * bitsPerPixel) % BitsPerByte;
        if (unusedBits != 0)
        {
            for (var row = 1; row <= region.Height; row++)
            {
                rows[(row * rowBytes) - 1] &= unchecked((byte)(ByteMask << (BitsPerByte - unusedBits)));
            }
        }

        return rows;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new InteropBitmap();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrom((InteropBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrom((InteropBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFrom((InteropBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFrom((InteropBitmap)sourceFreezable);
    }

    /// <summary>Gets the palette of an indexed section format, which the section does not carry: a grey ramp.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The palette, or null for formats without one.</returns>
    private static BitmapPalette? DefaultPalette(PixelFormat format) => format.Id switch
    {
        PixelFormatId.Indexed1 => BitmapPalettes.BlackAndWhite,
        PixelFormatId.Indexed2 => BitmapPalettes.Gray4,
        PixelFormatId.Indexed4 => BitmapPalettes.Gray16,
        PixelFormatId.Indexed8 => BitmapPalettes.Gray256,
        _ => null,
    };

    /// <summary>Reports whether the render thread of WPF reads a pixel format straight from the bitmap.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True when only an invalidated rectangle is copied again.</returns>
    private static bool IsRenderFormat(PixelFormat format) => Array.IndexOf(RenderFormats, format) >= 0;

    /// <summary>Creates a bitmap from a native bitmap or icon with the imaging component of Windows, as WPF does.</summary>
    /// <param name="handle">The bitmap or icon handle.</param>
    /// <param name="palette">The palette handle, or zero.</param>
    /// <param name="isIcon">Whether the handle is an icon.</param>
    /// <param name="sourceRect">The part to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options, or null.</param>
    /// <returns>The bitmap, or null when the platform is not Windows or the native services are not those of the system.</returns>
    private static InteropBitmap? TryFromWic(IntPtr handle, IntPtr palette, bool isIcon, Int32Rect sourceRect, BitmapSizeOptions? sizeOptions)
    {
        if (!OperatingSystem.IsWindows() || InteropNative.Current is not SystemInteropNative)
        {
            return null;
        }

        var result = WicNativeBitmap.TryRead(handle, palette, isIcon, sourceRect, sizeOptions);
        const double dpi = BitmapPixelOperations.DefaultDpi;
        return result is null ? null : new(Create(result.Width, result.Height, dpi, dpi, result.Format, result.Palette, result.Pixels, result.Stride));
    }

    /// <summary>Reports whether a rectangle has a negative part or reaches outside the bitmap.</summary>
    /// <param name="rect">The rectangle in pixels.</param>
    /// <returns>True when the rectangle is not inside the bitmap.</returns>
    private bool IsOutside(Int32Rect rect) =>
        rect.X < 0 || rect.Y < 0 || rect.Width < 0 || rect.Height < 0 || rect.X > _width - rect.Width || rect.Y > _height - rect.Height;

    /// <summary>Gets the part of the bitmap that an invalidation copies again: WPF caches a bitmap of another format again as a whole.</summary>
    /// <param name="dirtyRect">The invalidated rectangle, or null for the whole bitmap.</param>
    /// <returns>The rectangle to copy.</returns>
    private Int32Rect DirtyArea(Int32Rect? dirtyRect) =>
        dirtyRect is { } rect && IsRenderFormat(_sectionFormat) ? rect : new(0, 0, _width, _height);

    /// <summary>Gets the packed rows of the bitmap as they are now: the live section, or the pixels that a copy of the bitmap holds.</summary>
    /// <returns>A new array of packed rows.</returns>
    private byte[] SnapshotPixels()
    {
        if (_section is null)
        {
            return (byte[])_pixels.Clone();
        }

        var rowBytes = BitmapPixelOperations.RowBytes(_width, _sectionFormat.BitsPerPixel);
        var rows = new byte[checked(rowBytes * _height)];
        for (var row = 0; row < _height; row++)
        {
            ReadSectionRow(row, 0, rows.AsSpan(row * rowBytes, rowBytes));
        }

        return rows;
    }

    /// <summary>Reads one row of the live section, shifting the bits when the first pixel does not start on a byte.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The first pixel.</param>
    /// <param name="destination">The packed bytes.</param>
    private unsafe void ReadSectionRow(int row, int column, Span<byte> destination)
    {
        var bitsPerPixel = _sectionFormat.BitsPerPixel;
        var rowBytes = BitmapPixelOperations.RowBytes(_width, bitsPerPixel);
        var bitOffset = column * bitsPerPixel;
        var shift = bitOffset % BitsPerByte;
        var start = bitOffset / BitsPerByte;
        var source = new ReadOnlySpan<byte>((byte*)_section!.Address + _sectionOffset + ((long)row * _sectionStride), rowBytes);
        if (shift == 0)
        {
            source.Slice(start, destination.Length).CopyTo(destination);
        }
        else
        {
            for (var index = 0; index < destination.Length; index++)
            {
                var value = source[start + index] << shift;
                if (start + index + 1 < rowBytes)
                {
                    value |= source[start + index + 1] >> (BitsPerByte - shift);
                }

                destination[index] = unchecked((byte)value);
            }
        }

        GC.KeepAlive(_section);
    }

    /// <summary>Adopts the image and the section of another instance.</summary>
    /// <param name="source">The bitmap to copy.</param>
    private void CopyFrom(InteropBitmap source)
    {
        _width = source._width;
        _height = source._height;
        _sectionFormat = source._sectionFormat;
        _pixels = source.SnapshotPixels();
        _section = null;
        _dirty = _pixels.Length != 0;
    }

    /// <summary>Copies a rectangle of the section into the packed pixels.</summary>
    /// <param name="rect">The rectangle, in pixels.</param>
    private unsafe void CopyFromSection(Int32Rect rect)
    {
        var bitsPerPixel = _sectionFormat.BitsPerPixel;
        var rowBytes = BitmapPixelOperations.RowBytes(_width, bitsPerPixel);
        var firstByte = rect.X * bitsPerPixel / BitsPerByte;
        var endByte = (((rect.X + rect.Width) * bitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var address = (byte*)_section!.Address;
        for (var row = rect.Y; row < rect.Y + rect.Height; row++)
        {
            var source = new ReadOnlySpan<byte>(address + _sectionOffset + ((long)row * _sectionStride) + firstByte, endByte - firstByte);
            source.CopyTo(_pixels.AsSpan((row * rowBytes) + firstByte, endByte - firstByte));
        }

        GC.KeepAlive(_section);
    }
}
