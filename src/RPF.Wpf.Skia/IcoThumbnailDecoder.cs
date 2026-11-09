// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Reconstructs the native-format thumbnail exposed by a decoded ICO frame.</summary>
internal static class IcoThumbnailDecoder
{
    /// <summary>The maximum size of an encoded image payload.</summary>
    private const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>The maximum supported image dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The maximum decoded image area.</summary>
    private const int MaximumPixels = 67_108_864;

    /// <summary>The size of the supported BITMAPINFOHEADER.</summary>
    private const int InfoHeaderSize = 40;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of bytes in a color table entry or BGRA pixel.</summary>
    private const int ColorBytes = 4;

    /// <summary>The red component offset in an RGBQUAD.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha component offset in an RGBQUAD.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of bytes in a BGR pixel.</summary>
    private const int BgrBytes = 3;

    /// <summary>The DIB height includes the image and mask.</summary>
    private const int HeightMultiplier = 2;

    /// <summary>The maximum number of palette entries.</summary>
    private const uint MaximumPaletteColors = 256;

    /// <summary>The true-color depth without alpha.</summary>
    private const int BgrDepth = 24;

    /// <summary>The true-color depth with alpha.</summary>
    private const int BgraDepth = 32;

    /// <summary>The depth of a packed four-bit palette index.</summary>
    private const int Indexed4Depth = 4;

    /// <summary>The little-endian PNG signature.</summary>
    private const ulong PngSignature = 0x0a1a0a0d474e5089;

    /// <summary>The resolution WPF exposes for ICO thumbnails.</summary>
    private const double ThumbnailDpi = 96;

    /// <summary>The error describing malformed image data.</summary>
    private const string InvalidImage = "The icon thumbnail image data cannot be decoded.";

    /// <summary>Decodes one entry into an independent, frozen native-format thumbnail.</summary>
    /// <param name="payload">The image payload, without the ICO directory.</param>
    /// <param name="primary">The corresponding frozen, straight-alpha BGRA32 frame.</param>
    /// <returns>The frozen thumbnail.</returns>
    /// <exception cref="FormatException">The payload is malformed or does not match the frame.</exception>
    /// <exception cref="NotSupportedException">The DIB header, compression, or depth is unsupported.</exception>
    internal static BitmapSource Decode(ReadOnlySpan<byte> payload, BitmapSource primary)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ValidatePrimary(payload, primary);
        if (payload.Length >= sizeof(ulong) && BinaryPrimitives.ReadUInt64LittleEndian(payload) == PngSignature)
        {
            return CopyPrimary(primary);
        }

        if (IcoRgb555Decoder.IsRgb555(payload))
        {
            int stride = checked(primary.PixelWidth * sizeof(ushort));
            byte[] rgbPixels = IcoRgb555Decoder.Decode(payload, primary.PixelWidth, primary.PixelHeight, thumbnail: true);
            var thumbnail = BitmapSource.Create(primary.PixelWidth, primary.PixelHeight, ThumbnailDpi, ThumbnailDpi, PixelFormats.Bgr565, null, rgbPixels, stride);
            thumbnail.Freeze();
            return thumbnail;
        }

        Layout layout = ReadLayout(payload, primary);
        if (layout.Depth == BgraDepth)
        {
            // The primary decoder already implements the legacy all-zero-alpha AND-mask fallback.
            return CopyPrimary(primary);
        }

        BitmapPalette? palette = ReadPalette(payload, layout);
        byte[] pixels = palette is null ? CopyNativeRows(payload, layout) : MapIndexedRows(payload, layout, palette);
        PixelFormat format = layout.Depth switch
        {
            1 => PixelFormats.Indexed1,
            Indexed4Depth => PixelFormats.Indexed4,
            BitsPerByte => PixelFormats.Indexed8,
            _ => PixelFormats.Bgr24,
        };
        var result = BitmapSource.Create(layout.Width, layout.Height, ThumbnailDpi, ThumbnailDpi, format, palette, pixels, layout.RowBytes);
        result.Freeze();
        return result;
    }

    /// <summary>Checks the trusted decoder output and bounds before allocating thumbnail buffers.</summary>
    /// <param name="payload">The encoded image payload.</param>
    /// <param name="primary">The primary frame snapshot.</param>
    private static void ValidatePrimary(ReadOnlySpan<byte> payload, BitmapSource primary)
    {
        if (payload.IsEmpty || payload.Length > MaximumEncodedBytes || primary.PixelWidth is <= 0 or > MaximumDimension ||
            primary.PixelHeight is <= 0 or > MaximumDimension || (long)primary.PixelWidth * primary.PixelHeight > MaximumPixels)
        {
            throw new FormatException(InvalidImage);
        }

        if (primary.IsFrozen && primary.Format == PixelFormats.Bgra32)
        {
            return;
        }

        throw new ArgumentException("The primary icon frame must be a frozen BGRA32 snapshot.", nameof(primary));
    }

    /// <summary>Copies an already decoded BGRA32 frame while preserving straight alpha.</summary>
    /// <param name="primary">The primary frame snapshot.</param>
    /// <returns>An independent frozen BGRA32 thumbnail.</returns>
    private static BitmapSource CopyPrimary(BitmapSource primary)
    {
        int stride = primary.PixelWidth * ColorBytes;
        var pixels = new byte[checked(stride * primary.PixelHeight)];
        primary.CopyPixels(pixels, stride, 0);
        var result = BitmapSource.Create(primary.PixelWidth, primary.PixelHeight, ThumbnailDpi, ThumbnailDpi, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    /// <summary>Reads and validates the uncompressed BITMAPINFOHEADER image layout.</summary>
    /// <param name="payload">The DIB image payload.</param>
    /// <param name="primary">The decoded primary frame used to check dimensions.</param>
    /// <returns>The validated row and palette offsets.</returns>
    private static Layout ReadLayout(ReadOnlySpan<byte> payload, BitmapSource primary)
    {
        const int DepthOffset = 14;
        const int ColorsUsedOffset = 32;
        ValidateHeader(payload);
        int depth = BinaryPrimitives.ReadUInt16LittleEndian(payload[DepthOffset..]);
        ValidateDimensions(payload, primary, depth);

        int width = primary.PixelWidth;
        uint colorsUsed = BinaryPrimitives.ReadUInt32LittleEndian(payload[ColorsUsedOffset..]);
        uint maximumColors = depth <= BitsPerByte ? 1U << depth : MaximumPaletteColors;
        if (colorsUsed > maximumColors)
        {
            throw new FormatException(InvalidImage);
        }

        int colorCount = colorsUsed == 0 && depth <= BitsPerByte ? 1 << depth : (int)colorsUsed;
        int imageOffset = InfoHeaderSize + (colorCount * ColorBytes);
        int rowBytes = ((width * depth) + BitsPerByte - 1) / BitsPerByte;
        int imageStride = (rowBytes + ColorBytes - 1) & ~(ColorBytes - 1);
        int maskStride = ((width + BgraDepth - 1) / BgraDepth) * ColorBytes;
        long maskOffset = imageOffset + ((long)imageStride * primary.PixelHeight);
        long requiredBytes = maskOffset + (depth == BgraDepth ? 0 : (long)maskStride * primary.PixelHeight);
        if (requiredBytes > payload.Length)
        {
            throw new FormatException(InvalidImage);
        }

        return new(width, primary.PixelHeight, depth, colorCount, imageOffset, imageStride, rowBytes, (int)maskOffset, maskStride);
    }

    /// <summary>Validates the DIB header and compression.</summary>
    /// <param name="payload">The encoded DIB.</param>
    private static void ValidateHeader(ReadOnlySpan<byte> payload)
    {
        const int CompressionOffset = 16;
        if (payload.Length < sizeof(uint))
        {
            throw new FormatException(InvalidImage);
        }

        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(payload);
        if (headerSize != InfoHeaderSize)
        {
            throw new NotSupportedException("Native icon thumbnails currently require a BITMAPINFOHEADER DIB.");
        }

        if (payload.Length < InfoHeaderSize)
        {
            throw new FormatException(InvalidImage);
        }

        if (BinaryPrimitives.ReadUInt32LittleEndian(payload[CompressionOffset..]) == 0)
        {
            return;
        }

        throw new NotSupportedException("Compressed and bitfield DIB icon thumbnails are not supported.");
    }

    /// <summary>Validates the DIB depth and dimensions against the decoded frame.</summary>
    /// <param name="payload">The encoded DIB.</param>
    /// <param name="primary">The decoded frame.</param>
    /// <param name="depth">The encoded pixel depth.</param>
    private static void ValidateDimensions(ReadOnlySpan<byte> payload, BitmapSource primary, int depth)
    {
        const int WidthOffset = 4;
        const int HeightOffset = 8;
        const int PlanesOffset = 12;
        if (depth is not (1 or Indexed4Depth or BitsPerByte or BgrDepth or BgraDepth))
        {
            throw new NotSupportedException("The DIB icon thumbnail pixel depth is not supported.");
        }

        int width = BinaryPrimitives.ReadInt32LittleEndian(payload[WidthOffset..]);
        int doubledHeight = BinaryPrimitives.ReadInt32LittleEndian(payload[HeightOffset..]);
        if (width == primary.PixelWidth && doubledHeight == primary.PixelHeight * HeightMultiplier &&
            BinaryPrimitives.ReadUInt16LittleEndian(payload[PlanesOffset..]) == 1)
        {
            return;
        }

        throw new FormatException(InvalidImage);
    }

    /// <summary>Reads palette RGBQUAD reserved bytes as the alpha values exposed by WPF.</summary>
    /// <param name="payload">The DIB image payload.</param>
    /// <param name="layout">The validated image layout.</param>
    /// <returns>The indexed palette, or null for true-color data.</returns>
    private static BitmapPalette? ReadPalette(ReadOnlySpan<byte> payload, in Layout layout)
    {
        if (layout.Depth > BitsPerByte)
        {
            return null;
        }

        var colors = new Color[layout.ColorCount];
        for (int i = 0; i < colors.Length; i++)
        {
            int offset = InfoHeaderSize + (i * ColorBytes);
            colors[i] = Color.FromArgb(payload[offset + AlphaOffset], payload[offset + RedOffset], payload[offset + 1], payload[offset]);
        }

        return new(colors);
    }

    /// <summary>Maps decoded indexed colors to the palette as WPF's icon thumbnail converter does.</summary>
    /// <param name="payload">The encoded DIB.</param>
    /// <param name="layout">The validated image layout.</param>
    /// <param name="palette">The native palette.</param>
    /// <returns>Tightly packed top-down index rows.</returns>
    private static byte[] MapIndexedRows(ReadOnlySpan<byte> payload, in Layout layout, BitmapPalette palette)
    {
        var colors = palette.Colors;
        byte[] lookup = new byte[colors.Count];
        for (int i = 0; i < lookup.Length; i++)
        {
            Color color = colors[i];
            lookup[i] = FindNearestPaletteColor(colors, color.R, color.G, color.B);
        }

        byte black = FindNearestPaletteColor(colors, 0, 0, 0);
        byte[] pixels = new byte[checked(layout.RowBytes * layout.Height)];
        int indexMask = (1 << layout.Depth) - 1;
        for (int y = 0; y < layout.Height; y++)
        {
            int sourceRow = layout.Height - y - 1;
            ReadOnlySpan<byte> source = payload.Slice(layout.ImageOffset + (sourceRow * layout.ImageStride), layout.RowBytes);
            ReadOnlySpan<byte> mask = payload.Slice(layout.MaskOffset + (sourceRow * layout.MaskStride), layout.MaskStride);
            Span<byte> destination = pixels.AsSpan(y * layout.RowBytes, layout.RowBytes);
            for (int x = 0; x < layout.Width; x++)
            {
                int bit = x * layout.Depth;
                int shift = BitsPerByte - layout.Depth - (bit % BitsPerByte);
                int sourceIndex = (source[bit / BitsPerByte] >> shift) & indexMask;
                bool masked = (mask[x / BitsPerByte] & (0x80 >> (x % BitsPerByte))) != 0;
                byte result = masked || sourceIndex >= lookup.Length ? black : lookup[sourceIndex];
                destination[bit / BitsPerByte] |= (byte)(result << shift);
            }
        }

        return pixels;
    }

    /// <summary>Finds WPF's nearest palette entry for an opaque, four-bit-quantized RGB value.</summary>
    /// <param name="colors">The palette colors.</param>
    /// <param name="red">The decoded red channel.</param>
    /// <param name="green">The decoded green channel.</param>
    /// <param name="blue">The decoded blue channel.</param>
    /// <returns>The first closest palette index.</returns>
    private static byte FindNearestPaletteColor(IList<Color> colors, int red, int green, int blue)
    {
        const int NibbleShift = 4;
        const int NibbleScale = 17;
        red = (red >> NibbleShift) * NibbleScale;
        green = (green >> NibbleShift) * NibbleScale;
        blue = (blue >> NibbleShift) * NibbleScale;
        int best = 0;
        int bestDistance = int.MaxValue;
        for (int i = 0; i < colors.Count; i++)
        {
            Color color = colors[i];
            int dr = red - color.R;
            int dg = green - color.G;
            int db = blue - color.B;
            int da = byte.MaxValue - color.A;
            int distance = (dr * dr) + (dg * dg) + (db * db) + (da * da);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return (byte)best;
    }

    /// <summary>Copies bottom-up padded DIB rows and clears the pixels selected by the AND mask.</summary>
    /// <param name="payload">The DIB image payload.</param>
    /// <param name="layout">The validated image layout.</param>
    /// <returns>The tightly packed top-down native pixels.</returns>
    private static byte[] CopyNativeRows(ReadOnlySpan<byte> payload, in Layout layout)
    {
        var pixels = new byte[checked(layout.RowBytes * layout.Height)];
        for (int y = 0; y < layout.Height; y++)
        {
            int sourceRow = layout.Height - y - 1;
            Span<byte> destination = pixels.AsSpan(y * layout.RowBytes, layout.RowBytes);
            payload.Slice(layout.ImageOffset + (sourceRow * layout.ImageStride), layout.RowBytes).CopyTo(destination);
            ReadOnlySpan<byte> mask = payload.Slice(layout.MaskOffset + (sourceRow * layout.MaskStride), layout.MaskStride);
            for (int x = 0; x < layout.Width; x++)
            {
                if ((mask[x / BitsPerByte] & (0x80 >> (x % BitsPerByte))) == 0)
                {
                    continue;
                }

                destination.Slice(x * BgrBytes, BgrBytes).Clear();
            }
        }

        return pixels;
    }

    /// <summary>A validated native DIB pixel and mask layout.</summary>
    /// <param name="Width">The actual pixel width.</param>
    /// <param name="Height">The actual pixel height.</param>
    /// <param name="Depth">The native bits per pixel.</param>
    /// <param name="ColorCount">The number of RGBQUAD entries.</param>
    /// <param name="ImageOffset">The first XOR bitmap byte.</param>
    /// <param name="ImageStride">The padded XOR bitmap row size.</param>
    /// <param name="RowBytes">The tightly packed output row size.</param>
    /// <param name="MaskOffset">The first AND mask byte.</param>
    /// <param name="MaskStride">The padded AND mask row size.</param>
    private readonly record struct Layout(int Width, int Height, int Depth, int ColorCount, int ImageOffset, int ImageStride, int RowBytes, int MaskOffset, int MaskStride);
}
