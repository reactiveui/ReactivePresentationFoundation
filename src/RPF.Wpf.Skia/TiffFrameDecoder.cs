// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes bounded TIFF grayscale and RGB strips with optional straight alpha.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The size of a classic TIFF header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of a TIFF directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The number of bytes per decoded pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The size of an unsigned TIFF SHORT.</summary>
    private const int ShortSize = 2;

    /// <summary>The size of an unsigned TIFF LONG.</summary>
    private const int LongSize = 4;

    /// <summary>The offset of the type within an entry.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the count within an entry.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the value within an entry.</summary>
    private const int ValueOffset = 8;

    /// <summary>The TIFF header magic value.</summary>
    private const byte Magic = 42;

    /// <summary>The SHORT field type.</summary>
    private const ushort ShortType = 3;

    /// <summary>The LONG field type.</summary>
    private const ushort LongType = 4;

    /// <summary>The unsigned RATIONAL field type.</summary>
    private const ushort RationalType = 5;

    /// <summary>The image width tag.</summary>
    private const ushort WidthTag = 256;

    /// <summary>The image height tag.</summary>
    private const ushort HeightTag = 257;

    /// <summary>The bits-per-sample tag.</summary>
    private const ushort BitsTag = 258;

    /// <summary>The compression tag.</summary>
    private const ushort CompressionTag = 259;

    /// <summary>The photometric interpretation tag.</summary>
    private const ushort PhotometricTag = 262;

    /// <summary>The TIFF bit fill-order tag.</summary>
    private const ushort FillOrderTag = 266;

    /// <summary>The TIFF low-order-first fill value.</summary>
    private const uint LowOrderFirst = 2;

    /// <summary>The strip offsets tag.</summary>
    private const ushort StripOffsetsTag = 273;

    /// <summary>The samples-per-pixel tag.</summary>
    private const ushort SamplesTag = 277;

    /// <summary>The rows-per-strip tag.</summary>
    private const ushort RowsTag = 278;

    /// <summary>The strip byte counts tag.</summary>
    private const ushort StripLengthsTag = 279;

    /// <summary>The horizontal resolution tag.</summary>
    private const ushort ResolutionXTag = 282;

    /// <summary>The vertical resolution tag.</summary>
    private const ushort ResolutionYTag = 283;

    /// <summary>The planar configuration tag.</summary>
    private const ushort PlanarTag = 284;

    /// <summary>The separate-plane configuration value.</summary>
    private const uint SeparatePlanes = 2;

    /// <summary>The PackBits compression identifier.</summary>
    private const uint PackBits = 32_773;

    /// <summary>The Adobe Deflate compression identifier.</summary>
    private const uint Deflate = 8;

    /// <summary>The TIFF LZW compression identifier.</summary>
    private const uint Lzw = 5;

    /// <summary>The legacy Deflate compression identifier.</summary>
    private const uint LegacyDeflate = 32_946;

    /// <summary>The maximum expanded size of one compressed strip.</summary>
    private const int MaximumExpandedStrip = 32 * 1024 * 1024;

    /// <summary>The resolution unit tag.</summary>
    private const ushort ResolutionUnitTag = 296;

    /// <summary>The TIFF predictor tag.</summary>
    private const ushort PredictorTag = 317;

    /// <summary>The TIFF palette color-map tag.</summary>
    private const ushort ColorMapTag = 320;

    /// <summary>The horizontal differencing predictor.</summary>
    private const uint HorizontalPredictor = 2;

    /// <summary>The extra samples tag.</summary>
    private const ushort ExtraSamplesTag = 338;

    /// <summary>The sample format tag.</summary>
    private const ushort SampleFormatTag = 339;

    /// <summary>The RGB photometric interpretation.</summary>
    private const uint PhotometricRgb = 2;

    /// <summary>The indexed color photometric interpretation.</summary>
    private const uint PhotometricPalette = 3;

    /// <summary>The number of separate color components in a palette.</summary>
    private const int PaletteComponents = 3;

    /// <summary>The blue plane index in a TIFF color map.</summary>
    private const int BluePlane = 2;

    /// <summary>The shift from a TIFF 16-bit color-map value to eight bits.</summary>
    private const int ColorMapShift = 8;

    /// <summary>The grayscale photometric interpretation with zero as black.</summary>
    private const uint BlackIsZero = 1;

    /// <summary>The number of RGB samples.</summary>
    private const int RgbSamples = 3;

    /// <summary>The number of grayscale and alpha samples.</summary>
    private const int GrayAlphaSamples = 2;

    /// <summary>The number of RGBA samples.</summary>
    private const int RgbaSamples = 4;

    /// <summary>The TIFF straight-alpha extra-sample value.</summary>
    private const uint StraightAlpha = 2;

    /// <summary>The TIFF associated, premultiplied alpha extra-sample value.</summary>
    private const uint AssociatedAlpha = 1;

    /// <summary>The supported bits per sample.</summary>
    private const uint SampleBits = 8;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>A two-bit palette index.</summary>
    private const uint TwoBitIndex = 2;

    /// <summary>A four-bit palette index.</summary>
    private const uint FourBitIndex = 4;

    /// <summary>The resolution unit for inches.</summary>
    private const uint InchUnit = 2;

    /// <summary>The resolution unit for centimetres.</summary>
    private const uint CentimetreUnit = 3;

    /// <summary>The number of centimetres in an inch.</summary>
    private const double CentimetresPerInch = 2.54;

    /// <summary>The red channel offset in BGRA.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha channel offset in BGRA.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The largest supported image dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The maximum aggregate number of decoded pixels.</summary>
    private const long MaximumPixels = 67_108_864;

    /// <summary>The maximum number of frames.</summary>
    private const int MaximumFrames = 4096;

    /// <summary>The malformed-image diagnostic.</summary>
    private const string InvalidData = "The TIFF data is malformed or exceeds the decoding limits.";

    /// <summary>The unsupported-layout diagnostic.</summary>
    private const string UnsupportedData = "The TIFF strip layout or compression is not supported.";

    /// <summary>Checks for a classic TIFF header in either byte order.</summary>
    /// <param name="data">The encoded image.</param>
    /// <returns>Whether the header identifies TIFF.</returns>
    internal static bool IsTiff(ReadOnlySpan<byte> data) => data.Length >= 4 &&
        ((data[0] == 'I' && data[1] == 'I' && data[2] == Magic && data[3] == 0) ||
         (data[0] == 'M' && data[1] == 'M' && data[2] == 0 && data[3] == Magic));

    /// <summary>Decodes the directory chain into independent frozen frames.</summary>
    /// <param name="data">The complete encoded image.</param>
    /// <returns>The frames in directory order.</returns>
    internal static BitmapSource[] DecodeFrames(ReadOnlySpan<byte> data)
    {
        if (!IsTiff(data) || data.Length < HeaderSize)
        {
            throw new FormatException(InvalidData);
        }

        bool bigEndian = data[0] == 'M';
        uint offset = ReadUInt32(data, LongSize, bigEndian);
        var frames = new List<BitmapSource>();
        var visited = new HashSet<uint>();
        long pixels = 0;
        while (offset != 0)
        {
            if (frames.Count == MaximumFrames || !visited.Add(offset))
            {
                throw new FormatException(InvalidData);
            }

            var directory = ReadDirectory(data, offset, bigEndian, out offset);
            var frame = DecodeFrame(data, directory, bigEndian, ref pixels);
            frame.Freeze();
            frames.Add(frame);
        }

        return frames.Count == 0 ? throw new FormatException(InvalidData) : [.. frames];
    }

    /// <summary>Reads directory entries and the next-directory link.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="offset">The directory offset.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="next">The following directory offset.</param>
    /// <returns>The entries indexed by tag.</returns>
    private static Dictionary<ushort, Entry> ReadDirectory(ReadOnlySpan<byte> data, uint offset, bool bigEndian, out uint next)
    {
        int start = CheckedOffset(data, offset, ShortSize);
        int count = ReadUInt16(data, start, bigEndian);
        long end = (long)start + ShortSize + ((long)count * EntrySize);
        if (end + LongSize > data.Length)
        {
            throw new FormatException(InvalidData);
        }

        var entries = new Dictionary<ushort, Entry>();
        for (int index = 0; index < count; index++)
        {
            int position = start + ShortSize + (index * EntrySize);
            ushort tag = ReadUInt16(data, position, bigEndian);
            var entry = new Entry(ReadUInt16(data, position + TypeOffset, bigEndian), ReadUInt32(data, position + CountOffset, bigEndian), position + ValueOffset);
            if (!entries.TryAdd(tag, entry))
            {
                throw new FormatException(InvalidData);
            }
        }

        next = ReadUInt32(data, (int)end, bigEndian);
        return entries;
    }

    /// <summary>Validates one image directory and expands its strips to BGRA.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="totalPixels">The aggregate decoded pixel count.</param>
    /// <returns>The frame snapshot.</returns>
    private static BitmapSource DecodeFrame(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, ref long totalPixels)
    {
        uint width = Scalar(data, directory, WidthTag, bigEndian, 0);
        uint height = Scalar(data, directory, HeightTag, bigEndian, 0);
        uint samples = Scalar(data, directory, SamplesTag, bigEndian, 1);
        if (width == 0 || height == 0 || width > MaximumDimension || height > MaximumDimension ||
            (totalPixels += (long)width * height) > MaximumPixels)
        {
            throw new FormatException(InvalidData);
        }

        ValidateLayout(data, directory, bigEndian, samples);

        uint[] offsets = Values(data, Required(directory, StripOffsetsTag), bigEndian);
        uint[] lengths = Values(data, Required(directory, StripLengthsTag), bigEndian);
        uint rowsPerStrip = Scalar(data, directory, RowsTag, bigEndian, uint.MaxValue);
        uint photometric = Scalar(data, directory, PhotometricTag, bigEndian, 0);
        uint planar = Scalar(data, directory, PlanarTag, bigEndian, 1);
        uint compression = Scalar(data, directory, CompressionTag, bigEndian, 1);
        uint predictor = Scalar(data, directory, PredictorTag, bigEndian, 1);
        uint bits = Values(data, Required(directory, BitsTag), bigEndian)[0];
        uint fillOrder = Scalar(data, directory, FillOrderTag, bigEndian, 1);
        byte[]? palette = ReadPalette(data, directory, bigEndian, photometric, bits);
        PixelLayout layout = new((int)samples, photometric, compression, predictor == HorizontalPredictor, palette, (int)bits, planar, fillOrder);
        byte[] pixels = ExpandFrame(data, (int)width, (int)height, layout, rowsPerStrip, offsets, lengths);
        uint unit = Scalar(data, directory, ResolutionUnitTag, bigEndian, InchUnit);
        double dpiX = Resolution(data, directory, ResolutionXTag, bigEndian, unit);
        double dpiY = Resolution(data, directory, ResolutionYTag, bigEndian, unit);

        var format = samples == RgbaSamples && Scalar(data, directory, ExtraSamplesTag, bigEndian, 0) == AssociatedAlpha ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
        return BitmapSource.Create((int)width, (int)height, dpiX, dpiY, format, null, pixels, checked((int)width * BytesPerPixel));
    }

    /// <summary>Checks the supported pixel layout and sample representation.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    private static void ValidateLayout(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples)
    {
        if (HasSupportedLayout(data, directory, bigEndian, samples) && HasSupportedBits(data, directory, bigEndian, samples) &&
            Scalar(data, directory, PredictorTag, bigEndian, 1) is 1 or HorizontalPredictor &&
            Scalar(data, directory, FillOrderTag, bigEndian, 1) is 1 or LowOrderFirst)
        {
            return;
        }

        throw new NotSupportedException(UnsupportedData);
    }

    /// <summary>Checks compression, color model, planar layout and alpha.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool HasSupportedLayout(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples) =>
        HasSupportedCompression(data, directory, bigEndian) &&
        HasSupportedColorModel(data, directory, bigEndian, samples) &&
        HasSupportedPlanarConfiguration(data, directory, bigEndian) &&
        HasSupportedAlpha(data, directory, bigEndian, samples);

    /// <summary>Checks the meaning of the alpha sample: straight alpha for gray and RGB images, and also associated alpha for RGB images.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    /// <returns>Whether the alpha sample is supported, or there is none.</returns>
    private static bool HasSupportedAlpha(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples)
    {
        if (samples is not (GrayAlphaSamples or RgbaSamples))
        {
            return true;
        }

        uint meaning = Scalar(data, directory, ExtraSamplesTag, bigEndian, 0);
        return meaning == StraightAlpha || (samples == RgbaSamples && meaning == AssociatedAlpha);
    }

    /// <summary>Checks the color model and sample count.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <param name="samples">The sample count.</param>
    /// <returns>Whether the model is supported.</returns>
    private static bool HasSupportedColorModel(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples)
    {
        uint photometric = Scalar(data, directory, PhotometricTag, bigEndian, 0);
        return samples switch
        {
            1 => photometric is <= BlackIsZero or PhotometricPalette,
            GrayAlphaSamples => photometric <= BlackIsZero,
            RgbSamples or RgbaSamples => photometric == PhotometricRgb,
            _ => false,
        };
    }

    /// <summary>Reads a TIFF color map into opaque BGRA entries.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <param name="photometric">The frame's photometric interpretation.</param>
    /// <param name="bits">The palette index width.</param>
    /// <returns>The packed palette, or null for non-indexed images.</returns>
    private static byte[]? ReadPalette(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint photometric, uint bits)
    {
        if (photometric != PhotometricPalette)
        {
            return null;
        }

        Entry entry = Required(directory, ColorMapTag);
        int paletteSize = 1 << (int)bits;
        if (entry.Type != ShortType || entry.Count != paletteSize * PaletteComponents)
        {
            throw new FormatException(InvalidData);
        }

        uint[] values = Values(data, entry, bigEndian);
        var palette = new byte[paletteSize * BytesPerPixel];
        for (int index = 0; index < paletteSize; index++)
        {
            int offset = index * BytesPerPixel;
            palette[offset] = (byte)(values[(paletteSize * BluePlane) + index] >> ColorMapShift);
            palette[offset + 1] = (byte)(values[paletteSize + index] >> ColorMapShift);
            palette[offset + RedOffset] = (byte)(values[index] >> ColorMapShift);
            palette[offset + AlphaOffset] = byte.MaxValue;
        }

        return palette;
    }

    /// <summary>Checks the supported compression values.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <returns>Whether the compression is supported.</returns>
    private static bool HasSupportedCompression(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian)
    {
        uint compression = Scalar(data, directory, CompressionTag, bigEndian, 1);
        return compression is 1 or PackBits or Deflate or LegacyDeflate or Lzw;
    }

    /// <summary>Checks whether the planar configuration is supported for the sample count.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <returns>Whether the configuration is supported.</returns>
    private static bool HasSupportedPlanarConfiguration(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian)
    {
        uint planar = Scalar(data, directory, PlanarTag, bigEndian, 1);
        return planar is 1 or SeparatePlanes;
    }

    /// <summary>Checks bit depth and unsigned sample representation.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    /// <returns>Whether the sample representation is supported.</returns>
    private static bool HasSupportedBits(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples)
    {
        uint[] bits = Values(data, Required(directory, BitsTag), bigEndian);
        return (bits.Length == 1 || bits.Length == samples) && AllEqual(bits, bits[0]) &&
            HasSupportedBitDepth(data, directory, bigEndian, samples, bits[0]) && HasUnsignedSamples(data, directory, bigEndian, samples);
    }

    /// <summary>Checks the bit width and packed-index options.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    /// <param name="bits">The bits per sample.</param>
    /// <returns>Whether the bit width is supported.</returns>
    private static bool HasSupportedBitDepth(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples, uint bits)
    {
        if (bits == SampleBits)
        {
            return true;
        }

        return samples == 1 && bits is 1 or TwoBitIndex or FourBitIndex && Scalar(data, directory, PhotometricTag, bigEndian, 0) == PhotometricPalette &&
            Scalar(data, directory, PredictorTag, bigEndian, 1) == 1;
    }

    /// <summary>Checks every unsigned value against an expected value.</summary>
    /// <param name="values">The values.</param>
    /// <param name="expected">The required value.</param>
    /// <returns>Whether all values match.</returns>
    private static bool AllEqual(uint[] values, uint expected)
    {
        foreach (uint value in values)
        {
            if (value != expected)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Selects the strip expansion for the validated frame.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="layout">The frame layout.</param>
    /// <param name="rowsPerStrip">The declared rows per strip.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="lengths">The strip byte counts.</param>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] ExpandFrame(ReadOnlySpan<byte> data, int width, int height, PixelLayout layout, uint rowsPerStrip, uint[] offsets, uint[] lengths)
    {
        return layout.Palette is not null && layout.Bits < BitsPerByte
            ? ExpandPackedPalette(data, width, height, layout, rowsPerStrip, offsets, lengths)
            : (layout.Compression, layout.Planar) switch
        {
            (_, SeparatePlanes) => ExpandPlanar(data, width, height, layout, rowsPerStrip, offsets, lengths),
            (PackBits or Deflate or LegacyDeflate or Lzw, _) => ExpandCompressed(data, width, height, layout, rowsPerStrip, offsets, lengths),
            _ => ExpandStrips(data, width, height, layout, rowsPerStrip, offsets, lengths),
        };
    }

    /// <summary>Expands packed palette indices, respecting row padding.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="layout">The frame layout.</param>
    /// <param name="rowsPerStrip">The declared rows per strip.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="lengths">The strip byte counts.</param>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] ExpandPackedPalette(ReadOnlySpan<byte> data, int width, int height, PixelLayout layout, uint rowsPerStrip, uint[] offsets, uint[] lengths)
    {
        if (rowsPerStrip == 0)
        {
            throw new FormatException(InvalidData);
        }

        int rows = (int)Math.Min(rowsPerStrip, (uint)height);
        int stripCount = (height + rows - 1) / rows;
        if (offsets.Length != stripCount || lengths.Length != stripCount)
        {
            throw new FormatException(InvalidData);
        }

        int rowBytes = checked(((width * layout.Bits) + BitsPerByte - 1) / BitsPerByte);
        ValidatePlanarStrips(data, rowBytes, height, rows, offsets, lengths, layout);
        var pixels = new byte[checked(width * height * BytesPerPixel)];
        for (int strip = 0; strip < stripCount; strip++)
        {
            int stripRows = Math.Min(rows, height - (strip * rows));
            int count = checked(rowBytes * stripRows);
            ReadOnlySpan<byte> source = ReadPlanarStrip(data, (int)offsets[strip], (int)lengths[strip], count, rowBytes, layout);
            ExpandPackedRows(source, pixels.AsSpan(strip * rows * width * BytesPerPixel), width, stripRows, layout);
        }

        return pixels;
    }

    /// <summary>Expands the rows of one packed palette strip.</summary>
    /// <param name="source">The unpacked strip bytes.</param>
    /// <param name="destination">The BGRA destination.</param>
    /// <param name="width">The row width.</param>
    /// <param name="rows">The row count.</param>
    /// <param name="layout">The frame layout.</param>
    private static void ExpandPackedRows(ReadOnlySpan<byte> source, Span<byte> destination, int width, int rows, PixelLayout layout)
    {
        int rowBytes = ((width * layout.Bits) + BitsPerByte - 1) / BitsPerByte;
        int mask = (1 << layout.Bits) - 1;
        for (int row = 0; row < rows; row++)
        {
            for (int x = 0; x < width; x++)
            {
                int bit = x * layout.Bits;
                int index = (source[(row * rowBytes) + (bit / BitsPerByte)] >> (BitsPerByte - layout.Bits - (bit % BitsPerByte))) & mask;
                layout.Palette!.AsSpan(index * BytesPerPixel, BytesPerPixel).CopyTo(destination[(((row * width) + x) * BytesPerPixel)..]);
            }
        }
    }

    /// <summary>Expands validated strips while preserving straight alpha.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="layout">The sample count and photometric interpretation.</param>
    /// <param name="rowsPerStrip">The declared rows per strip.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="lengths">The strip byte counts.</param>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] ExpandStrips(ReadOnlySpan<byte> data, int width, int height, PixelLayout layout, uint rowsPerStrip, uint[] offsets, uint[] lengths)
    {
        if (rowsPerStrip == 0)
        {
            throw new FormatException(InvalidData);
        }

        int rows = (int)Math.Min(rowsPerStrip, (uint)height);
        int stripCount = (height + rows - 1) / rows;
        if (offsets.Length != stripCount || lengths.Length != stripCount)
        {
            throw new FormatException(InvalidData);
        }

        ValidateStrips(data, width, height, layout.Samples, rows, offsets, lengths);
        ValidatePredictorSize(width, rows, layout.Samples, layout.Predicted || layout.ReverseFillBits);
        var pixels = new byte[checked(width * height * BytesPerPixel)];
        int output = 0;
        for (int strip = 0; strip < stripCount; strip++)
        {
            int count = checked(width * Math.Min(rows, height - (strip * rows)) * layout.Samples);
            int input = (int)offsets[strip];
            ReadOnlySpan<byte> source = ReadChunkyStrip(data.Slice(input, count), width, layout);

            for (int index = 0; index < count; index += layout.Samples)
            {
                CopyPixel(source[index..], pixels.AsSpan(output), layout);
                output += BytesPerPixel;
            }
        }

        return pixels;
    }

    /// <summary>Restores the fill order and horizontal prediction of an uncompressed chunky strip.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="width">The row width.</param>
    /// <param name="layout">The image layout.</param>
    /// <returns>The decoded samples.</returns>
    private static ReadOnlySpan<byte> ReadChunkyStrip(ReadOnlySpan<byte> source, int width, PixelLayout layout)
    {
        if (!layout.Predicted && !layout.ReverseFillBits)
        {
            return source;
        }

        byte[] decoded = layout.ReverseFillBits ? ReverseBits(source) : source.ToArray();
        if (layout.Predicted)
        {
            UndoHorizontalPredictor(decoded, width, layout.Samples);
        }

        return decoded;
    }

    /// <summary>Expands bounded compressed chunky strips to straight BGRA.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="layout">The sample layout.</param>
    /// <param name="rowsPerStrip">The declared rows per strip.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="lengths">The encoded strip lengths.</param>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] ExpandCompressed(ReadOnlySpan<byte> data, int width, int height, PixelLayout layout, uint rowsPerStrip, uint[] offsets, uint[] lengths)
    {
        if (rowsPerStrip == 0)
        {
            throw new FormatException(InvalidData);
        }

        int rows = (int)Math.Min(rowsPerStrip, (uint)height);
        int stripCount = (height + rows - 1) / rows;
        if (offsets.Length != stripCount || lengths.Length != stripCount)
        {
            throw new FormatException(InvalidData);
        }

        for (int strip = 0; strip < stripCount; strip++)
        {
            _ = CheckedOffset(data, offsets[strip], lengths[strip]);
            int count = checked(width * Math.Min(rows, height - (strip * rows)) * layout.Samples);
            if (count > MaximumExpandedStrip)
            {
                throw new FormatException(InvalidData);
            }
        }

        var pixels = new byte[checked(width * height * BytesPerPixel)];
        int output = 0;
        for (int strip = 0; strip < stripCount; strip++)
        {
            int count = checked(width * Math.Min(rows, height - (strip * rows)) * layout.Samples);
            ReadOnlySpan<byte> source = data.Slice((int)offsets[strip], (int)lengths[strip]);
            if (layout.ReverseFillBits)
            {
                source = ReverseBits(source);
            }

            byte[] decoded = DecodeCompressed(source, count, layout.Compression);
            if (layout.Predicted)
            {
                UndoHorizontalPredictor(decoded, width, layout.Samples);
            }

            for (int input = 0; input < decoded.Length; input += layout.Samples)
            {
                CopyPixel(decoded.AsSpan(input), pixels.AsSpan(output), layout);
                output += BytesPerPixel;
            }
        }

        return pixels;
    }

    /// <summary>Expands one bounded compressed strip.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="length">The expected decoded length.</param>
    /// <param name="compression">The TIFF compression value.</param>
    /// <returns>The decoded bytes.</returns>
    private static byte[] DecodeCompressed(ReadOnlySpan<byte> source, int length, uint compression) => compression switch
    {
        PackBits => DecodePackBits(source, length),
        Lzw => TiffLzwDecoder.Decode(source, length),
        _ => DecodeDeflate(source, length),
    };

    /// <summary>Expands a zlib-wrapped Deflate strip to its exact expected length.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="length">The expected decoded length.</param>
    /// <returns>The decoded bytes.</returns>
    private static byte[] DecodeDeflate(ReadOnlySpan<byte> source, int length)
    {
        using var input = new MemoryStream(source.ToArray(), writable: false);
        using var decoder = new ZLibStream(input, CompressionMode.Decompress);
        var output = new byte[length];
        try
        {
            decoder.ReadExactly(output);
            if (decoder.ReadByte() != -1)
            {
                throw new FormatException(InvalidData);
            }
        }
        catch (IOException exception)
        {
            throw new FormatException(InvalidData, exception);
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException(InvalidData, exception);
        }

        if (source.Length < HeaderSize || BinaryPrimitives.ReadUInt32BigEndian(source[^LongSize..]) != Adler32(output))
        {
            throw new FormatException(InvalidData);
        }

        return output;
    }

    /// <summary>Calculates the zlib Adler-32 trailer over expanded bytes.</summary>
    /// <param name="data">The expanded strip.</param>
    /// <returns>The checksum.</returns>
    private static uint Adler32(ReadOnlySpan<byte> data)
    {
        const uint Modulus = 65_521;
        const int BlockSize = 5_552;
        uint first = 1;
        uint second = 0;
        while (!data.IsEmpty)
        {
            int count = Math.Min(data.Length, BlockSize);
            foreach (byte value in data[..count])
            {
                first += value;
                second += first;
            }

            first %= Modulus;
            second %= Modulus;
            data = data[count..];
        }

        return (second << 16) | first;
    }

    /// <summary>Decodes PackBits literal and repeated-byte runs into a fixed-size strip.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="length">The exact expected decoded length.</param>
    /// <returns>The decoded bytes.</returns>
    private static byte[] DecodePackBits(ReadOnlySpan<byte> source, int length)
    {
        var output = new byte[length];
        int input = 0;
        int written = 0;
        while (written < length)
        {
            if (input >= source.Length)
            {
                throw new FormatException(InvalidData);
            }

            int control = unchecked((sbyte)source[input]);
            input++;
            if (control >= 0)
            {
                int count = control + 1;
                if (count > source.Length - input || count > length - written)
                {
                    throw new FormatException(InvalidData);
                }

                source.Slice(input, count).CopyTo(output.AsSpan(written));
                input += count;
                written += count;
            }
            else if (control != sbyte.MinValue)
            {
                int count = 1 - control;
                if (input >= source.Length || count > length - written)
                {
                    throw new FormatException(InvalidData);
                }

                output.AsSpan(written, count).Fill(source[input]);
                input++;
                written += count;
            }
        }

        return output;
    }

    /// <summary>Expands supported strips arranged by plane and then by row.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="layout">The sample count and photometric interpretation.</param>
    /// <param name="rowsPerStrip">The declared rows per strip.</param>
    /// <param name="offsets">The strip offsets, ordered by plane.</param>
    /// <param name="lengths">The strip byte counts, ordered by plane.</param>
    /// <returns>The tightly packed straight BGRA pixels.</returns>
    private static byte[] ExpandPlanar(ReadOnlySpan<byte> data, int width, int height, PixelLayout layout, uint rowsPerStrip, uint[] offsets, uint[] lengths)
    {
        if (rowsPerStrip == 0)
        {
            throw new FormatException(InvalidData);
        }

        int rows = (int)Math.Min(rowsPerStrip, (uint)height);
        int stripsPerPlane = (height + rows - 1) / rows;
        if (offsets.Length != stripsPerPlane * layout.Samples || lengths.Length != offsets.Length)
        {
            throw new FormatException(InvalidData);
        }

        for (int plane = 0; plane < layout.Samples; plane++)
        {
            ValidatePlanarStrips(data, width, height, rows, offsets.AsSpan(plane * stripsPerPlane, stripsPerPlane), lengths.AsSpan(plane * stripsPerPlane, stripsPerPlane), layout);
        }

        var pixels = new byte[checked(width * height * BytesPerPixel)];
        for (int alpha = AlphaOffset; alpha < pixels.Length; alpha += BytesPerPixel)
        {
            pixels[alpha] = byte.MaxValue;
        }

        for (int plane = 0; plane < layout.Samples; plane++)
        {
            for (int strip = 0; strip < stripsPerPlane; strip++)
            {
                int input = (int)offsets[(plane * stripsPerPlane) + strip];
                int count = checked(width * Math.Min(rows, height - (strip * rows)));
                ReadOnlySpan<byte> source = ReadPlanarStrip(data, input, (int)lengths[(plane * stripsPerPlane) + strip], count, width, layout);
                int output = checked(strip * rows * width * BytesPerPixel);
                for (int index = 0; index < count; index++)
                {
                    int pixel = output + (index * BytesPerPixel);
                    CopyPlanarSample(pixels.AsSpan(pixel, BytesPerPixel), source[index], plane, layout);
                }
            }
        }

        return pixels;
    }

    /// <summary>Reads and optionally reconstructs one planar strip.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="offset">The strip offset.</param>
    /// <param name="length">The encoded strip length.</param>
    /// <param name="count">The expected decoded sample count.</param>
    /// <param name="width">The row width in pixels.</param>
    /// <param name="layout">The image layout.</param>
    /// <returns>The decoded samples.</returns>
    private static ReadOnlySpan<byte> ReadPlanarStrip(ReadOnlySpan<byte> data, int offset, int length, int count, int width, PixelLayout layout)
    {
        ReadOnlySpan<byte> input = data.Slice(offset, layout.Compressed ? length : count);
        if (layout.ReverseFillBits)
        {
            input = ReverseBits(input);
        }

        if (layout.Compressed)
        {
            byte[] expanded = DecodeCompressed(input, count, layout.Compression);
            if (layout.Predicted)
            {
                UndoHorizontalPredictor(expanded, width, 1);
            }

            return expanded;
        }

        ReadOnlySpan<byte> source = input;
        if (!layout.Predicted)
        {
            return source;
        }

        byte[] decoded = source.ToArray();
        UndoHorizontalPredictor(decoded, width, 1);
        return decoded;
    }

    /// <summary>Reverses the bit order in each encoded strip byte.</summary>
    /// <param name="source">The low-order-first bytes.</param>
    /// <returns>The high-order-first bytes.</returns>
    private static byte[] ReverseBits(ReadOnlySpan<byte> source)
    {
        const int PairMask = 0x55;
        const int NibbleMask = 0x33;
        const int HalfByteMask = 0x0F;
        const int HalfByteBits = 4;
        var result = new byte[source.Length];
        for (int index = 0; index < source.Length; index++)
        {
            int value = source[index];
            value = ((value & PairMask) << 1) | ((value >> 1) & PairMask);
            value = ((value & NibbleMask) << 2) | ((value >> 2) & NibbleMask);
            result[index] = (byte)(((value & HalfByteMask) << HalfByteBits) | (value >> HalfByteBits));
        }

        return result;
    }

    /// <summary>Validates one plane of compressed or uncompressed strips.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="rows">The rows per strip.</param>
    /// <param name="offsets">The plane's strip offsets.</param>
    /// <param name="lengths">The plane's strip lengths.</param>
    /// <param name="layout">The image layout.</param>
    private static void ValidatePlanarStrips(ReadOnlySpan<byte> data, int width, int height, int rows, ReadOnlySpan<uint> offsets, ReadOnlySpan<uint> lengths, PixelLayout layout)
    {
        if (!layout.Compressed)
        {
            ValidateStrips(data, width, height, 1, rows, offsets, lengths);
            ValidatePredictorSize(width, rows, 1, layout.Predicted);
            return;
        }

        for (int strip = 0; strip < offsets.Length; strip++)
        {
            _ = CheckedOffset(data, offsets[strip], lengths[strip]);
            if (checked(width * Math.Min(rows, height - (strip * rows))) > MaximumExpandedStrip)
            {
                throw new FormatException(InvalidData);
            }
        }
    }

    /// <summary>Limits temporary buffers for horizontally predicted uncompressed strips.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="rows">The maximum number of rows in a strip.</param>
    /// <param name="samples">The number of bytes per pixel in the strip.</param>
    /// <param name="predicted">Whether horizontal differencing is enabled.</param>
    private static void ValidatePredictorSize(int width, int rows, int samples, bool predicted)
    {
        if (!predicted || checked(width * rows * samples) <= MaximumExpandedStrip)
        {
            return;
        }

        throw new FormatException(InvalidData);
    }

    /// <summary>Reconstructs each row's 8-bit samples from horizontal differences.</summary>
    /// <param name="data">The decoded strip to update.</param>
    /// <param name="width">The row width in pixels.</param>
    /// <param name="samples">The number of samples per pixel in this strip.</param>
    private static void UndoHorizontalPredictor(Span<byte> data, int width, int samples)
    {
        int rowBytes = checked(width * samples);
        for (int row = 0; row < data.Length; row += rowBytes)
        {
            for (int index = row + samples; index < row + rowBytes; index++)
            {
                data[index] = unchecked((byte)(data[index] + data[index - samples]));
            }
        }
    }

    /// <summary>Writes one planar sample to a straight BGRA pixel.</summary>
    /// <param name="pixel">The destination pixel.</param>
    /// <param name="sample">The source sample.</param>
    /// <param name="plane">The source plane index.</param>
    /// <param name="layout">The sample count and photometric interpretation.</param>
    private static void CopyPlanarSample(Span<byte> pixel, byte sample, int plane, PixelLayout layout)
    {
        if (layout.Palette is not null)
        {
            layout.Palette.AsSpan(sample * BytesPerPixel, BytesPerPixel).CopyTo(pixel);
            return;
        }

        if (layout.Samples is 1 or GrayAlphaSamples)
        {
            if (plane == 0)
            {
                byte gray = layout.Photometric == 0 ? (byte)(byte.MaxValue - sample) : sample;
                pixel[0] = gray;
                pixel[1] = gray;
                pixel[RedOffset] = gray;
            }
            else
            {
                pixel[AlphaOffset] = sample;
            }

            return;
        }

        int channel = plane == AlphaOffset ? AlphaOffset : RedOffset - plane;
        pixel[channel] = sample;
    }

    /// <summary>Expands one sample group to straight BGRA.</summary>
    /// <param name="source">The source samples.</param>
    /// <param name="destination">The BGRA destination.</param>
    /// <param name="layout">The source layout.</param>
    private static void CopyPixel(ReadOnlySpan<byte> source, Span<byte> destination, PixelLayout layout)
    {
        if (layout.Palette is not null)
        {
            layout.Palette.AsSpan(source[0] * BytesPerPixel, BytesPerPixel).CopyTo(destination);
            return;
        }

        if (layout.Samples is 1 or GrayAlphaSamples)
        {
            byte gray = layout.Photometric == 0 ? (byte)(byte.MaxValue - source[0]) : source[0];
            destination[0] = gray;
            destination[1] = gray;
            destination[RedOffset] = gray;
            destination[AlphaOffset] = layout.Samples == GrayAlphaSamples ? source[1] : byte.MaxValue;
            return;
        }

        destination[0] = source[RedOffset];
        destination[1] = source[1];
        destination[RedOffset] = source[0];
        destination[AlphaOffset] = layout.Samples == RgbaSamples ? source[AlphaOffset] : byte.MaxValue;
    }

    /// <summary>Validates every strip before allocating the decoded pixel buffer.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="samples">The sample count.</param>
    /// <param name="rows">The rows per strip.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="lengths">The strip byte counts.</param>
    private static void ValidateStrips(ReadOnlySpan<byte> data, int width, int height, int samples, int rows, ReadOnlySpan<uint> offsets, ReadOnlySpan<uint> lengths)
    {
        for (int strip = 0; strip < offsets.Length; strip++)
        {
            int required = checked(width * Math.Min(rows, height - (strip * rows)) * samples);
            if (lengths[strip] < required)
            {
                throw new FormatException(InvalidData);
            }

            _ = CheckedOffset(data, offsets[strip], lengths[strip]);
        }
    }

    /// <summary>Checks the optional sample-format tag.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The number of samples per pixel.</param>
    /// <returns>Whether all samples are unsigned integers.</returns>
    private static bool HasUnsignedSamples(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint samples)
    {
        if (!directory.TryGetValue(SampleFormatTag, out var entry))
        {
            return true;
        }

        uint[] values = Values(data, entry, bigEndian);
        return (values.Length == 1 || values.Length == samples) && AllEqual(values, 1);
    }

    /// <summary>Reads an optional TIFF resolution rational.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="tag">The resolution tag.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="unit">The declared resolution unit.</param>
    /// <returns>The positive resolution or the default.</returns>
    private static double Resolution(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, ushort tag, bool bigEndian, uint unit)
    {
        const double DefaultDpi = 96;
        if (!directory.TryGetValue(tag, out var entry) || entry.Type != RationalType || entry.Count != 1)
        {
            return DefaultDpi;
        }

        int offset = CheckedOffset(data, ReadUInt32(data, entry.ValueOffset, bigEndian), HeaderSize);
        uint numerator = ReadUInt32(data, offset, bigEndian);
        uint denominator = ReadUInt32(data, offset + LongSize, bigEndian);
        if (numerator == 0 || denominator == 0)
        {
            return DefaultDpi;
        }

        double resolution = (double)numerator / denominator;
        return unit == CentimetreUnit ? resolution * CentimetresPerInch : resolution;
    }

    /// <summary>Reads an optional single-valued unsigned field.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="tag">The field tag.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="fallback">The value used when the field is absent.</param>
    /// <returns>The field value.</returns>
    private static uint Scalar(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, ushort tag, bool bigEndian, uint fallback)
    {
        if (!directory.TryGetValue(tag, out var entry))
        {
            return fallback;
        }

        uint[] values = Values(data, entry, bigEndian);
        return values.Length == 1 ? values[0] : throw new FormatException(InvalidData);
    }

    /// <summary>Gets a required directory entry.</summary>
    /// <param name="directory">The frame directory.</param>
    /// <param name="tag">The field tag.</param>
    /// <returns>The entry.</returns>
    private static Entry Required(Dictionary<ushort, Entry> directory, ushort tag) =>
        directory.TryGetValue(tag, out var entry) ? entry : throw new FormatException(InvalidData);

    /// <summary>Reads a bounded array of SHORT or LONG values.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="entry">The field entry.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <returns>The values.</returns>
    private static uint[] Values(ReadOnlySpan<byte> data, Entry entry, bool bigEndian)
    {
        int size = entry.Type switch { ShortType => ShortSize, LongType => LongSize, _ => throw new NotSupportedException(UnsupportedData) };
        if (entry.Count == 0 || entry.Count > MaximumDimension)
        {
            throw new FormatException(InvalidData);
        }

        int length = checked((int)entry.Count * size);
        int start = length <= LongSize ? entry.ValueOffset : CheckedOffset(data, ReadUInt32(data, entry.ValueOffset, bigEndian), (uint)length);
        var values = new uint[entry.Count];
        for (int index = 0; index < values.Length; index++)
        {
            int position = start + (index * size);
            values[index] = size == ShortSize ? ReadUInt16(data, position, bigEndian) : ReadUInt32(data, position, bigEndian);
        }

        return values;
    }

    /// <summary>Validates a byte range before converting its offset.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="length">The range length.</param>
    /// <returns>The valid integer offset.</returns>
    private static int CheckedOffset(ReadOnlySpan<byte> data, uint offset, uint length) =>
        (ulong)offset + length <= (ulong)data.Length ? (int)offset : throw new FormatException(InvalidData);

    /// <summary>Reads an endian-aware 16-bit value from a validated range.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="offset">The value offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset, bool bigEndian) => bigEndian
        ? BinaryPrimitives.ReadUInt16BigEndian(data[offset..])
        : BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    /// <summary>Reads an endian-aware 32-bit value from a validated range.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="offset">The value offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset, bool bigEndian) => bigEndian
        ? BinaryPrimitives.ReadUInt32BigEndian(data[offset..])
        : BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    /// <summary>A TIFF entry's type, count and value field location.</summary>
    /// <param name="Type">The TIFF field type.</param>
    /// <param name="Count">The number of values.</param>
    /// <param name="ValueOffset">The location of the inline value or offset.</param>
    private readonly record struct Entry(ushort Type, uint Count, int ValueOffset);

    /// <summary>The pixel sample count and photometric interpretation.</summary>
    /// <param name="Samples">The number of samples per pixel.</param>
    /// <param name="Photometric">The TIFF photometric interpretation.</param>
    /// <param name="Compression">The TIFF compression value.</param>
    /// <param name="Predicted">Whether the samples use horizontal differencing.</param>
    /// <param name="Palette">The optional packed BGRA color map.</param>
    /// <param name="Bits">The bits per sample.</param>
    /// <param name="Planar">The TIFF planar configuration.</param>
    /// <param name="FillOrder">The TIFF bit fill order.</param>
    private sealed record PixelLayout(int Samples, uint Photometric, uint Compression, bool Predicted, byte[]? Palette, int Bits, uint Planar, uint FillOrder)
    {
        /// <summary>Gets a value indicating whether the strips are compressed.</summary>
        internal bool Compressed => Compression != 1;

        /// <summary>Gets a value indicating whether strip bytes require bit reversal.</summary>
        internal bool ReverseFillBits => FillOrder == LowOrderFirst;
    }
}
