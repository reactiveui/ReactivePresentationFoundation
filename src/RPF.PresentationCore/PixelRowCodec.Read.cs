// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads and writes rows of each pixel format.</summary>
internal static partial class PixelRowCodec
{
    /// <summary>The offset of the second channel in a pixel of single-byte channels.</summary>
    private const int SecondOffset = 1;

    /// <summary>The offset of the third channel in a pixel of single-byte channels.</summary>
    private const int ThirdOffset = 2;

    /// <summary>The offset of the fourth channel in a pixel of single-byte channels.</summary>
    private const int FourthOffset = 3;

    /// <summary>The byte size of a three-channel byte pixel.</summary>
    private const int ThreeByteSize = 3;

    /// <summary>The byte size of a four-channel byte pixel.</summary>
    private const int FourByteSize = 4;

    /// <summary>The byte size of a three-channel 16-bit pixel.</summary>
    private const int SixByteSize = 6;

    /// <summary>The byte size of a four-channel 16-bit pixel.</summary>
    private const int EightByteSize = 8;

    /// <summary>The byte size of a four-channel float pixel.</summary>
    private const int SixteenByteSize = 16;

    /// <summary>The byte size of a 16-bit sample.</summary>
    private const int WordSize = 2;

    /// <summary>The byte size of a float sample.</summary>
    private const int FloatSize = 4;

    /// <summary>The largest five-bit sample.</summary>
    private const float FiveBitMax = 31F;

    /// <summary>The largest six-bit sample.</summary>
    private const float SixBitMax = 63F;

    /// <summary>The largest ten-bit sample.</summary>
    private const float TenBitMax = 1023F;

    /// <summary>The five-bit sample mask.</summary>
    private const int FiveBitMask = 0x1F;

    /// <summary>The six-bit sample mask.</summary>
    private const int SixBitMask = 0x3F;

    /// <summary>The ten-bit sample mask.</summary>
    private const int TenBitMask = 0x3FF;

    /// <summary>The shift of green in 15-bit and 16-bit packed pixels.</summary>
    private const int PackedGreenShift = 5;

    /// <summary>The shift of red in a 15-bit packed pixel.</summary>
    private const int Red555Shift = 10;

    /// <summary>The shift of red in a 16-bit packed pixel.</summary>
    private const int Red565Shift = 11;

    /// <summary>The shift of green in a 30-bit packed pixel.</summary>
    private const int Green101010Shift = 10;

    /// <summary>The shift of red in a 30-bit packed pixel.</summary>
    private const int Red101010Shift = 20;

    /// <summary>The number of index bits for two-colour formats.</summary>
    private const int OneBit = 1;

    /// <summary>The number of index bits for four-colour formats.</summary>
    private const int TwoBits = 2;

    /// <summary>The number of index bits for sixteen-colour formats.</summary>
    private const int FourBits = 4;

    /// <summary>The ARGB colour used for a palette index outside the palette.</summary>
    private const uint OpaqueBlack = 0xFF000000;

    /// <summary>The shift of alpha in an ARGB palette entry.</summary>
    private const int AlphaShift = 24;

    /// <summary>The shift of red in an ARGB palette entry.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in an ARGB palette entry.</summary>
    private const int GreenShift = 8;

    /// <summary>Creates the reader table.</summary>
    /// <returns>The readers indexed by format identifier.</returns>
    private static RowReader?[] CreateReaders()
    {
        var readers = new RowReader?[FormatCount];
        readers[(int)PixelFormatId.Indexed1] = static (row, rgba, palette) => ReadIndexed(row, rgba, palette, OneBit);
        readers[(int)PixelFormatId.Indexed2] = static (row, rgba, palette) => ReadIndexed(row, rgba, palette, TwoBits);
        readers[(int)PixelFormatId.Indexed4] = static (row, rgba, palette) => ReadIndexed(row, rgba, palette, FourBits);
        readers[(int)PixelFormatId.Indexed8] = static (row, rgba, palette) => ReadIndexed(row, rgba, palette, BitsPerByte);
        readers[(int)PixelFormatId.BlackWhite] = static (row, rgba, _) => ReadPackedGray(row, rgba, OneBit);
        readers[(int)PixelFormatId.Gray2] = static (row, rgba, _) => ReadPackedGray(row, rgba, TwoBits);
        readers[(int)PixelFormatId.Gray4] = static (row, rgba, _) => ReadPackedGray(row, rgba, FourBits);
        readers[(int)PixelFormatId.Gray8] = static (row, rgba, _) => ReadPackedGray(row, rgba, BitsPerByte);
        readers[(int)PixelFormatId.Gray16] = static (row, rgba, _) => ReadGray16(row, rgba);
        readers[(int)PixelFormatId.Gray32Float] = static (row, rgba, _) => ReadGray32Float(row, rgba);
        readers[(int)PixelFormatId.Bgr555] = static (row, rgba, _) => ReadPacked16(row, rgba, false);
        readers[(int)PixelFormatId.Bgr565] = static (row, rgba, _) => ReadPacked16(row, rgba, true);
        readers[(int)PixelFormatId.Bgr101010] = static (row, rgba, _) => ReadBgr101010(row, rgba);
        readers[(int)PixelFormatId.Bgr24] = static (row, rgba, _) => ReadBytes(row, rgba, ThreeByteSize, (false, false));
        readers[(int)PixelFormatId.Rgb24] = static (row, rgba, _) => ReadBytes(row, rgba, ThreeByteSize, (true, false));
        readers[(int)PixelFormatId.Bgr32] = static (row, rgba, _) => ReadBytes(row, rgba, FourByteSize, (false, false));
        readers[(int)PixelFormatId.Bgra32] = static (row, rgba, _) => ReadBytes(row, rgba, FourByteSize, (false, true));
        readers[(int)PixelFormatId.Pbgra32] = static (row, rgba, _) => ReadPremultipliedBytes(row, rgba);
        readers[(int)PixelFormatId.Rgb48] = static (row, rgba, _) => ReadWords(row, rgba, SixByteSize, false);
        readers[(int)PixelFormatId.Rgba64] = static (row, rgba, _) => ReadWords(row, rgba, EightByteSize, false);
        readers[(int)PixelFormatId.Prgba64] = static (row, rgba, _) => ReadWords(row, rgba, EightByteSize, true);
        readers[(int)PixelFormatId.Rgb128Float] = static (row, rgba, _) => ReadFloats(row, rgba, false, false);
        readers[(int)PixelFormatId.Rgba128Float] = static (row, rgba, _) => ReadFloats(row, rgba, true, false);
        readers[(int)PixelFormatId.Prgba128Float] = static (row, rgba, _) => ReadFloats(row, rgba, true, true);
        readers[(int)PixelFormatId.Cmyk32] = static (row, rgba, _) => ReadCmyk(row, rgba);
        return readers;
    }

    /// <summary>Stores an opaque or translucent colour in the lanes of one pixel.</summary>
    /// <param name="rgba">The lanes.</param>
    /// <param name="x">The pixel index.</param>
    /// <param name="color">The red, green, blue and alpha values.</param>
    private static void Store(Span<float> rgba, int x, (float Red, float Green, float Blue, float Alpha) color)
    {
        int index = x * Lanes;
        rgba[index] = color.Red;
        rgba[index + SecondOffset] = color.Green;
        rgba[index + ThirdOffset] = color.Blue;
        rgba[index + FourthOffset] = color.Alpha;
    }

    /// <summary>Reads a sub-byte or byte sample.</summary>
    /// <param name="row">The row.</param>
    /// <param name="x">The pixel index.</param>
    /// <param name="bits">The sample width.</param>
    /// <returns>The sample.</returns>
    private static int Sample(ReadOnlySpan<byte> row, int x, int bits)
    {
        int bit = x * bits;
        return (row[bit / BitsPerByte] >> (BitsPerByte - bits - (bit % BitsPerByte))) & ((1 << bits) - 1);
    }

    /// <summary>Reads palette indices.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="palette">The ARGB palette.</param>
    /// <param name="bits">The index width.</param>
    private static void ReadIndexed(ReadOnlySpan<byte> row, Span<float> rgba, uint[]? palette, int bits)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int index = Sample(row, x, bits);
            uint color = palette is not null && index < palette.Length ? palette[index] : OpaqueBlack;
            Store(rgba, x, (((color >> RedShift) & byte.MaxValue) / ByteMax, ((color >> GreenShift) & byte.MaxValue) / ByteMax, (color & byte.MaxValue) / ByteMax, (color >> AlphaShift) / ByteMax));
        }
    }

    /// <summary>Reads packed gray samples.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="bits">The sample width.</param>
    private static void ReadPackedGray(ReadOnlySpan<byte> row, Span<float> rgba, int bits)
    {
        float maximum = (1 << bits) - 1;
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            float gray = Sample(row, x, bits) / maximum;
            Store(rgba, x, (gray, gray, gray, 1F));
        }
    }

    /// <summary>Reads 16-bit gray samples.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    private static void ReadGray16(ReadOnlySpan<byte> row, Span<float> rgba)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            float gray = ReadWord(row, x * WordSize);
            Store(rgba, x, (gray, gray, gray, 1F));
        }
    }

    /// <summary>Reads linear float gray samples.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    private static void ReadGray32Float(ReadOnlySpan<byte> row, Span<float> rgba)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            float gray = BinaryPrimitives.ReadSingleLittleEndian(row[(x * FloatSize)..]);
            Store(rgba, x, (gray, gray, gray, 1F));
        }
    }

    /// <summary>Reads 15-bit or 16-bit packed colour.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="greenSixBits">Whether green has six bits.</param>
    private static void ReadPacked16(ReadOnlySpan<byte> row, Span<float> rgba, bool greenSixBits)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            int value = BinaryPrimitives.ReadUInt16LittleEndian(row[(x * WordSize)..]);
            float blue = (value & FiveBitMask) / FiveBitMax;
            float green = greenSixBits ? ((value >> PackedGreenShift) & SixBitMask) / SixBitMax : ((value >> PackedGreenShift) & FiveBitMask) / FiveBitMax;
            float red = ((value >> (greenSixBits ? Red565Shift : Red555Shift)) & FiveBitMask) / FiveBitMax;
            Store(rgba, x, (red, green, blue, 1F));
        }
    }

    /// <summary>Reads 30-bit packed colour.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    private static void ReadBgr101010(ReadOnlySpan<byte> row, Span<float> rgba)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(row[(x * FourByteSize)..]);
            Store(rgba, x, (((value >> Red101010Shift) & TenBitMask) / TenBitMax, ((value >> Green101010Shift) & TenBitMask) / TenBitMax, (value & TenBitMask) / TenBitMax, 1F));
        }
    }

    /// <summary>Reads straight-alpha byte pixels.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="size">The pixel size in bytes.</param>
    /// <param name="layout">Whether the pixel stores red first, and whether the fourth byte is alpha.</param>
    private static void ReadBytes(ReadOnlySpan<byte> row, Span<float> rgba, int size, (bool RedFirst, bool HasAlpha) layout)
    {
        int count = rgba.Length / Lanes;
        int red = layout.RedFirst ? 0 : ThirdOffset;
        int blue = layout.RedFirst ? ThirdOffset : 0;
        for (int x = 0; x < count; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * size, size);
            float alpha = layout.HasAlpha ? pixel[FourthOffset] / ByteMax : 1F;
            Store(rgba, x, (pixel[red] / ByteMax, pixel[SecondOffset] / ByteMax, pixel[blue] / ByteMax, alpha));
        }
    }

    /// <summary>Reads premultiplied BGRA bytes and removes the premultiplication.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    private static void ReadPremultipliedBytes(ReadOnlySpan<byte> row, Span<float> rgba)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * FourByteSize, FourByteSize);
            float alpha = pixel[FourthOffset] / ByteMax;
            float scale = alpha > 0F ? 1F / (alpha * ByteMax) : 0F;
            Store(rgba, x, (Clamp01(pixel[ThirdOffset] * scale), Clamp01(pixel[SecondOffset] * scale), Clamp01(pixel[0] * scale), alpha));
        }
    }

    /// <summary>Reads 16-bit RGB or RGBA samples.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="size">The pixel size in bytes.</param>
    /// <param name="premultiplied">Whether colour is premultiplied by alpha.</param>
    private static void ReadWords(ReadOnlySpan<byte> row, Span<float> rgba, int size, bool premultiplied)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * size, size);
            float alpha = size == EightByteSize ? ReadWord(pixel, SixByteSize) : 1F;
            float scale = premultiplied ? Reciprocal(alpha) : 1F;
            float red = Clamp01(ReadWord(pixel, 0) * scale);
            float green = Clamp01(ReadWord(pixel, WordSize) * scale);
            float blue = Clamp01(ReadWord(pixel, WordSize * ThirdOffset) * scale);
            Store(rgba, x, (red, green, blue, alpha));
        }
    }

    /// <summary>Reads 128-bit float RGB or RGBA samples.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="hasAlpha">Whether the fourth float is alpha.</param>
    /// <param name="premultiplied">Whether colour is premultiplied by alpha.</param>
    private static void ReadFloats(ReadOnlySpan<byte> row, Span<float> rgba, bool hasAlpha, bool premultiplied)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * SixteenByteSize, SixteenByteSize);
            float alpha = hasAlpha ? BinaryPrimitives.ReadSingleLittleEndian(pixel[(FloatSize * FourthOffset)..]) : 1F;
            float scale = premultiplied ? Reciprocal(alpha) : 1F;
            float red = BinaryPrimitives.ReadSingleLittleEndian(pixel) * scale;
            float green = BinaryPrimitives.ReadSingleLittleEndian(pixel[FloatSize..]) * scale;
            float blue = BinaryPrimitives.ReadSingleLittleEndian(pixel[(FloatSize * ThirdOffset)..]) * scale;
            Store(rgba, x, (red, green, blue, alpha));
        }
    }

    /// <summary>Reads CMYK bytes with the naive conversion to RGB.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="rgba">The destination lanes.</param>
    private static void ReadCmyk(ReadOnlySpan<byte> row, Span<float> rgba)
    {
        int count = rgba.Length / Lanes;
        for (int x = 0; x < count; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * FourByteSize, FourByteSize);
            float key = 1F - (pixel[FourthOffset] / ByteMax);
            Store(rgba, x, ((1F - (pixel[0] / ByteMax)) * key, (1F - (pixel[SecondOffset] / ByteMax)) * key, (1F - (pixel[ThirdOffset] / ByteMax)) * key, 1F));
        }
    }
}
