// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes bilevel rows with the CCITT modified Huffman, T.4 one-dimensional and T.6 codings of TIFF.</summary>
/// <remarks>The rows hold one bit per pixel, most significant bit first, with 1 for black, as TIFF stores them with the WhiteIsZero interpretation.</remarks>
internal static class TiffCcittEncoder
{
    /// <summary>The TIFF compression value of CCITT modified Huffman run-length encoding.</summary>
    internal const int ModifiedHuffman = 2;

    /// <summary>The TIFF compression value of CCITT T.4 (Group 3) encoding.</summary>
    internal const int Group3 = 3;

    /// <summary>The TIFF compression value of CCITT T.6 (Group 4) encoding.</summary>
    internal const int Group4 = 4;

    /// <summary>The size of the output buffer.</summary>
    private const int BufferSize = 1024;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The index of the last bit in a byte.</summary>
    private const int LastBit = 7;

    /// <summary>The largest offset of a1 from b1 that vertical mode codes.</summary>
    private const int VerticalReach = 3;

    /// <summary>Encodes rows as one strip.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="stride">The bytes of one row.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The number of rows.</param>
    /// <param name="compression">The TIFF compression value: 2, 3 or 4.</param>
    /// <param name="output">The destination.</param>
    internal static void Encode(ReadOnlySpan<byte> rows, int stride, int width, int height, int compression, Stream output)
    {
        Span<byte> buffer = stackalloc byte[BufferSize];
        TiffBitWriter writer = new(output, buffer);
        var white = compression == Group4 ? ArrayPool<byte>.Shared.Rent(stride) : null;
        try
        {
            ReadOnlySpan<byte> reference = white is null ? default : white.AsSpan(0, stride);
            if (white is not null)
            {
                white.AsSpan(0, stride).Clear();
            }

            for (var y = 0; y < height; y++)
            {
                var row = rows.Slice(y * stride, stride);
                if (compression == ModifiedHuffman)
                {
                    EncodeOneDimensional(ref writer, row, width);
                    writer.AlignToByte();
                }
                else if (compression == Group3)
                {
                    writer.Write(TiffCcittCodes.EndOfLine, TiffCcittCodes.EndOfLineBits);
                    EncodeOneDimensional(ref writer, row, width);
                }
                else
                {
                    EncodeTwoDimensional(ref writer, row, reference, width);
                    reference = row;
                }
            }

            if (compression == Group4)
            {
                writer.Write(TiffCcittCodes.EndOfLine, TiffCcittCodes.EndOfLineBits);
                writer.Write(TiffCcittCodes.EndOfLine, TiffCcittCodes.EndOfLineBits);
            }

            writer.Flush();
        }
        finally
        {
            if (white is not null)
            {
                ArrayPool<byte>.Shared.Return(white);
            }
        }
    }

    /// <summary>Codes a row as alternating white and black runs, starting with white.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="row">The row.</param>
    /// <param name="width">The width in pixels.</param>
    private static void EncodeOneDimensional(ref TiffBitWriter writer, ReadOnlySpan<byte> row, int width)
    {
        var position = 0;
        var color = 0;
        while (true)
        {
            var end = NextChange(row, position, width, color);
            PutRun(ref writer, end - position, color == 0);
            position = end;
            if (position >= width)
            {
                return;
            }

            color ^= 1;
        }
    }

    /// <summary>Codes a row against the reference row with the pass, vertical and horizontal modes.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="row">The coding row.</param>
    /// <param name="reference">The reference row.</param>
    /// <param name="width">The width in pixels.</param>
    private static void EncodeTwoDimensional(ref TiffBitWriter writer, ReadOnlySpan<byte> row, ReadOnlySpan<byte> reference, int width)
    {
        var a0 = 0;
        var a1 = Pixel(row, 0) != 0 ? 0 : NextChange(row, 0, width, 0);
        var b1 = Pixel(reference, 0) != 0 ? 0 : NextChange(reference, 0, width, 0);
        while (true)
        {
            var b2 = b1 < width ? NextChange(reference, b1, width, Pixel(reference, b1)) : width;
            if (b2 < a1)
            {
                writer.Write(TiffCcittCodes.PassCode, TiffCcittCodes.PassBits);
                a0 = b2;
            }
            else if (a1 - b1 is >= -VerticalReach and <= VerticalReach)
            {
                var index = a1 - b1 + VerticalReach;
                writer.Write(TiffCcittCodes.VerticalCodes[index], TiffCcittCodes.VerticalBits[index]);
                a0 = a1;
            }
            else
            {
                a0 = EncodeHorizontal(ref writer, row, width, a0, a1);
            }

            if (a0 >= width)
            {
                return;
            }

            var color = Pixel(row, a0);
            a1 = NextChange(row, a0, width, color);
            b1 = NextChange(reference, a0, width, color ^ 1);
            b1 = NextChange(reference, b1, width, color);
        }
    }

    /// <summary>Writes a horizontal-mode code with the runs from a0 to a1 and from a1 to a2.</summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="row">The packed row.</param>
    /// <param name="width">The row width in pixels.</param>
    /// <param name="a0">The starting changing element.</param>
    /// <param name="a1">The next changing element.</param>
    /// <returns>The changing element after a1, which becomes the new a0.</returns>
    private static int EncodeHorizontal(ref TiffBitWriter writer, ReadOnlySpan<byte> row, int width, int a0, int a1)
    {
        var a2 = a1 < width ? NextChange(row, a1, width, Pixel(row, a1)) : width;
        var white = a0 + a1 == 0 || Pixel(row, a0) == 0;
        writer.Write(TiffCcittCodes.HorizontalCode, TiffCcittCodes.HorizontalBits);
        PutRun(ref writer, a1 - a0, white);
        PutRun(ref writer, a2 - a1, !white);
        return a2;
    }

    /// <summary>Writes the make-up and terminating codes of a run.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="length">The run length.</param>
    /// <param name="white">Whether the run is white.</param>
    private static void PutRun(ref TiffBitWriter writer, int length, bool white)
    {
        var codes = white ? TiffCcittCodes.WhiteCodes : TiffCcittCodes.BlackCodes;
        var bits = white ? TiffCcittCodes.WhiteBits : TiffCcittCodes.BlackBits;
        while (length >= TiffCcittCodes.LongestMakeUp + TiffCcittCodes.MakeUpStep)
        {
            writer.Write(codes[TiffCcittCodes.RunCodeCount - 1], bits[TiffCcittCodes.RunCodeCount - 1]);
            length -= TiffCcittCodes.LongestMakeUp;
        }

        if (length >= TiffCcittCodes.MakeUpStep)
        {
            var steps = length / TiffCcittCodes.MakeUpStep;
            var index = TiffCcittCodes.TerminatingCount - 1 + steps;
            writer.Write(codes[index], bits[index]);
            length -= steps * TiffCcittCodes.MakeUpStep;
        }

        writer.Write(codes[length], bits[length]);
    }

    /// <summary>Reads one pixel.</summary>
    /// <param name="row">The row.</param>
    /// <param name="x">The pixel index.</param>
    /// <returns>1 for black, 0 for white.</returns>
    private static int Pixel(ReadOnlySpan<byte> row, int x) => (row[x / BitsPerByte] >> (LastBit - (x & LastBit))) & 1;

    /// <summary>Finds the first pixel at or after a position whose colour differs from a colour.</summary>
    /// <param name="row">The row.</param>
    /// <param name="start">The first pixel to test.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="color">The colour of the run: 1 for black, 0 for white.</param>
    /// <returns>The index of the change, or the width when the run reaches the end of the row.</returns>
    private static int NextChange(ReadOnlySpan<byte> row, int start, int width, int color)
    {
        var uniform = color == 0 ? (byte)0 : byte.MaxValue;
        var x = start;
        while (x < width)
        {
            if ((x & LastBit) == 0 && row[x / BitsPerByte] == uniform)
            {
                x += BitsPerByte;
                continue;
            }

            if (Pixel(row, x) != color)
            {
                return x;
            }

            x++;
        }

        return width;
    }
}
