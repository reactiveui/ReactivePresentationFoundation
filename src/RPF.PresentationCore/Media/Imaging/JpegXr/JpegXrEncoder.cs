// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strenc.c, jxrgluelib/JXRGlueJxr.c and jxrencoderdecoder/JxrEncApp.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes pixels into a JPEG XR file, as the jxrlib reference encoder does.</summary>
internal static partial class JpegXrEncoder
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number 4.</summary>
    private const int Number4 = 4;

    /// <summary>The number of lines and columns of a macroblock.</summary>
    private const int MacroblockSize = 16;

    /// <summary>The largest number of tiles in each direction.</summary>
    private const int MaximumTiles = 4096;

    /// <summary>The largest number of macroblocks of a tile.</summary>
    private const int MaximumTileMacroblocks = 65_535;

    /// <summary>The largest number of macroblocks of an image side with the abbreviated header.</summary>
    private const int AbbreviatedLimit = 255;

    /// <summary>The bits of the tile count fields.</summary>
    private const int TileCountBits = 12;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The bits of a 16-bit word.</summary>
    private const int WordBits = 16;

    /// <summary>The bits of a 32-bit word.</summary>
    private const int LongBits = 32;

    /// <summary>The bits of the version, color format and sample format fields.</summary>
    private const int NibbleBits = 4;

    /// <summary>The bits of the orientation field.</summary>
    private const int OrientationBits = 3;

    /// <summary>The codec version and the soft-tile subversion.</summary>
    private const int Version = 1;

    /// <summary>The offset of the first IFD.</summary>
    private const int IfdOffset = 0x20;

    /// <summary>The offset of the pixel format GUID.</summary>
    private const int GuidOffset = 8;

    /// <summary>The size of an IFD entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The number of IFD entries without planar alpha.</summary>
    private const int Entries = 8;

    /// <summary>The number of IFD entries with planar alpha.</summary>
    private const int AlphaEntries = 10;

    /// <summary>The TIFF byte type.</summary>
    private const int ByteType = 1;

    /// <summary>The TIFF long type.</summary>
    private const int LongType = 4;

    /// <summary>The TIFF float type.</summary>
    private const int FloatType = 11;

    /// <summary>The highest quality of the quality tables.</summary>
    private const float HighQuality = 0.8F;

    /// <summary>The stretch of the 8-bit quality above <see cref="HighQuality"/>.</summary>
    private const float HighQualityStretch = 1.5F;

    /// <summary>The number of quantizer indices of a quality table row.</summary>
    private const int QualityColumns = 6;

    /// <summary>The quantizer index of the black-and-white quality mapping at zero quality.</summary>
    private const float BlackWhiteBase = 8;

    /// <summary>The slope of the black-and-white quality mapping.</summary>
    private const float BlackWhiteSlope = 5;

    /// <summary>The number of quality steps between two rows of the quality tables.</summary>
    private const float QualitySteps = 10F;

    /// <summary>The rounding offset of a quantizer index.</summary>
    private const float RoundingOffset = 0.5F;

    /// <summary>The quality table of subsampled chroma.</summary>
    private static readonly byte[] Quality420 =
    [
        66, 65, 70, 72, 72, 77, 59, 58, 63, 64, 63, 68, 52, 51, 57, 56, 56, 61, 48, 48, 54, 51, 50, 55,
        43, 44, 48, 46, 46, 49, 37, 37, 42, 38, 38, 43, 26, 28, 31, 27, 28, 31, 16, 17, 22, 16, 17, 21,
        10, 11, 13, 10, 10, 13, 5, 5, 6, 5, 5, 6, 2, 2, 3, 2, 2, 2,
    ];

    /// <summary>The quality table of 8-bit samples.</summary>
    private static readonly byte[] Quality8 =
    [
        67, 79, 86, 72, 90, 98, 59, 74, 80, 64, 83, 89, 53, 68, 75, 57, 76, 83, 49, 64, 71, 53, 70, 77,
        45, 60, 67, 48, 67, 74, 40, 56, 62, 42, 59, 66, 33, 49, 55, 35, 51, 58, 27, 44, 49, 28, 45, 50,
        20, 36, 42, 20, 38, 44, 13, 27, 34, 13, 28, 34, 7, 17, 21, 8, 17, 21, 2, 5, 6, 2, 5, 6,
    ];

    /// <summary>The quality table of 16-bit samples.</summary>
    private static readonly byte[] Quality16 =
    [
        197, 203, 210, 202, 207, 213, 174, 188, 193, 180, 189, 196, 152, 167, 173, 156, 169, 174,
        135, 152, 157, 137, 153, 158, 119, 137, 141, 119, 138, 142, 102, 120, 125, 100, 120, 124,
        82, 98, 104, 79, 98, 103, 60, 76, 81, 58, 76, 81, 39, 52, 58, 36, 52, 58, 16, 27, 33, 14, 27, 33,
        5, 8, 9, 4, 7, 8,
    ];

    /// <summary>The quality table of half float samples.</summary>
    private static readonly byte[] Quality16Float =
    [
        148, 177, 171, 165, 187, 191, 133, 155, 153, 147, 172, 181, 114, 133, 138, 130, 157, 167,
        97, 118, 120, 109, 137, 144, 76, 98, 103, 85, 115, 121, 63, 86, 91, 62, 96, 99,
        46, 68, 71, 43, 73, 75, 29, 48, 52, 27, 48, 51, 16, 30, 35, 14, 29, 34, 8, 14, 17, 7, 13, 17,
        3, 5, 7, 3, 5, 6,
    ];

    /// <summary>The quality table of float samples.</summary>
    private static readonly byte[] Quality32Float =
    [
        194, 206, 209, 204, 211, 217, 175, 187, 196, 186, 193, 205, 157, 170, 177, 167, 180, 190,
        133, 152, 156, 144, 163, 168, 116, 138, 142, 117, 143, 148, 98, 120, 123, 96, 123, 126,
        80, 99, 102, 78, 99, 102, 65, 79, 84, 63, 79, 84, 48, 61, 67, 45, 60, 66, 27, 41, 46, 24, 40, 45,
        3, 22, 24, 2, 21, 22,
    ];

    /// <summary>Gets the signature of a codestream.</summary>
    private static ReadOnlySpan<byte> Signature => "WMPHOTO\0"u8;

    /// <summary>Encodes pixels into a JPEG XR file.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="stride">The stride in bytes.</param>
    /// <param name="size">The width and height.</param>
    /// <param name="formatIndex">The last byte of the WIC pixel format GUID.</param>
    /// <param name="options">The encoder options.</param>
    /// <returns>The file.</returns>
    internal static byte[] Encode(ReadOnlySpan<byte> pixels, int stride, (int Width, int Height) size, int formatIndex, JpegXrEncoderOptions options)
    {
        var format = JpegXrPixelFormats.Get(formatIndex);
        var plan = JpegXrEncoderPlan.Create(format, size, options);
        using var image = new JpegXrBitWriter();
        using var alphaImage = new JpegXrBitWriter();
        EncodeCodestreams(pixels, stride, plan, image, alphaImage);
        return WriteContainer(plan, options, image.Written, alphaImage.Written);
    }

    /// <summary>Returns the first macroblock of each tile of uniform tiling.</summary>
    /// <param name="count">The requested number of tiles.</param>
    /// <param name="macroblocks">The number of macroblocks.</param>
    /// <returns>The tile starts.</returns>
    internal static int[] UniformTiles(int count, int macroblocks)
    {
        if (count > macroblocks)
        {
            count = 1;
        }

        count = Math.Clamp(count, 1, MaximumTiles);
        while (((macroblocks + count - 1) / count) > MaximumTileMacroblocks)
        {
            count++;
        }

        var starts = new int[count];
        var remaining = macroblocks;
        for (var i = count; i > 1; i--)
        {
            var tile = (remaining + i - 1) / i;
            remaining -= tile;
            starts[count - i + 1] = starts[count - i] + tile;
        }

        return starts;
    }

    /// <summary>Returns the quantizer indices of the image quality mapping.</summary>
    /// <param name="quality">The image quality.</param>
    /// <param name="format">The source format.</param>
    /// <param name="subsampled">Whether the chroma is subsampled.</param>
    /// <param name="indices">The Y, U and V DC indices and the Y, U and V highpass indices.</param>
    internal static void QualityIndices(float quality, JpegXrNativeFormat format, bool subsampled, Span<int> indices)
    {
        var q = quality;
        if (q > HighQuality && format.BitDepth == JpegXrBitDepth.Bits8 && !subsampled)
        {
            q = HighQuality + ((q - HighQuality) * HighQualityStretch);
        }

        var scaled = QualitySteps * q;
        var row = (int)scaled;
        var fraction = scaled - row;
        var table = subsampled ? Quality420 : format.BitDepth switch
        {
            JpegXrBitDepth.Bits8 => Quality8,
            JpegXrBitDepth.Bits16 => Quality16,
            JpegXrBitDepth.Bits16Float => Quality16Float,
            _ => Quality32Float,
        };
        var start = row * QualityColumns;
        for (var k = 0; k < QualityColumns; k++)
        {
            indices[k] = (byte)(RoundingOffset + (table[start + k] * (1F - fraction)) + (table[start + QualityColumns + k] * fraction));
        }
    }

    /// <summary>Returns the black-and-white quantizer index of the image quality mapping.</summary>
    /// <param name="quality">The image quality.</param>
    /// <returns>The index.</returns>
    internal static int BlackWhiteIndex(float quality) => (byte)(BlackWhiteBase - (BlackWhiteSlope * quality) + RoundingOffset);

    /// <summary>Encodes the image codestream and the planar alpha codestream.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="stride">The stride in bytes.</param>
    /// <param name="plan">The codestream parameters.</param>
    /// <param name="image">The image codestream.</param>
    /// <param name="alphaImage">The planar alpha codestream.</param>
    private static void EncodeCodestreams(ReadOnlySpan<byte> pixels, int stride, JpegXrEncoderPlan plan, JpegXrBitWriter image, JpegXrBitWriter alphaImage)
    {
        var main = plan.Main;
        using var streams = new JpegXrEncoderStreams(plan.Frequency, main.BandCount, main.TileColumnStarts.Length, main.TileRowStarts.Length);
        using var mainPlane = new JpegXrEncoderPlane(main, streams, false, !plan.InterleavedAlpha);
        JpegXrEncoderStreams? alphaStreams = null;
        JpegXrEncoderPlane? alphaPlane = null;
        try
        {
            WriteImageHeader(streams.Header, plan, plan.Format.ColorFormat, plan.InterleavedAlpha, streams.HasIndexTable);
            mainPlane.WriteHeader(streams.Header, plan.Format.BitDepth);
            if (plan.Alpha is { } alpha)
            {
                if (plan.InterleavedAlpha)
                {
                    alphaPlane = new(alpha, streams, true, true);
                    alphaPlane.WriteHeader(streams.Header, plan.Format.BitDepth);
                }
                else
                {
                    alphaStreams = new(plan.Frequency, alpha.BandCount, alpha.TileColumnStarts.Length, alpha.TileRowStarts.Length);
                    alphaPlane = new(alpha, alphaStreams, false, true);
                    WriteImageHeader(alphaStreams.Header, plan, JpegXrColorFormat.YOnly, false, alphaStreams.HasIndexTable);
                    alphaPlane.WriteHeader(alphaStreams.Header, plan.Format.BitDepth);
                    alphaStreams.WriteProfileBlock();
                }
            }

            streams.WriteProfileBlock();
            RunPlanes(pixels, stride, plan, mainPlane, alphaPlane);
            streams.Finish(image);
            alphaStreams?.Finish(alphaImage);
        }
        finally
        {
            alphaPlane?.Dispose();
            alphaStreams?.Dispose();
        }
    }

    /// <summary>Feeds every macroblock row through the planes.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="stride">The stride in bytes.</param>
    /// <param name="plan">The codestream parameters.</param>
    /// <param name="main">The main plane.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    private static void RunPlanes(ReadOnlySpan<byte> pixels, int stride, JpegXrEncoderPlan plan, JpegXrEncoderPlane main, JpegXrEncoderPlane? alpha)
    {
        var settings = main.Settings;
        var width = settings.MacroblockWidth;
        var height = settings.MacroblockHeight;
        using var input = new JpegXrEncoderInput(plan.Format, settings.ColorFormat, plan.Size, (settings.Scaled, alpha?.Settings.Scaled ?? false));
        for (var row = 0; row <= height; row++)
        {
            if (row < height)
            {
                input.ReadRow(pixels, stride, row, main, alpha);
            }

            for (var column = 0; column <= width; column++)
            {
                main.Step(column, row);
                alpha?.Step(column, row);
            }

            main.EndRow(row);
            alpha?.EndRow(row);
        }
    }

    /// <summary>Writes the image header of a codestream.</summary>
    /// <param name="header">The header stream.</param>
    /// <param name="plan">The codestream parameters.</param>
    /// <param name="sourceFormat">The source color format of the codestream.</param>
    /// <param name="alpha">Whether the codestream interleaves an alpha plane.</param>
    /// <param name="indexTable">Whether the codestream has an index table.</param>
    private static void WriteImageHeader(JpegXrBitWriter header, JpegXrEncoderPlan plan, JpegXrColorFormat sourceFormat, bool alpha, bool indexTable)
    {
        var settings = plan.Main;
        var columns = settings.TileColumnStarts;
        var rows = settings.TileRowStarts;
        var tiling = columns.Length > 1 || rows.Length > 1;
        var abbreviated = settings.MacroblockWidth <= AbbreviatedLimit && settings.MacroblockHeight <= AbbreviatedLimit;
        header.WriteBytes(Signature);
        header.Write(Version, NibbleBits);
        header.Write(Version, NibbleBits);
        header.WriteBit(tiling);
        header.WriteBit(plan.Frequency);
        header.Write(plan.Orientation, OrientationBits);
        header.WriteBit(indexTable);
        header.Write((int)settings.Overlap, Number2);
        header.WriteBit(abbreviated);
        header.WriteBit(true);
        header.Write(0, NibbleBits + 1);
        header.WriteBit(alpha);
        header.Write((int)sourceFormat, NibbleBits);
        header.Write((int)plan.Format.BitDepth, NibbleBits);
        var sizeBits = abbreviated ? WordBits : LongBits;
        header.Write(plan.Size.Width - 1, sizeBits);
        header.Write(plan.Size.Height - 1, sizeBits);
        if (tiling)
        {
            header.Write(columns.Length - 1, TileCountBits);
            header.Write(rows.Length - 1, TileCountBits);
        }

        var tileBits = abbreviated ? ByteBits : WordBits;
        for (var i = 1; i < columns.Length; i++)
        {
            header.Write(columns[i] - columns[i - 1], tileBits);
        }

        for (var i = 1; i < rows.Length; i++)
        {
            header.Write(rows[i] - rows[i - 1], tileBits);
        }

        header.FillToByte();
    }

    /// <summary>Wraps the codestreams in the JPEG XR container.</summary>
    /// <param name="plan">The codestream parameters.</param>
    /// <param name="options">The encoder options.</param>
    /// <param name="image">The image codestream.</param>
    /// <param name="alpha">The planar alpha codestream, empty without one.</param>
    /// <returns>The file.</returns>
    private static byte[] WriteContainer(JpegXrEncoderPlan plan, JpegXrEncoderOptions options, ReadOnlySpan<byte> image, ReadOnlySpan<byte> alpha)
    {
        if (options.Frame is { } frame && (frame.Metadata?.FormatName == "wmphoto" || frame.ColorProfile is not null || frame.Thumbnail is not null))
        {
            return WriteFrameContainer(plan, frame, image, alpha);
        }

        var planar = !alpha.IsEmpty;
        var count = planar ? AlphaEntries : Entries;
        var imageOffset = IfdOffset + sizeof(ushort) + (EntrySize * count) + sizeof(uint);
        var alphaOffset = imageOffset + image.Length;
        alphaOffset += alphaOffset & 1;
        var length = planar ? alphaOffset + alpha.Length : imageOffset + image.Length;
        var file = new byte[length];
        var span = file.AsSpan();
        span[0] = (byte)'I';
        span[1] = (byte)'I';
        BinaryPrimitives.WriteUInt16LittleEndian(span[Number2..], 0x01BC);
        BinaryPrimitives.WriteUInt32LittleEndian(span[Number4..], IfdOffset);
        JpegXrPixelFormats.WriteGuid(plan.Format.FormatIndex, span[GuidOffset..]);
        BinaryPrimitives.WriteUInt16LittleEndian(span[IfdOffset..], (ushort)count);
        var entry = span[(IfdOffset + sizeof(ushort))..];
        WriteEntry(ref entry, 0xBC01, ByteType, WordBits, GuidOffset);
        WriteEntry(ref entry, 0xBC02, LongType, 1, (uint)plan.Orientation);
        WriteEntry(ref entry, 0xBC80, LongType, 1, (uint)plan.Size.Width);
        WriteEntry(ref entry, 0xBC81, LongType, 1, (uint)plan.Size.Height);
        WriteEntry(ref entry, 0xBC82, FloatType, 1, BitConverter.SingleToUInt32Bits((float)options.DpiX));
        WriteEntry(ref entry, 0xBC83, FloatType, 1, BitConverter.SingleToUInt32Bits((float)options.DpiY));
        WriteEntry(ref entry, 0xBCC0, LongType, 1, (uint)imageOffset);
        WriteEntry(ref entry, 0xBCC1, LongType, 1, (uint)image.Length);
        if (planar)
        {
            WriteEntry(ref entry, 0xBCC2, LongType, 1, (uint)alphaOffset);
            WriteEntry(ref entry, 0xBCC3, LongType, 1, (uint)alpha.Length);
            alpha.CopyTo(span[alphaOffset..]);
        }

        image.CopyTo(span[imageOffset..]);
        return file;
    }

    /// <summary>Writes one IFD entry and moves past it.</summary>
    /// <param name="entry">The remaining IFD.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="type">The type.</param>
    /// <param name="count">The count.</param>
    /// <param name="value">The value or offset.</param>
    private static void WriteEntry(ref Span<byte> entry, int tag, int type, int count, uint value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(entry, (ushort)tag);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[sizeof(ushort)..], (ushort)type);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[sizeof(uint)..], (uint)count);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[(Number2 * sizeof(uint))..], value);
        entry = entry[EntrySize..];
    }
}
