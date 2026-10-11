// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads and writes rows of each pixel format.</summary>
internal static partial class PixelRowCodec
{
    /// <summary>Creates the writer table.</summary>
    /// <returns>The writers indexed by format identifier.</returns>
    private static RowWriter?[] CreateWriters()
    {
        var writers = new RowWriter?[FormatCount];
        writers[(int)PixelFormatId.Gray8] = WriteGrayBytes;
        writers[(int)PixelFormatId.Gray16] = WriteGray16;
        writers[(int)PixelFormatId.Gray32Float] = WriteGray32Float;
        writers[(int)PixelFormatId.Bgr555] = static (rgba, row) => WritePacked16(rgba, row, false);
        writers[(int)PixelFormatId.Bgr565] = static (rgba, row) => WritePacked16(rgba, row, true);
        writers[(int)PixelFormatId.Bgr101010] = WriteBgr101010;
        writers[(int)PixelFormatId.Bgr24] = static (rgba, row) => WriteBytes(rgba, row, ThreeByteSize, (false, false));
        writers[(int)PixelFormatId.Rgb24] = static (rgba, row) => WriteBytes(rgba, row, ThreeByteSize, (true, false));
        writers[(int)PixelFormatId.Bgr32] = static (rgba, row) => WriteBytes(rgba, row, FourByteSize, (false, false));
        writers[(int)PixelFormatId.Bgra32] = static (rgba, row) => WriteBytes(rgba, row, FourByteSize, (false, true));
        writers[(int)PixelFormatId.Pbgra32] = WritePremultipliedBytes;
        writers[(int)PixelFormatId.Rgb48] = static (rgba, row) => WriteWords(rgba, row, SixByteSize, false);
        writers[(int)PixelFormatId.Rgba64] = static (rgba, row) => WriteWords(rgba, row, EightByteSize, false);
        writers[(int)PixelFormatId.Prgba64] = static (rgba, row) => WriteWords(rgba, row, EightByteSize, true);
        writers[(int)PixelFormatId.Rgb128Float] = static (rgba, row) => WriteFloats(rgba, row, false, false);
        writers[(int)PixelFormatId.Rgba128Float] = static (rgba, row) => WriteFloats(rgba, row, true, false);
        writers[(int)PixelFormatId.Prgba128Float] = static (rgba, row) => WriteFloats(rgba, row, true, true);
        writers[(int)PixelFormatId.Cmyk32] = WriteCmyk;
        return writers;
    }

    /// <summary>Computes the encoded gray level of one encoded RGB pixel by way of linear luminance.</summary>
    /// <param name="rgba">The lanes.</param>
    /// <param name="x">The pixel index.</param>
    /// <returns>The encoded gray level.</returns>
    private static float EncodedGray(ReadOnlySpan<float> rgba, int x)
    {
        int index = x * Lanes;
        return Encode(Luminance(Decode(rgba[index]), Decode(rgba[index + SecondOffset]), Decode(rgba[index + ThirdOffset])));
    }

    /// <summary>Writes eight-bit gray.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    private static void WriteGrayBytes(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            row[x] = (byte)Quantize(EncodedGray(rgba, x), ByteMax);
        }
    }

    /// <summary>Writes 16-bit gray.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    private static void WriteGray16(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            WriteWord(row, x * WordSize, EncodedGray(rgba, x));
        }
    }

    /// <summary>Writes linear float gray.</summary>
    /// <param name="rgba">The source lanes, linear.</param>
    /// <param name="row">The destination row.</param>
    private static void WriteGray32Float(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            BinaryPrimitives.WriteSingleLittleEndian(row[(x * FloatSize)..], Luminance(rgba[index], rgba[index + SecondOffset], rgba[index + ThirdOffset]));
        }
    }

    /// <summary>Writes 15-bit or 16-bit packed colour.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    /// <param name="greenSixBits">Whether green has six bits.</param>
    private static void WritePacked16(ReadOnlySpan<float> rgba, Span<byte> row, bool greenSixBits)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            int red = Quantize(rgba[index], FiveBitMax);
            int green = Quantize(rgba[index + SecondOffset], greenSixBits ? SixBitMax : FiveBitMax);
            int blue = Quantize(rgba[index + ThirdOffset], FiveBitMax);
            int value = blue | (green << PackedGreenShift) | (red << (greenSixBits ? Red565Shift : Red555Shift));
            BinaryPrimitives.WriteUInt16LittleEndian(row[(x * WordSize)..], (ushort)value);
        }
    }

    /// <summary>Writes 30-bit packed colour.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    private static void WriteBgr101010(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            uint value = (uint)Quantize(rgba[index + ThirdOffset], TenBitMax) | ((uint)Quantize(rgba[index + SecondOffset], TenBitMax) << Green101010Shift) |
                ((uint)Quantize(rgba[index], TenBitMax) << Red101010Shift);
            BinaryPrimitives.WriteUInt32LittleEndian(row[(x * FourByteSize)..], value);
        }
    }

    /// <summary>Writes straight-alpha byte pixels.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    /// <param name="size">The pixel size in bytes.</param>
    /// <param name="layout">Whether the pixel stores red first, and whether the fourth byte is alpha.</param>
    private static void WriteBytes(ReadOnlySpan<float> rgba, Span<byte> row, int size, (bool RedFirst, bool HasAlpha) layout)
    {
        int count = rgba.Length / Lanes;
        int red = layout.RedFirst ? 0 : ThirdOffset;
        int blue = layout.RedFirst ? ThirdOffset : 0;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            Span<byte> pixel = row.Slice(x * size, size);
            pixel[red] = (byte)Quantize(rgba[index], ByteMax);
            pixel[SecondOffset] = (byte)Quantize(rgba[index + SecondOffset], ByteMax);
            pixel[blue] = (byte)Quantize(rgba[index + ThirdOffset], ByteMax);
            if (size == FourByteSize)
            {
                pixel[FourthOffset] = layout.HasAlpha ? (byte)Quantize(rgba[index + FourthOffset], ByteMax) : byte.MaxValue;
            }
        }
    }

    /// <summary>Writes premultiplied BGRA bytes.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    private static void WritePremultipliedBytes(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            Span<byte> pixel = row.Slice(x * FourByteSize, FourByteSize);
            float alpha = Clamp01(rgba[index + FourthOffset]);
            pixel[0] = (byte)Quantize(rgba[index + ThirdOffset] * alpha, ByteMax);
            pixel[SecondOffset] = (byte)Quantize(rgba[index + SecondOffset] * alpha, ByteMax);
            pixel[ThirdOffset] = (byte)Quantize(rgba[index] * alpha, ByteMax);
            pixel[FourthOffset] = (byte)Quantize(alpha, ByteMax);
        }
    }

    /// <summary>Writes 16-bit RGB or RGBA samples.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    /// <param name="size">The pixel size in bytes.</param>
    /// <param name="premultiplied">Whether colour is premultiplied by alpha.</param>
    private static void WriteWords(ReadOnlySpan<float> rgba, Span<byte> row, int size, bool premultiplied)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            Span<byte> pixel = row.Slice(x * size, size);
            float alpha = premultiplied ? Clamp01(rgba[index + FourthOffset]) : 1F;
            WriteWord(pixel, 0, rgba[index] * alpha);
            WriteWord(pixel, WordSize, rgba[index + SecondOffset] * alpha);
            WriteWord(pixel, WordSize * ThirdOffset, rgba[index + ThirdOffset] * alpha);
            if (size == EightByteSize)
            {
                WriteWord(pixel, SixByteSize, rgba[index + FourthOffset]);
            }
        }
    }

    /// <summary>Writes 128-bit float RGB or RGBA samples.</summary>
    /// <param name="rgba">The source lanes, linear.</param>
    /// <param name="row">The destination row.</param>
    /// <param name="hasAlpha">Whether the fourth float is alpha.</param>
    /// <param name="premultiplied">Whether colour is premultiplied by alpha.</param>
    private static void WriteFloats(ReadOnlySpan<float> rgba, Span<byte> row, bool hasAlpha, bool premultiplied)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            Span<byte> pixel = row.Slice(x * SixteenByteSize, SixteenByteSize);
            float alpha = hasAlpha ? Clamp01(rgba[index + FourthOffset]) : 1F;
            float scale = premultiplied ? alpha : 1F;
            BinaryPrimitives.WriteSingleLittleEndian(pixel, rgba[index] * scale);
            BinaryPrimitives.WriteSingleLittleEndian(pixel[FloatSize..], rgba[index + SecondOffset] * scale);
            BinaryPrimitives.WriteSingleLittleEndian(pixel[(FloatSize * ThirdOffset)..], rgba[index + ThirdOffset] * scale);
            BinaryPrimitives.WriteSingleLittleEndian(pixel[(FloatSize * FourthOffset)..], alpha);
        }
    }

    /// <summary>Writes CMYK bytes with the naive conversion from RGB.</summary>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The destination row.</param>
    private static void WriteCmyk(ReadOnlySpan<float> rgba, Span<byte> row)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = x * Lanes;
            Span<byte> pixel = row.Slice(x * FourByteSize, FourByteSize);
            float red = Clamp01(rgba[index]);
            float green = Clamp01(rgba[index + SecondOffset]);
            float blue = Clamp01(rgba[index + ThirdOffset]);
            float white = MathF.Max(red, MathF.Max(green, blue));
            float scale = white > 0F ? 1F / white : 0F;
            pixel[0] = (byte)Quantize(white > 0F ? 1F - (red * scale) : 0F, ByteMax);
            pixel[SecondOffset] = (byte)Quantize(white > 0F ? 1F - (green * scale) : 0F, ByteMax);
            pixel[ThirdOffset] = (byte)Quantize(white > 0F ? 1F - (blue * scale) : 0F, ByteMax);
            pixel[FourthOffset] = (byte)Quantize(1F - white, ByteMax);
        }
    }
}
