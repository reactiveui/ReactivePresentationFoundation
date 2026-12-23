// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;

namespace System.Windows.Media.Imaging;

/// <summary>Writes compressed strips and bilevel images.</summary>
internal static partial class TiffWriter
{
    /// <summary>The compression value of uncompressed data.</summary>
    private const int NoCompression = 1;

    /// <summary>The compression value of TIFF LZW.</summary>
    private const int LzwCompression = 5;

    /// <summary>The compression value of Adobe Deflate.</summary>
    private const int DeflateCompression = 8;

    /// <summary>The photometric interpretation in which a set bit is black.</summary>
    private const ushort PhotometricWhiteIsZero = 0;

    /// <summary>The uncompressed bytes a strip holds at most, unless one row is longer.</summary>
    private const int StripTarget = 8192;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The index of the last bit in a byte.</summary>
    private const int LastBit = 7;

    /// <summary>The size of a LONG value.</summary>
    private const int LongSize = 4;

    /// <summary>The size of a SHORT value.</summary>
    private const int ShortSize = 2;

    /// <summary>Gets the compression value for a bilevel image, which accepts every option.</summary>
    /// <param name="option">The requested option.</param>
    /// <returns>The TIFF compression value.</returns>
    private static int BilevelScheme(TiffCompressOption option) => option switch
    {
        TiffCompressOption.Rle => TiffCcittEncoder.ModifiedHuffman,
        TiffCompressOption.Ccitt3 => TiffCcittEncoder.Group3,
        TiffCompressOption.Ccitt4 => TiffCcittEncoder.Group4,
        TiffCompressOption.Lzw => LzwCompression,
        TiffCompressOption.Zip => DeflateCompression,
        _ => NoCompression,
    };

    /// <summary>Gets the compression value for a colour image, on which the CCITT and run-length options fall back to uncompressed data.</summary>
    /// <param name="option">The requested option.</param>
    /// <returns>The TIFF compression value.</returns>
    private static int ColorScheme(TiffCompressOption option) => option switch
    {
        TiffCompressOption.Lzw => LzwCompression,
        TiffCompressOption.Zip => DeflateCompression,
        _ => NoCompression,
    };

    /// <summary>Writes an image as strips in a compression scheme and returns its structural entries.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="image">The image.</param>
    /// <param name="scheme">The TIFF compression value.</param>
    /// <returns>The entries of the structural tags.</returns>
    private static List<TiffEntry> WriteStrips(BinaryWriter writer, EncoderFrame image, int scheme)
    {
        var bilevel = image.NativePixels is not null && image.NativeFormat == PixelFormats.BlackWhite;
        var colorSamples = image.IsOpaque ? RgbSamples : EncoderFrame.BytesPerPixel;
        var samples = bilevel ? 1 : colorSamples;
        var rowBytes = bilevel ? (image.Width + LastBit) / BitsPerByte : image.Width * samples;
        var rowsPerStrip = RowsPerStrip(rowBytes, image.Height);
        var stripCount = (image.Height + rowsPerStrip - 1) / rowsPerStrip;
        var offsets = new byte[stripCount * LongSize];
        var counts = new byte[stripCount * LongSize];
        writer.Flush();
        var output = writer.BaseStream;
        WriteStripData(output, image, scheme, bilevel ? 0 : samples, rowBytes, offsets, counts);

        var bits = new byte[samples * ShortSize];
        for (var i = 0; i < samples; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bits.AsSpan(i * ShortSize), bilevel ? (ushort)1 : BitsPerSample);
        }

        List<TiffEntry> entries =
        [
            with(capacity: ImageDirectoryCapacity),
            new((ushort)TiffTag.ImageWidth, LongType, 1, (uint)image.Width),
            new((ushort)TiffTag.ImageLength, LongType, 1, (uint)image.Height),
            TiffIfdWriter.StoreValue(output, (ushort)TiffTag.BitsPerSampleTag, ShortType, (uint)samples, bits),
            new((ushort)TiffTag.Compression, ShortType, 1, (uint)scheme),
            new((ushort)TiffTag.Photometric, ShortType, 1, bilevel ? PhotometricWhiteIsZero : PhotometricRgb),
            TiffIfdWriter.StoreValue(output, (ushort)TiffTag.StripOffsets, LongType, (uint)stripCount, offsets),
            new((ushort)TiffTag.SamplesPerPixel, ShortType, 1, (uint)samples),
            new((ushort)TiffTag.RowsPerStrip, LongType, 1, (uint)rowsPerStrip),
            TiffIfdWriter.StoreValue(output, (ushort)TiffTag.StripByteCounts, LongType, (uint)stripCount, counts),
            new((ushort)TiffTag.ResolutionUnit, ShortType, 1, InchUnit),
        ];
        if (samples > RgbSamples)
        {
            entries.Add(new((ushort)TiffTag.ExtraSamples, ShortType, 1, UnassociatedAlpha));
        }

        AddResolutions(writer, image, entries);
        return entries;
    }

    /// <summary>Writes the resolution rationals at a word boundary and adds their entries.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="image">The frame.</param>
    /// <param name="entries">The directory entries.</param>
    private static void AddResolutions(BinaryWriter writer, EncoderFrame image, List<TiffEntry> entries)
    {
        var output = writer.BaseStream;
        if ((output.Position & 1) != 0)
        {
            output.WriteByte(0);
        }

        var horizontalResolution = (int)output.Position;
        WriteResolution(writer, image.DpiX);
        var verticalResolution = (int)output.Position;
        WriteResolution(writer, image.DpiY);
        entries.Add(new((ushort)TiffTag.XResolution, RationalType, 1, (uint)horizontalResolution));
        entries.Add(new((ushort)TiffTag.YResolution, RationalType, 1, (uint)verticalResolution));
    }

    /// <summary>Chooses the rows per strip so that a strip holds about 8 KiB before compression.</summary>
    /// <param name="rowBytes">The bytes in one row.</param>
    /// <param name="height">The image height.</param>
    /// <returns>The rows in each strip but the last.</returns>
    private static int RowsPerStrip(int rowBytes, int height) => Math.Clamp(StripTarget / Math.Max(rowBytes, 1), 1, Math.Max(height, 1));

    /// <summary>Writes the compressed strips and records their offsets and byte counts.</summary>
    /// <param name="output">The TIFF stream.</param>
    /// <param name="image">The frame.</param>
    /// <param name="scheme">The TIFF compression scheme.</param>
    /// <param name="samples">The colour samples per pixel, or zero for packed bilevel rows.</param>
    /// <param name="rowBytes">The bytes in one row.</param>
    /// <param name="offsets">The strip offsets.</param>
    /// <param name="counts">The strip byte counts.</param>
    private static void WriteStripData(Stream output, EncoderFrame image, int scheme, int samples, int rowBytes, Span<byte> offsets, Span<byte> counts)
    {
        var rowsPerStrip = RowsPerStrip(rowBytes, image.Height);
        var raw = ArrayPool<byte>.Shared.Rent(Math.Max(rowBytes * rowsPerStrip, 1));
        try
        {
            for (var first = 0; first < image.Height; first += rowsPerStrip)
            {
                var strip = first / rowsPerStrip;
                var rows = Math.Min(rowsPerStrip, image.Height - first);
                var data = raw.AsSpan(0, rows * rowBytes);
                if (samples == 0)
                {
                    FillBilevelRows(image, data, first, rows, rowBytes);
                }
                else
                {
                    FillColorRows(image, data, first, samples);
                }

                var start = (int)output.Position;
                Compress(data, image.Width, rows, rowBytes, scheme, output);
                BinaryPrimitives.WriteUInt32LittleEndian(offsets[(strip * LongSize)..], (uint)start);
                BinaryPrimitives.WriteUInt32LittleEndian(counts[(strip * LongSize)..], (uint)(output.Position - start));
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(raw);
        }
    }

    /// <summary>Copies bilevel rows with a set bit for black, as the WhiteIsZero interpretation stores them, and clears the padding bits.</summary>
    /// <param name="image">The image, whose native pixels are BlackWhite with a set bit for white.</param>
    /// <param name="data">The destination rows.</param>
    /// <param name="first">The first row.</param>
    /// <param name="rows">The number of rows.</param>
    /// <param name="rowBytes">The bytes of one destination row.</param>
    private static void FillBilevelRows(EncoderFrame image, Span<byte> data, int first, int rows, int rowBytes)
    {
        var source = image.NativePixels!;
        var padding = (rowBytes * BitsPerByte) - image.Width;
        var lastMask = (byte)(byte.MaxValue << padding);
        for (var y = 0; y < rows; y++)
        {
            var from = source.AsSpan((first + y) * image.NativeStride, rowBytes);
            var to = data.Slice(y * rowBytes, rowBytes);
            for (var i = 0; i < rowBytes; i++)
            {
                to[i] = (byte)~from[i];
            }

            to[rowBytes - 1] &= lastMask;
        }
    }

    /// <summary>Converts BGRA rows to interleaved RGB or RGBA samples.</summary>
    /// <param name="image">The image.</param>
    /// <param name="data">The destination rows.</param>
    /// <param name="first">The first row.</param>
    /// <param name="samples">The samples per pixel.</param>
    private static void FillColorRows(EncoderFrame image, Span<byte> data, int first, int samples)
    {
        var pixels = image.Pixels.AsSpan(first * image.Width * EncoderFrame.BytesPerPixel);
        var count = data.Length / samples;
        for (var i = 0; i < count; i++)
        {
            var source = i * EncoderFrame.BytesPerPixel;
            var target = i * samples;
            data[target] = pixels[source + RedOffset];
            data[target + 1] = pixels[source + GreenOffset];
            data[target + RedOffset] = pixels[source];
            if (samples > RgbSamples)
            {
                data[target + AlphaOffset] = pixels[source + AlphaOffset];
            }
        }
    }

    /// <summary>Writes one strip in a compression scheme.</summary>
    /// <param name="data">The uncompressed rows.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="rows">The number of rows.</param>
    /// <param name="rowBytes">The bytes of one row.</param>
    /// <param name="scheme">The TIFF compression value.</param>
    /// <param name="output">The destination.</param>
    private static void Compress(ReadOnlySpan<byte> data, int width, int rows, int rowBytes, int scheme, Stream output)
    {
        if (scheme is TiffCcittEncoder.ModifiedHuffman or TiffCcittEncoder.Group3 or TiffCcittEncoder.Group4)
        {
            TiffCcittEncoder.Encode(data, rowBytes, width, rows, scheme, output);
        }
        else if (scheme == LzwCompression)
        {
            TiffLzwEncoder.Encode(data, output);
        }
        else if (scheme == DeflateCompression)
        {
            using ZLibStream deflate = new(output, CompressionLevel.Optimal, leaveOpen: true);
            deflate.Write(data);
        }
        else
        {
            output.Write(data);
        }
    }
}
