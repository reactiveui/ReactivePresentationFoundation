// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes TIFF frames: strips and tiles, uncompressed, PackBits, LZW, Deflate, CCITT and JPEG, in the pixel formats of the Windows TIFF codec.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The size of a classic TIFF header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of a TIFF directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The number of bytes per decoded BGRA pixel.</summary>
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

    /// <summary>The samples-per-pixel tag.</summary>
    private const ushort SamplesTag = 277;

    /// <summary>The strip offsets tag.</summary>
    private const ushort StripOffsetsTag = 273;

    /// <summary>The horizontal resolution tag.</summary>
    private const ushort ResolutionXTag = 282;

    /// <summary>The vertical resolution tag.</summary>
    private const ushort ResolutionYTag = 283;

    /// <summary>The resolution unit tag.</summary>
    private const ushort ResolutionUnitTag = 296;

    /// <summary>The resolution unit for inches.</summary>
    private const uint InchUnit = 2;

    /// <summary>The resolution unit for centimetres.</summary>
    private const uint CentimetreUnit = 3;

    /// <summary>The number of centimetres in an inch.</summary>
    private const double CentimetresPerInch = 2.54;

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
    /// <param name="options">The requested pixel-format preservation policy.</param>
    /// <returns>The frames in directory order.</returns>
    internal static BitmapSource[] DecodeFrames(ReadOnlySpan<byte> data, BitmapCreateOptions options = default)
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
            var frame = DecodeFrame(data, directory, bigEndian, ref pixels, options);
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

        var entries = new Dictionary<ushort, Entry>(count);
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

    /// <summary>Validates one image directory and decodes its strips or tiles.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="totalPixels">The aggregate decoded pixel count.</param>
    /// <param name="options">The requested pixel-format preservation policy.</param>
    /// <returns>The frame snapshot.</returns>
    private static BitmapSource DecodeFrame(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian, ref long totalPixels, BitmapCreateOptions options)
    {
        uint width = Scalar(data, directory, WidthTag, bigEndian, 0);
        uint height = Scalar(data, directory, HeightTag, bigEndian, 0);
        uint samples = Scalar(data, directory, SamplesTag, bigEndian, 1);
        if (width == 0 || height == 0 || width > MaximumDimension || height > MaximumDimension ||
            (totalPixels += (long)width * height) > MaximumPixels)
        {
            throw new FormatException(InvalidData);
        }

        var layout = ReadLayout(data, directory, bigEndian, (int)width, (int)height, samples);
        var palette = SelectFrameFormat(layout);
        byte[] pixels = DecodePixels(data, layout);
        if (layout.Format == PixelFormats.Bgr32 && (options & BitmapCreateOptions.PreservePixelFormat) != 0)
        {
            for (int index = 0, target = 0; index < pixels.Length; index += BytesPerPixel, target += RgbSamples)
            {
                pixels.AsSpan(index, RgbSamples).CopyTo(pixels.AsSpan(target));
            }

            layout.Format = PixelFormats.Bgr24;
            layout.Stride = layout.Width * RgbSamples;
        }

        uint unit = Scalar(data, directory, ResolutionUnitTag, bigEndian, InchUnit);
        double dpiX = Resolution(data, directory, ResolutionXTag, bigEndian, unit);
        double dpiY = Resolution(data, directory, ResolutionYTag, bigEndian, unit);
        return BitmapSource.Create((int)width, (int)height, dpiX, dpiY, layout.Format, palette, pixels, layout.Stride);
    }

    /// <summary>Selects the native storage of byte and indexed frames.</summary>
    /// <param name="layout">The validated frame layout.</param>
    /// <returns>The remapped palette for indexed storage.</returns>
    private static BitmapPalette? SelectFrameFormat(TiffLayout layout)
    {
        if (layout.Palette is { } colors)
        {
            return OrderPalette(colors);
        }

        if (layout.Kind is PixelKind.Bgra or PixelKind.Jpeg)
        {
            if (layout.Samples == 1 && layout.Photometric <= BlackIsZero)
            {
                layout.Format = PixelFormats.Gray8;
                layout.Stride = layout.Width;
            }
            else if (layout.Samples == RgbSamples)
            {
                layout.Format = PixelFormats.Bgr32;
            }
        }

        return null;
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

        if (entry.Type is not (ShortType or LongType))
        {
            throw new NotSupportedException(UnsupportedData);
        }

        if (entry.Count != 1)
        {
            throw new FormatException(InvalidData);
        }

        return entry.Type == ShortType ? ReadUInt16(data, entry.ValueOffset, bigEndian) : ReadUInt32(data, entry.ValueOffset, bigEndian);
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
}
