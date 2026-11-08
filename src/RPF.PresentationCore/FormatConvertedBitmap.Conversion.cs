// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Creates format-converted bitmap snapshots.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <summary>Validates palettes required by indexed destination formats.</summary>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The requested palette.</param>
    private static void ValidatePalette(PixelFormat format, BitmapPalette palette)
    {
        bool indexed = format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 || format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8;
        if (indexed && palette is null)
        {
            throw new InvalidOperationException("An indexed pixel format requires a palette.");
        }

        if (!indexed || palette.Colors.Count <= (1 << format.BitsPerPixel))
        {
            return;
        }

        throw new InvalidOperationException("The palette has too many colors for the pixel format.");
    }

    /// <summary>Creates a converted snapshot in the supported destination formats.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The destination palette.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <param name="ditherSource">The captured input for rectangle-dependent copies, if needed.</param>
    /// <returns>The converted snapshot.</returns>
    private static BitmapSource ConvertSnapshot(BitmapSource source, PixelFormat format, BitmapPalette palette, double alphaThreshold, out IPackedDitherSource ditherSource)
    {
        const int MaximumThreshold = 100;
        if (alphaThreshold < 0 || alphaThreshold > MaximumThreshold)
        {
            throw new ArgumentException("The alpha threshold must be between 0 and 100.");
        }

        bool indexedIdentity = IsIndexedIdentity(source, format);
        if (!IsSupportedFormat(format) && !indexedIdentity && !IsWideIdentity(source, format))
        {
            throw new NotSupportedException("Pixel format not supported.");
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        BitmapPalette outputPalette = ResolveOutputPalette(source, format, palette, alphaThreshold, indexedIdentity);
        byte[] pixels = GetDestinationPixels(source, format, outputPalette, width, height, alphaThreshold, out ditherSource);
        int stride = RowBytes(width, format);
        return BitmapSource.Create(width, height, source.DpiX, source.DpiY, format, outputPalette, pixels, stride);
    }

    /// <summary>Resolves an explicit palette or generates an exact-color palette.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The requested palette.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <param name="indexedIdentity">Whether the indexed format is unchanged.</param>
    /// <returns>The output palette.</returns>
    private static BitmapPalette ResolveOutputPalette(BitmapSource source, PixelFormat format, BitmapPalette palette, double alphaThreshold, bool indexedIdentity)
    {
        if (!indexedIdentity && IsIndexedFormat(format) && palette is null)
        {
            PixelFormat sourceFormat = GetAutomaticSourceFormat(source);
            byte[] pixels = GetFormatConversionPixels(source, source.PixelWidth, source.PixelHeight);
            return CreateAutomaticPalette(pixels, sourceFormat, format, alphaThreshold);
        }

        return indexedIdentity ? source.Palette : GetOutputPalette(format, palette);
    }

    /// <summary>Identifies source formats whose palette behavior is known.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <returns>The format WPF uses for palette generation.</returns>
    private static PixelFormat GetAutomaticSourceFormat(BitmapSource source)
    {
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (available.HasBgra32Pixels && IsSupportedSourceFormat(source.Format))
        {
            return source.Format;
        }

        if (!available.HasBgra32Pixels && TryGetPngFormat(source.GetEncodedBytes(), out PixelFormat format))
        {
            return format == PixelFormats.Pbgra32 && PreservesPngPixelFormat(source) ? PixelFormats.Bgra32 : format;
        }

        throw new NotSupportedException("Automatic palette generation requires a supported source format.");
    }

    /// <summary>Identifies PNG source formats whose decoding behavior is known.</summary>
    /// <param name="data">The encoded bitmap.</param>
    /// <param name="format">The corresponding WPF source format.</param>
    /// <returns>Whether the PNG source format is supported.</returns>
    private static bool TryGetPngFormat(ReadOnlySpan<byte> data, out PixelFormat format)
    {
        const int BitDepthOffset = 24;
        const int ColorTypeOffset = 25;
        const byte EightBits = 8;
        const byte SixteenBits = 16;
        const byte Rgba = 6;
        const byte GrayAlpha = 4;
        const byte Rgb = 2;
        const byte Gray = 0;
        format = default;
        if (!HasSupportedPngHeader(data))
        {
            return false;
        }

        byte colorType = data[ColorTypeOffset];
        if (colorType is Rgba or GrayAlpha)
        {
            format = data[BitDepthOffset] == EightBits ? PixelFormats.Bgra32 : PixelFormats.Pbgra32;
            return true;
        }

        return colorType is Rgb or Gray &&
            TryGetPngTransparency(data, colorType == Gray, data[BitDepthOffset] == SixteenBits, out format);
    }

    /// <summary>Checks the PNG signature and supported channel depths.</summary>
    /// <param name="data">The encoded PNG data.</param>
    /// <returns>Whether the header is supported.</returns>
    private static bool HasSupportedPngHeader(ReadOnlySpan<byte> data)
    {
        const int HeaderLength = 26;
        const int BitDepthOffset = 24;
        const byte EightBits = 8;
        const byte SixteenBits = 16;
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        return data.Length >= HeaderLength && data.StartsWith(signature) && data[BitDepthOffset] is EightBits or SixteenBits;
    }

    /// <summary>Finds transparency metadata before PNG image data.</summary>
    /// <param name="data">The encoded PNG data.</param>
    /// <param name="gray">Whether the source is grayscale.</param>
    /// <param name="wide">Whether the source uses sixteen-bit samples.</param>
    /// <param name="format">The corresponding WPF source format.</param>
    /// <returns>Whether the source format can be represented.</returns>
    private static bool TryGetPngTransparency(ReadOnlySpan<byte> data, bool gray, bool wide, out PixelFormat format)
    {
        const int FirstChunk = 8;
        const int ChunkOverhead = 12;
        const int TypeOffset = 4;
        format = default;
        for (int offset = FirstChunk; offset <= data.Length - ChunkOverhead;)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, sizeof(uint)));
            if (length > (uint)(data.Length - offset - ChunkOverhead))
            {
                return false;
            }

            ReadOnlySpan<byte> type = data.Slice(offset + TypeOffset, sizeof(uint));
            if (type.SequenceEqual("tRNS"u8))
            {
                format = wide ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
                return IsSupportedPngKey(gray, wide, length);
            }

            if (type.SequenceEqual("IDAT"u8))
            {
                format = gray ? PixelFormats.Gray8 : PixelFormats.Bgr32;
                return !gray || !wide;
            }

            offset += (int)length + ChunkOverhead;
        }

        return false;
    }

    /// <summary>Checks the transparency key length for a supported source format.</summary>
    /// <param name="gray">Whether the source is grayscale.</param>
    /// <param name="wide">Whether samples use sixteen bits.</param>
    /// <param name="length">The transparency chunk length.</param>
    /// <returns>Whether the key format is supported.</returns>
    private static bool IsSupportedPngKey(bool gray, bool wide, uint length)
    {
        const int RgbTransparencySize = 6;
        const int GrayTransparencySize = 2;
        return gray ? wide && length == GrayTransparencySize : length == RgbTransparencySize;
    }

    /// <summary>Checks whether an encoded PNG retains its native source format.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <returns>Whether pixel-format preservation was requested.</returns>
    private static bool PreservesPngPixelFormat(BitmapSource source) =>
        source is BitmapImage image && (image.CreateOptions & BitmapCreateOptions.PreservePixelFormat) != 0;

    /// <summary>Gets straight pixels after applying WPF's encoded PNG source conversion.</summary>
    /// <param name="source">The input bitmap.</param>
    /// <param name="width">The input width.</param>
    /// <param name="height">The input height.</param>
    /// <returns>The independently owned straight-alpha pixels.</returns>
    private static byte[] GetFormatConversionPixels(BitmapSource source, int width, int height)
    {
        byte[] pixels = ColorConvertedBitmap.GetStraightPixels(source, width, height);
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (!available.HasBgra32Pixels && !PreservesPngPixelFormat(source) &&
            TryGetPngFormat(source.GetEncodedBytes(), out PixelFormat format) && format == PixelFormats.Pbgra32)
        {
            ColorConvertedBitmap.Premultiply(pixels);
            return RawBitmapConversion.ToBgra(pixels, PixelFormats.Pbgra32, width);
        }

        return pixels;
    }

    /// <summary>Checks which destination formats can be represented by this converter.</summary>
    /// <param name="format">The requested format.</param>
    /// <returns>Whether conversion is supported.</returns>
    private static bool IsSupportedFormat(PixelFormat format) => format == PixelFormats.Bgra32 || format == PixelFormats.Pbgra32 ||
        format == PixelFormats.Bgr32 || format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24 || format == PixelFormats.Gray8 ||
        RawBitmapConversion.IsPackedGray(format) || RawBitmapConversion.IsWideRgb(format) || IsIndexedFormat(format);

    /// <summary>Checks additional raw source formats with supported BGRA projection.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>Whether conversion from this format is supported.</returns>
    private static bool IsSupportedSourceFormat(PixelFormat format) => IsSupportedFormat(format) || RawBitmapConversion.IsWideRgb(format) || format == PixelFormats.Gray16;

    /// <summary>Checks whether a destination uses palette indices.</summary>
    /// <param name="format">The destination pixel format.</param>
    /// <returns>Whether the format is indexed.</returns>
    private static bool IsIndexedFormat(PixelFormat format) =>
        format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 || format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8;

    /// <summary>Identifies indexed inputs WPF copies without changing their palette or samples.</summary>
    /// <param name="source">The input bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>Whether the source already has the same indexed format.</returns>
    private static bool IsIndexedIdentity(BitmapSource source, PixelFormat format) =>
        IsIndexedFormat(format) && ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels && source.Format == format;

    /// <summary>Identifies supported wide inputs copied without changing their native samples.</summary>
    /// <param name="source">The input bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>Whether the source already has the requested wide format.</returns>
    private static bool IsWideIdentity(BitmapSource source, PixelFormat format) =>
        (format == PixelFormats.Gray16 || RawBitmapConversion.IsWideRgb(format)) &&
        ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels && source.Format == format;

    /// <summary>Resolves the output palette, truncating it to the destination capacity.</summary>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The requested palette.</param>
    /// <returns>The palette used for output.</returns>
    private static BitmapPalette GetOutputPalette(PixelFormat format, BitmapPalette palette)
    {
        if (!IsIndexedFormat(format))
        {
            return palette;
        }

        if (palette is null)
        {
            throw new NotSupportedException("Automatic indexed palette generation is not yet supported.");
        }

        int count = Math.Min(palette.Colors.Count, 1 << format.BitsPerPixel);
        var colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            colors[i] = palette.Colors[i];
        }

        return new(colors);
    }

    /// <summary>Builds the exact-color palette when all source colors fit.</summary>
    /// <param name="pixels">Straight-alpha BGRA source pixels.</param>
    /// <param name="sourceFormat">The source pixel format.</param>
    /// <param name="format">The indexed destination format.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <returns>The generated palette.</returns>
    private static BitmapPalette CreateAutomaticPalette(byte[] pixels, PixelFormat sourceFormat, PixelFormat format, double alphaThreshold)
    {
        const int Channels = 4;
        const int RedOffset = 2;
        const int RedShift = 16;
        const int GreenShift = 8;
        bool reserveTransparency = alphaThreshold > 0 &&
            (IsIndexedFormat(sourceFormat) || sourceFormat == PixelFormats.Bgra32 || sourceFormat == PixelFormats.Pbgra32 || sourceFormat == PixelFormats.Rgba64);
        int capacity = (1 << format.BitsPerPixel) - (reserveTransparency ? 1 : 0);
        var seen = new HashSet<int>();
        var colors = new List<Color>();
        for (int offset = 0; offset < pixels.Length; offset += Channels)
        {
            int rgb = (pixels[offset + RedOffset] << RedShift) | (pixels[offset + 1] << GreenShift) | pixels[offset];
            if (!seen.Add(rgb))
            {
                continue;
            }

            if (colors.Count == capacity)
            {
                throw new NotSupportedException("Automatic palette quantization for images with more colors than the destination capacity is not yet supported.");
            }

            colors.Add(Color.FromRgb(pixels[offset + RedOffset], pixels[offset + 1], pixels[offset]));
        }

        if (reserveTransparency)
        {
            colors.Add(Color.FromArgb(0, 0, 0, 0));
        }

        return new(colors);
    }

    /// <summary>Converts source pixels into the requested storage layout.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The resolved destination palette.</param>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <param name="ditherSource">The captured packed conversion input, if needed.</param>
    /// <returns>Owned destination bytes.</returns>
    private static byte[] GetDestinationPixels(BitmapSource source, PixelFormat format, BitmapPalette palette, int width, int height, double alphaThreshold, out IPackedDitherSource ditherSource)
    {
        ditherSource = null;
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (available.HasBgra32Pixels && source.Format == format)
        {
            ditherSource = GetSourceDither(source);
            int stride = RowBytes(width, format);
            var native = new byte[checked(stride * height)];
            source.CopyPixels(native, stride, 0);
            return native;
        }

        if (RawBitmapConversion.IsWideRgb(format))
        {
            return GetWideDestinationPixels(source, format, width, height);
        }

        byte[] pixels = GetFormatConversionPixels(source, width, height);
        if (format == PixelFormats.Gray8)
        {
            return GrayBitmapConversion.ToGray8(pixels);
        }

        if (RawBitmapConversion.IsPackedGray(format))
        {
            ditherSource = new GrayDitherSource(pixels, width, alphaThreshold, format.BitsPerPixel);
            return ditherSource.Convert(new(0, 0, width, height), format.BitsPerPixel);
        }

        if (IsIndexedFormat(format))
        {
            ditherSource = new IndexedDitherSource(pixels, width, alphaThreshold, format.BitsPerPixel, palette);
            return ditherSource.Convert(new(0, 0, width, height), format.BitsPerPixel);
        }

        if (format == PixelFormats.Pbgra32)
        {
            ColorConvertedBitmap.Premultiply(pixels);
        }

        return format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24 ? PackThreeChannels(pixels, format == PixelFormats.Rgb24) : pixels;
    }

    /// <summary>Preserves a converted source's region-dependent diffusion through a format-preserving copy.</summary>
    /// <param name="source">The input bitmap.</param>
    /// <returns>The immutable diffusion source, if present.</returns>
    private static IPackedDitherSource GetSourceDither(BitmapSource source) => source is FormatConvertedBitmap converted ? converted._ditherSource : null;

    /// <summary>Gets the number of bytes required for a destination row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>The minimum stride.</returns>
    private static int RowBytes(int width, PixelFormat format)
    {
        const int BitsPerByte = 8;
        return checked((int)((((long)width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte));
    }

    /// <summary>Packs straight BGRA channels into an opaque three-channel format.</summary>
    /// <param name="pixels">The source BGRA pixels.</param>
    /// <param name="rgb">Whether red precedes blue.</param>
    /// <returns>The packed output.</returns>
    private static byte[] PackThreeChannels(byte[] pixels, bool rgb)
    {
        const int SourceChannels = 4;
        const int DestinationChannels = 3;
        const int RedOffset = 2;
        byte[] result = new byte[checked((pixels.Length / SourceChannels) * DestinationChannels)];
        for (int source = 0, destination = 0; source < pixels.Length; source += SourceChannels, destination += DestinationChannels)
        {
            result[destination] = pixels[source + (rgb ? RedOffset : 0)];
            result[destination + 1] = pixels[source + 1];
            result[destination + RedOffset] = pixels[source + (rgb ? 0 : RedOffset)];
        }

        return result;
    }
}

#nullable restore annotations
