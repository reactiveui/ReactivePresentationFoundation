// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia;

/// <summary>Reads and validates the pixel layout of a TIFF directory.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The bits-per-sample tag.</summary>
    private const ushort BitsTag = 258;

    /// <summary>The compression tag.</summary>
    private const ushort CompressionTag = 259;

    /// <summary>The photometric interpretation tag.</summary>
    private const ushort PhotometricTag = 262;

    /// <summary>The TIFF bit fill-order tag.</summary>
    private const ushort FillOrderTag = 266;

    /// <summary>The rows-per-strip tag.</summary>
    private const ushort RowsTag = 278;

    /// <summary>The strip byte counts tag.</summary>
    private const ushort StripLengthsTag = 279;

    /// <summary>The planar configuration tag.</summary>
    private const ushort PlanarTag = 284;

    /// <summary>The T.4 options tag.</summary>
    private const ushort T4OptionsTag = 292;

    /// <summary>The T.6 options tag.</summary>
    private const ushort T6OptionsTag = 293;

    /// <summary>The TIFF predictor tag.</summary>
    private const ushort PredictorTag = 317;

    /// <summary>The TIFF palette color-map tag.</summary>
    private const ushort ColorMapTag = 320;

    /// <summary>The tile width tag.</summary>
    private const ushort TileWidthTag = 322;

    /// <summary>The tile length tag.</summary>
    private const ushort TileLengthTag = 323;

    /// <summary>The tile offsets tag.</summary>
    private const ushort TileOffsetsTag = 324;

    /// <summary>The tile byte counts tag.</summary>
    private const ushort TileLengthsTag = 325;

    /// <summary>The ink set tag.</summary>
    private const ushort InkSetTag = 332;

    /// <summary>The extra samples tag.</summary>
    private const ushort ExtraSamplesTag = 338;

    /// <summary>The sample format tag.</summary>
    private const ushort SampleFormatTag = 339;

    /// <summary>The JPEG tables tag.</summary>
    private const ushort JpegTablesTag = 347;

    /// <summary>The TIFF low-order-first fill value.</summary>
    private const uint LowOrderFirst = 2;

    /// <summary>The separate-plane configuration value.</summary>
    private const uint SeparatePlanes = 2;

    /// <summary>The uncompressed compression identifier.</summary>
    private const uint Uncompressed = 1;

    /// <summary>The TIFF LZW compression identifier.</summary>
    private const uint Lzw = 5;

    /// <summary>The JPEG (TIFF technical note 2) compression identifier.</summary>
    private const uint Jpeg = 7;

    /// <summary>The Adobe Deflate compression identifier.</summary>
    private const uint Deflate = 8;

    /// <summary>The PackBits compression identifier.</summary>
    private const uint PackBits = 32_773;

    /// <summary>The legacy Deflate compression identifier.</summary>
    private const uint LegacyDeflate = 32_946;

    /// <summary>The maximum expanded size of one compressed strip or tile.</summary>
    private const int MaximumExpandedStrip = 32 * 1024 * 1024;

    /// <summary>The horizontal differencing predictor.</summary>
    private const uint HorizontalPredictor = 2;

    /// <summary>The floating-point predictor.</summary>
    private const uint FloatingPointPredictor = 3;

    /// <summary>The white-is-zero photometric interpretation.</summary>
    private const uint WhiteIsZero = 0;

    /// <summary>The grayscale photometric interpretation with zero as black.</summary>
    private const uint BlackIsZero = 1;

    /// <summary>The RGB photometric interpretation.</summary>
    private const uint PhotometricRgb = 2;

    /// <summary>The indexed color photometric interpretation.</summary>
    private const uint PhotometricPalette = 3;

    /// <summary>The separated (CMYK) photometric interpretation.</summary>
    private const uint PhotometricSeparated = 5;

    /// <summary>The YCbCr photometric interpretation.</summary>
    private const uint PhotometricYCbCr = 6;

    /// <summary>The CMYK ink set.</summary>
    private const uint CmykInkSet = 1;

    /// <summary>The unsigned integer sample format.</summary>
    private const uint UnsignedSamples = 1;

    /// <summary>The IEEE floating-point sample format.</summary>
    private const uint FloatSamples = 3;

    /// <summary>The number of separate color components in a palette.</summary>
    private const int PaletteComponents = 3;

    /// <summary>The blue plane index in a TIFF color map.</summary>
    private const int BluePlane = 2;

    /// <summary>The shift from a TIFF 16-bit color-map value to eight bits.</summary>
    private const int ColorMapShift = 8;

    /// <summary>The number of RGB samples.</summary>
    private const int RgbSamples = 3;

    /// <summary>The number of grayscale and alpha samples.</summary>
    private const int GrayAlphaSamples = 2;

    /// <summary>The number of RGBA and CMYK samples.</summary>
    private const int RgbaSamples = 4;

    /// <summary>The TIFF straight-alpha extra-sample value.</summary>
    private const uint StraightAlpha = 2;

    /// <summary>The TIFF associated, premultiplied alpha extra-sample value.</summary>
    private const uint AssociatedAlpha = 1;

    /// <summary>Eight bits per sample.</summary>
    private const int ByteBits = 8;

    /// <summary>Sixteen bits per sample.</summary>
    private const int WordBits = 16;

    /// <summary>Thirty-two bits per sample.</summary>
    private const int FloatBits = 32;

    /// <summary>A two-bit sample.</summary>
    private const int TwoBits = 2;

    /// <summary>A four-bit sample.</summary>
    private const int FourBits = 4;

    /// <summary>The red channel offset in BGRA.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha channel offset in BGRA.</summary>
    private const int AlphaOffset = 3;

    /// <summary>How decoded samples become output pixels.</summary>
    private enum PixelKind
    {
        /// <summary>8-bit gray, gray and alpha, RGB or RGBA to BGRA.</summary>
        Bgra,

        /// <summary>1-, 2-, 4- or 8-bit palette indices in WIC order.</summary>
        Indexed,

        /// <summary>1-bit gray to <c>BlackWhite</c>.</summary>
        BlackWhite,

        /// <summary>2- or 4-bit gray to <c>Gray4</c>.</summary>
        Gray4,

        /// <summary>16-bit samples to a 16-bit-per-channel format.</summary>
        Words,

        /// <summary>32-bit floating-point samples to a float format.</summary>
        Floats,

        /// <summary>8-bit CMYK to <c>Cmyk32</c>.</summary>
        Cmyk,

        /// <summary>Uncompressed, subsampled YCbCr data units to BGRA.</summary>
        YCbCr,

        /// <summary>JPEG data decoded to BGRA by the host's JPEG codec.</summary>
        Jpeg,
    }

    /// <summary>Reads and validates the layout of a frame directory.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <returns>The layout.</returns>
    private static TiffLayout ReadLayout(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, int width, int height, uint samples)
    {
        var layout = new TiffLayout
        {
            Width = width,
            Height = height,
            Samples = (int)Math.Min(samples, int.MaxValue),
            BigEndian = bigEndian,
            Compression = Scalar(data, directory, CompressionTag, bigEndian, Uncompressed),
            Photometric = Scalar(data, directory, PhotometricTag, bigEndian, WhiteIsZero),
            Planar = Scalar(data, directory, PlanarTag, bigEndian, 1) == SeparatePlanes,
            Predictor = Scalar(data, directory, PredictorTag, bigEndian, 1),
            ExtraSamples = Scalar(data, directory, ExtraSamplesTag, bigEndian, 0),
        };
        uint planar = Scalar(data, directory, PlanarTag, bigEndian, 1);
        uint fillOrder = Scalar(data, directory, FillOrderTag, bigEndian, 1);
        uint bits = ReadUniform(data, directory, BitsTag, bigEndian, samples, 1);
        layout.Bits = bits > FloatBits ? throw new NotSupportedException(UnsupportedData) : (int)bits;
        layout.SampleFormat = ReadUniform(data, directory, SampleFormatTag, bigEndian, samples, UnsignedSamples);
        if (planar is not (1 or SeparatePlanes) || fillOrder is not (1 or LowOrderFirst) || !Classify(data, directory, layout))
        {
            throw new NotSupportedException(UnsupportedData);
        }

        // JPEG data is always high-order first; the other codings follow the fill order, as libtiff reads them.
        layout.ReverseBits = fillOrder == LowOrderFirst && layout.Kind != PixelKind.Jpeg;
        layout.Palette = ReadPalette(data, directory, bigEndian, layout.Photometric, layout.Bits);
        ReadCodingOptions(data, directory, layout);
        ReadSegments(data, directory, layout);
        return layout;
    }

    /// <summary>Reads a per-sample field whose values must all be equal.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="tag">The field tag.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="fallback">The value when the field is absent.</param>
    /// <returns>The common value.</returns>
    private static uint ReadUniform(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, ushort tag, bool bigEndian, uint samples, uint fallback)
    {
        if (!directory.TryGetValue(tag, out var entry))
        {
            return fallback;
        }

        uint[] values = Values(data, entry, bigEndian);
        if (values.Length != 1 && values.Length != samples)
        {
            throw new NotSupportedException(UnsupportedData);
        }

        for (int index = 1; index < values.Length; index++)
        {
            if (values[index] != values[0])
            {
                throw new NotSupportedException(UnsupportedData);
            }
        }

        return values[0];
    }

    /// <summary>Selects the output format and conversion, and checks the compression and predictor against them.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout, which receives the format and kind.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool Classify(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        bool knownSamples = layout.SampleFormat == UnsignedSamples || (layout.SampleFormat == FloatSamples && layout.Bits == FloatBits);
        if (!knownSamples)
        {
            return false;
        }

        bool selected = layout.Compression == Jpeg ? ClassifyJpeg(layout) : ClassifyPhotometric(data, directory, layout);
        return selected && HasSupportedCompression(layout) && HasSupportedPredictor(layout);
    }

    /// <summary>Classifies the samples by their photometric interpretation.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyPhotometric(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout) => layout.Photometric switch
    {
        WhiteIsZero or BlackIsZero => ClassifyGray(layout),
        PhotometricRgb => ClassifyRgb(layout),
        PhotometricPalette => ClassifyPalette(layout),
        PhotometricSeparated => ClassifySeparated(data, directory, layout),
        PhotometricYCbCr => ClassifyYCbCr(layout),
        _ => false,
    };

    /// <summary>Classifies 8-bit CMYK samples.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifySeparated(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout) =>
        layout.Samples == RgbaSamples && IsUnsignedBytes(layout) &&
        Scalar(data, directory, InkSetTag, layout.BigEndian, CmykInkSet) == CmykInkSet && Select(layout, PixelKind.Cmyk, PixelFormats.Cmyk32);

    /// <summary>Classifies uncompressed 8-bit YCbCr data units.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyYCbCr(TiffLayout layout) =>
        layout.Samples == RgbSamples && IsUnsignedBytes(layout) && !layout.Planar && Select(layout, PixelKind.YCbCr, PixelFormats.Bgra32);

    /// <summary>Checks for unsigned 8-bit samples.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the samples are unsigned bytes.</returns>
    private static bool IsUnsignedBytes(TiffLayout layout) => layout.Bits == ByteBits && layout.SampleFormat == UnsignedSamples;

    /// <summary>Classifies grayscale with optional straight alpha.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyGray(TiffLayout layout)
    {
        if (layout.Samples == GrayAlphaSamples)
        {
            return ClassifyGrayAlpha(layout);
        }

        if (layout.Samples != 1)
        {
            return false;
        }

        return layout.SampleFormat == FloatSamples
            ? layout.Photometric == BlackIsZero && Select(layout, PixelKind.Floats, PixelFormats.Gray32Float)
            : ClassifyIntegerGray(layout);
    }

    /// <summary>Classifies single-sample unsigned grayscale.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyIntegerGray(TiffLayout layout)
    {
        return layout.Bits switch
        {
            1 => Select(layout, PixelKind.BlackWhite, PixelFormats.BlackWhite),
            TwoBits or FourBits => Select(layout, PixelKind.Gray4, PixelFormats.Gray4),
            ByteBits => Select(layout, PixelKind.Bgra, PixelFormats.Bgra32),
            WordBits => Select(layout, PixelKind.Words, PixelFormats.Gray16),
            _ => false,
        };
    }

    /// <summary>Classifies grayscale with straight alpha.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyGrayAlpha(TiffLayout layout) =>
        layout.ExtraSamples == StraightAlpha && layout.SampleFormat == UnsignedSamples && layout.Bits switch
        {
            ByteBits => Select(layout, PixelKind.Bgra, PixelFormats.Bgra32),
            WordBits => Select(layout, PixelKind.Words, PixelFormats.Rgba64),
            _ => false,
        };

    /// <summary>Classifies RGB with optional straight or associated alpha.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyRgb(TiffLayout layout)
    {
        bool alpha = layout.Samples == RgbaSamples;
        if (layout.Samples != RgbSamples && !alpha)
        {
            return false;
        }

        if (alpha && layout.ExtraSamples is not (StraightAlpha or AssociatedAlpha))
        {
            return false;
        }

        bool premultiplied = alpha && layout.ExtraSamples == AssociatedAlpha;
        return layout.SampleFormat == FloatSamples ? ClassifyFloatRgb(layout, alpha, premultiplied) : ClassifyIntegerRgb(layout, alpha, premultiplied);
    }

    /// <summary>Classifies 32-bit floating-point RGB with optional alpha.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="alpha">Whether there is an alpha sample.</param>
    /// <param name="premultiplied">Whether the alpha is associated.</param>
    /// <returns>Always true.</returns>
    private static bool ClassifyFloatRgb(TiffLayout layout, bool alpha, bool premultiplied)
    {
        PixelFormat withAlpha = premultiplied ? PixelFormats.Prgba128Float : PixelFormats.Rgba128Float;
        return Select(layout, PixelKind.Floats, alpha ? withAlpha : PixelFormats.Rgb128Float);
    }

    /// <summary>Classifies 8- and 16-bit RGB with optional alpha.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="alpha">Whether there is an alpha sample.</param>
    /// <param name="premultiplied">Whether the alpha is associated.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyIntegerRgb(TiffLayout layout, bool alpha, bool premultiplied)
    {
        if (layout.Bits == ByteBits)
        {
            return Select(layout, PixelKind.Bgra, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32);
        }

        if (layout.Bits != WordBits)
        {
            return false;
        }

        PixelFormat withAlpha = premultiplied ? PixelFormats.Prgba64 : PixelFormats.Rgba64;
        return Select(layout, PixelKind.Words, alpha ? withAlpha : PixelFormats.Rgb48);
    }

    /// <summary>Classifies palette indices.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyPalette(TiffLayout layout) =>
        layout.Samples == 1 && layout.SampleFormat == UnsignedSamples && layout.Bits switch
        {
            ByteBits => Select(layout, PixelKind.Indexed, PixelFormats.Indexed8),
            1 => layout.Predictor == 1 && Select(layout, PixelKind.Indexed, PixelFormats.Indexed1),
            TwoBits or FourBits => layout.Predictor == 1 && Select(layout, PixelKind.Indexed, PixelFormats.Indexed4),
            _ => false,
        };

    /// <summary>Classifies JPEG-compressed 8-bit grayscale, RGB and YCbCr, which the host's JPEG codec decodes to BGRA.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout is supported.</returns>
    private static bool ClassifyJpeg(TiffLayout layout)
    {
        if (!IsUnsignedBytes(layout) || layout.Planar)
        {
            return false;
        }

        bool gray = layout.Samples == 1 && layout.Photometric is WhiteIsZero or BlackIsZero;
        bool color = layout.Samples == RgbSamples && layout.Photometric is PhotometricRgb or PhotometricYCbCr;
        return (gray || color) && Select(layout, PixelKind.Jpeg, PixelFormats.Bgra32);
    }

    /// <summary>Stores the output kind and format.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="kind">The conversion.</param>
    /// <param name="format">The output format.</param>
    /// <returns>Always true.</returns>
    private static bool Select(TiffLayout layout, PixelKind kind, PixelFormat format)
    {
        layout.Kind = kind;
        layout.Format = format;
        layout.Stride = checked((int)((((long)layout.Width * format.BitsPerPixel) + ByteBits - 1) / ByteBits));
        return true;
    }

    /// <summary>Checks for a compression whose output is the stored samples.</summary>
    /// <param name="compression">The compression.</param>
    /// <returns>Whether the compression is uncompressed, PackBits, LZW or Deflate.</returns>
    private static bool IsGeneralCompression(uint compression) => compression is Uncompressed or PackBits or Lzw or Deflate or LegacyDeflate;

    /// <summary>Checks the compression against the sample layout.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the compression is supported.</returns>
    private static bool HasSupportedCompression(TiffLayout layout) =>
        IsGeneralCompression(layout.Compression) ? layout.Kind != PixelKind.Jpeg : HasSupportedCodedCompression(layout);

    /// <summary>Checks a CCITT or JPEG compression against the sample layout.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether CCITT codes bilevel data or JPEG codes JPEG-classified data.</returns>
    private static bool HasSupportedCodedCompression(TiffLayout layout) =>
        layout.Compression is TiffCcittDecoder.ModifiedHuffman or TiffCcittDecoder.Group3 or TiffCcittDecoder.Group4
            ? layout.Kind == PixelKind.BlackWhite
            : layout.Compression == Jpeg && layout.Kind == PixelKind.Jpeg;

    /// <summary>Checks the predictor against the sample layout.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the predictor is supported.</returns>
    private static bool HasSupportedPredictor(TiffLayout layout)
    {
        if (layout.Predictor == 1)
        {
            return true;
        }

        if (!IsGeneralCompression(layout.Compression))
        {
            return false;
        }

        return layout.Predictor == FloatingPointPredictor
            ? layout.SampleFormat == FloatSamples
            : layout.Predictor == HorizontalPredictor && layout.SampleFormat == UnsignedSamples && layout.Bits is ByteBits or WordBits && layout.Kind != PixelKind.YCbCr;
    }

    /// <summary>Reads the CCITT options, the YCbCr subsampling and coefficients, and the JPEG tables.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    private static void ReadCodingOptions(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        if (layout.Compression is TiffCcittDecoder.Group3 or TiffCcittDecoder.Group4)
        {
            layout.CodingOptions = Scalar(data, directory, layout.Compression == TiffCcittDecoder.Group3 ? T4OptionsTag : T6OptionsTag, layout.BigEndian, 0);
            if ((layout.CodingOptions & TiffCcittDecoder.UncompressedMode) != 0)
            {
                throw new NotSupportedException(UnsupportedData);
            }
        }

        if (layout.Kind == PixelKind.YCbCr)
        {
            ReadYCbCr(data, directory, layout);
        }

        if (layout.Kind == PixelKind.Jpeg)
        {
            ReadJpegTables(data, directory, layout);
        }
    }

    /// <summary>Locates the abbreviated JPEG table specification shared by the segments.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    private static void ReadJpegTables(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        if (!directory.TryGetValue(JpegTablesTag, out var tables))
        {
            return;
        }

        const ushort ByteType = 1;
        const ushort UndefinedType = 7;
        if (tables.Type is not (ByteType or UndefinedType) || tables.Count > MaximumExpandedStrip)
        {
            throw new FormatException(InvalidData);
        }

        layout.TablesOffset = tables.Count <= LongSize ? tables.ValueOffset : CheckedOffset(data, ReadUInt32(data, tables.ValueOffset, layout.BigEndian), tables.Count);
        layout.TablesLength = (int)tables.Count;
    }

    /// <summary>Reads the strip or tile geometry, offsets and byte counts.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="layout">The layout.</param>
    private static void ReadSegments(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, TiffLayout layout)
    {
        if (directory.ContainsKey(TileWidthTag))
        {
            layout.SegmentWidth = (int)Math.Min(Scalar(data, directory, TileWidthTag, layout.BigEndian, 0), int.MaxValue);
            layout.SegmentHeight = (int)Math.Min(Scalar(data, directory, TileLengthTag, layout.BigEndian, 0), int.MaxValue);
            if (layout.SegmentWidth == 0 || layout.SegmentHeight == 0 || layout.SegmentWidth > MaximumDimension || layout.SegmentHeight > MaximumDimension)
            {
                throw new FormatException(InvalidData);
            }

            layout.Tiled = true;
            layout.Offsets = Values(data, Required(directory, TileOffsetsTag), layout.BigEndian);
            layout.Lengths = Values(data, Required(directory, TileLengthsTag), layout.BigEndian);
        }
        else
        {
            layout.Offsets = Values(data, Required(directory, StripOffsetsTag), layout.BigEndian);
            layout.Lengths = Values(data, Required(directory, StripLengthsTag), layout.BigEndian);
            uint rowsPerStrip = Scalar(data, directory, RowsTag, layout.BigEndian, uint.MaxValue);
            if (rowsPerStrip == 0)
            {
                throw new FormatException(InvalidData);
            }

            layout.SegmentWidth = layout.Width;
            layout.SegmentHeight = (int)Math.Min(rowsPerStrip, (uint)layout.Height);
        }

        layout.Across = (layout.Width + layout.SegmentWidth - 1) / layout.SegmentWidth;
        layout.Down = (layout.Height + layout.SegmentHeight - 1) / layout.SegmentHeight;
        long count = (long)layout.Across * layout.Down * layout.Planes;
        if (layout.Offsets.Length != count || layout.Lengths.Length != count)
        {
            throw new FormatException(InvalidData);
        }
    }

    /// <summary>Reads a TIFF color map into opaque BGRA entries.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <param name="photometric">The frame's photometric interpretation.</param>
    /// <param name="bits">The palette index width.</param>
    /// <returns>The packed palette, or null for non-indexed images.</returns>
    private static byte[]? ReadPalette(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, uint photometric, int bits)
    {
        if (photometric != PhotometricPalette)
        {
            return null;
        }

        Entry entry = Required(directory, ColorMapTag);
        int paletteSize = 1 << bits;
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

    /// <summary>The pixel layout, coding and segment geometry of one frame.</summary>
    private sealed class TiffLayout
    {
        /// <summary>The YCbCr conversion, created when first used.</summary>
        private double[]? _conversion;

        /// <summary>Gets or sets the frame width.</summary>
        internal int Width { get; set; }

        /// <summary>Gets or sets the frame height.</summary>
        internal int Height { get; set; }

        /// <summary>Gets or sets the samples per pixel.</summary>
        internal int Samples { get; set; }

        /// <summary>Gets or sets the bits per sample.</summary>
        internal int Bits { get; set; }

        /// <summary>Gets or sets the sample format.</summary>
        internal uint SampleFormat { get; set; }

        /// <summary>Gets or sets a value indicating whether multi-byte samples are big-endian.</summary>
        internal bool BigEndian { get; set; }

        /// <summary>Gets or sets the compression.</summary>
        internal uint Compression { get; set; }

        /// <summary>Gets or sets the photometric interpretation.</summary>
        internal uint Photometric { get; set; }

        /// <summary>Gets or sets a value indicating whether each sample has its own plane.</summary>
        internal bool Planar { get; set; }

        /// <summary>Gets or sets the predictor.</summary>
        internal uint Predictor { get; set; }

        /// <summary>Gets or sets the meaning of the extra sample.</summary>
        internal uint ExtraSamples { get; set; }

        /// <summary>Gets or sets a value indicating whether the encoded bytes are low-order-bit first.</summary>
        internal bool ReverseBits { get; set; }

        /// <summary>Gets or sets the packed BGRA palette.</summary>
        internal byte[]? Palette { get; set; }

        /// <summary>Gets or sets the conversion to the output format.</summary>
        internal PixelKind Kind { get; set; }

        /// <summary>Gets or sets the output format.</summary>
        internal PixelFormat Format { get; set; }

        /// <summary>Gets or sets the output stride.</summary>
        internal int Stride { get; set; }

        /// <summary>Gets or sets the T.4 or T.6 options.</summary>
        internal uint CodingOptions { get; set; }

        /// <summary>Gets or sets the horizontal YCbCr subsampling.</summary>
        internal int SubsampleX { get; set; } = 1;

        /// <summary>Gets or sets the vertical YCbCr subsampling.</summary>
        internal int SubsampleY { get; set; } = 1;

        /// <summary>Gets the YCbCr conversion: the three luma coefficients, then the six reference black and white values.</summary>
        internal double[] YCbCrConversion => _conversion ??= new double[ConversionValues];

        /// <summary>Gets or sets the offset of the JPEG tables.</summary>
        internal int TablesOffset { get; set; }

        /// <summary>Gets or sets the length of the JPEG tables, or zero for none.</summary>
        internal int TablesLength { get; set; }

        /// <summary>Gets or sets a value indicating whether the segments are tiles.</summary>
        internal bool Tiled { get; set; }

        /// <summary>Gets or sets the segment width: the tile width or the frame width.</summary>
        internal int SegmentWidth { get; set; }

        /// <summary>Gets or sets the segment height: the tile length or the rows per strip.</summary>
        internal int SegmentHeight { get; set; }

        /// <summary>Gets or sets the segments across a plane.</summary>
        internal int Across { get; set; }

        /// <summary>Gets or sets the segments down a plane.</summary>
        internal int Down { get; set; }

        /// <summary>Gets or sets the segment offsets, plane by plane.</summary>
        internal uint[] Offsets { get; set; } = [];

        /// <summary>Gets or sets the segment byte counts, plane by plane.</summary>
        internal uint[] Lengths { get; set; } = [];

        /// <summary>Gets the number of planes.</summary>
        internal int Planes => Planar ? Samples : 1;

        /// <summary>Gets the samples in one pixel of a segment.</summary>
        internal int SegmentSamples => Planar ? 1 : Samples;

        /// <summary>Gets a value indicating whether the segments are compressed.</summary>
        internal bool Compressed => Compression != Uncompressed;
    }
}
