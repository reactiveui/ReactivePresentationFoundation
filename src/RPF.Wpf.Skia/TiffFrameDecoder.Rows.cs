// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia;

/// <summary>Converts decoded TIFF segment rows to the output pixel format.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The highest 4-bit gray level.</summary>
    private const int NibbleMaximum = 15;

    /// <summary>The gray-level step from a 2-bit to a 4-bit sample.</summary>
    private const int TwoToFourBitScale = 5;

    /// <summary>Writes the visible rows of a decoded segment into the output.</summary>
    /// <param name="decoded">The decoded segment.</param>
    /// <param name="pixels">The output pixels.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The sample plane of the segment.</param>
    /// <param name="x">The first column of the segment.</param>
    /// <param name="y">The first row of the segment.</param>
    /// <param name="rows">The rows of the segment.</param>
    private static void EmitSegment(ReadOnlySpan<byte> decoded, byte[] pixels, TiffLayout layout, int plane, int x, int y, int rows)
    {
        if (layout.Kind == PixelKind.YCbCr)
        {
            EmitYCbCr(decoded, pixels, layout, x, y, rows);
            return;
        }

        int rowBytes = SegmentRowBytes(layout);
        int visibleRows = Math.Min(rows, layout.Height - y);
        int count = Math.Min(layout.SegmentWidth, layout.Width - x);
        for (int row = 0; row < visibleRows; row++)
        {
            ReadOnlySpan<byte> source = decoded.Slice(row * rowBytes, rowBytes);
            Span<byte> target = pixels.AsSpan((y + row) * layout.Stride, layout.Stride);
            if (layout.Format == System.Windows.Media.PixelFormats.Gray8)
            {
                EmitByteGray(source, target.Slice(x, count), layout);
            }
            else if (layout.Palette is not null)
            {
                EmitIndices(source, target, layout, x, count);
            }
            else if (layout.Kind is PixelKind.Bgra or PixelKind.Cmyk or PixelKind.Jpeg)
            {
                EmitBgraRow(source, target.Slice(x * BytesPerPixel, count * BytesPerPixel), layout, plane);
            }
            else
            {
                EmitNativeRow(source, target, layout, plane, x, count);
            }
        }
    }

    /// <summary>Copies grayscale samples from either byte or JPEG output.</summary>
    /// <param name="source">The decoded segment row.</param>
    /// <param name="target">The visible part of the frame row.</param>
    /// <param name="layout">The frame layout.</param>
    private static void EmitByteGray(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout)
    {
        int step = layout.Kind == PixelKind.Jpeg ? BytesPerPixel : 1;
        if (step == 1 && layout.Photometric != WhiteIsZero)
        {
            source[..target.Length].CopyTo(target);
            return;
        }

        for (int column = 0; column < target.Length; column++)
        {
            byte value = source[column * step];
            target[column] = layout.Photometric == WhiteIsZero ? (byte)(byte.MaxValue - value) : value;
        }
    }

    /// <summary>Writes palette indices in WIC order, including two-bit expansion.</summary>
    /// <param name="source">The unpacked segment row bytes.</param>
    /// <param name="target">The frame row.</param>
    /// <param name="layout">The frame layout.</param>
    /// <param name="x">The starting column.</param>
    /// <param name="count">The visible width.</param>
    private static void EmitIndices(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int x, int count)
    {
        int outputBits = layout.Format.BitsPerPixel;
        int mask = (1 << layout.Bits) - 1;
        var map = layout.Palette!;
        for (int column = 0; column < count; column++)
        {
            int sourceBit = column * layout.Bits;
            int value = (source[sourceBit / ByteBits] >> (ByteBits - layout.Bits - (sourceBit % ByteBits))) & mask;
            int targetBit = (x + column) * outputBits;
            int shift = ByteBits - outputBits - (targetBit % ByteBits);
            target[targetBit / ByteBits] |= (byte)(map[value] << shift);
        }
    }

    /// <summary>Converts one row of a segment to BGRA.</summary>
    /// <param name="source">The decoded row.</param>
    /// <param name="target">The BGRA pixels the segment covers.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The sample plane of the segment.</param>
    private static void EmitBgraRow(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane)
    {
        if (layout.Kind == PixelKind.Bgra)
        {
            EmitBgra(source, target, layout, plane);
        }
        else if (layout.Kind == PixelKind.Cmyk)
        {
            EmitCmyk(source, target, layout, plane);
        }
        else
        {
            EmitJpeg(source, target, layout);
        }
    }

    /// <summary>Writes one row of a segment in the native bilevel, 4-bit gray, 16-bit or floating-point format.</summary>
    /// <param name="source">The decoded row.</param>
    /// <param name="target">The whole output row.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The sample plane of the segment.</param>
    /// <param name="x">The first column of the segment.</param>
    /// <param name="count">The visible columns of the segment.</param>
    private static void EmitNativeRow(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane, int x, int count)
    {
        if (layout.Kind == PixelKind.BlackWhite)
        {
            CopyPackedRow(source, target, x, count, layout.Photometric == WhiteIsZero);
        }
        else if (layout.Kind == PixelKind.Gray4)
        {
            EmitGray4(source, target, layout, x, count);
        }
        else if (layout.Kind == PixelKind.Words)
        {
            EmitWords(source, target, layout, plane, x, count);
        }
        else
        {
            EmitFloats(source, target, layout, plane, x, count);
        }
    }

    /// <summary>Converts 8-bit gray, gray and alpha, RGB or RGBA samples to BGRA.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The BGRA pixels.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane of a planar segment.</param>
    private static void EmitBgra(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane)
    {
        bool invert = layout.Photometric == WhiteIsZero;
        if (layout.Planar)
        {
            EmitBgraPlane(source, target, layout, plane, invert);
        }
        else if (layout.Samples is 1 or GrayAlphaSamples)
        {
            EmitGrayBgra(source, target, layout.Samples, invert);
        }
        else
        {
            EmitColorBgra(source, target, layout.Samples);
        }
    }

    /// <summary>Converts interleaved 8-bit gray, or gray and alpha, to BGRA.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The BGRA pixels.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="invert">Whether gray is white-is-zero.</param>
    private static void EmitGrayBgra(ReadOnlySpan<byte> source, Span<byte> target, int samples, bool invert)
    {
        int count = target.Length / BytesPerPixel;
        for (int index = 0; index < count; index++)
        {
            int input = index * samples;
            int output = index * BytesPerPixel;
            byte gray = invert ? (byte)(byte.MaxValue - source[input]) : source[input];
            target[output] = gray;
            target[output + 1] = gray;
            target[output + RedOffset] = gray;
            target[output + AlphaOffset] = samples == GrayAlphaSamples ? source[input + 1] : byte.MaxValue;
        }
    }

    /// <summary>Converts interleaved 8-bit RGB or RGBA to BGRA.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The BGRA pixels.</param>
    /// <param name="samples">The samples per pixel.</param>
    private static void EmitColorBgra(ReadOnlySpan<byte> source, Span<byte> target, int samples)
    {
        int count = target.Length / BytesPerPixel;
        for (int index = 0; index < count; index++)
        {
            int input = index * samples;
            int output = index * BytesPerPixel;
            target[output] = source[input + RedOffset];
            target[output + 1] = source[input + 1];
            target[output + RedOffset] = source[input];
            target[output + AlphaOffset] = samples == RgbaSamples ? source[input + AlphaOffset] : byte.MaxValue;
        }
    }

    /// <summary>Writes one 8-bit plane into its BGRA channel; a gray plane fills blue, green and red.</summary>
    /// <param name="source">The samples of one row of the plane.</param>
    /// <param name="target">The BGRA pixels.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane.</param>
    /// <param name="invert">Whether gray is white-is-zero.</param>
    private static void EmitBgraPlane(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane, bool invert)
    {
        int count = target.Length / BytesPerPixel;
        bool gray = layout.Samples is 1 or GrayAlphaSamples;
        if (gray && plane == 0)
        {
            for (int index = 0; index < count; index++)
            {
                byte value = invert ? (byte)(byte.MaxValue - source[index]) : source[index];
                int output = index * BytesPerPixel;
                target[output] = value;
                target[output + 1] = value;
                target[output + RedOffset] = value;
            }

            return;
        }

        int channel = gray || plane == AlphaOffset ? AlphaOffset : RedOffset - plane;
        for (int index = 0; index < count; index++)
        {
            target[(index * BytesPerPixel) + channel] = source[index];
        }
    }

    /// <summary>Copies a row of packed bits to a bit position of the output row, optionally inverted.</summary>
    /// <param name="source">The packed bits, from the first bit.</param>
    /// <param name="target">The output row.</param>
    /// <param name="first">The first output bit.</param>
    /// <param name="count">The number of bits.</param>
    /// <param name="invert">Whether to invert the bits.</param>
    private static void CopyPackedRow(ReadOnlySpan<byte> source, Span<byte> target, int first, int count, bool invert)
    {
        const int HighBit = 0x80;
        byte flip = invert ? byte.MaxValue : (byte)0;
        if (first % ByteBits == 0)
        {
            int start = first / ByteBits;
            int whole = count / ByteBits;
            for (int index = 0; index < whole; index++)
            {
                target[start + index] = (byte)(source[index] ^ flip);
            }

            int rest = count % ByteBits;
            if (rest != 0)
            {
                int mask = (byte.MaxValue << (ByteBits - rest)) & byte.MaxValue;
                target[start + whole] = (byte)((target[start + whole] & ~mask) | ((source[whole] ^ flip) & mask));
            }

            return;
        }

        for (int index = 0; index < count; index++)
        {
            int bit = (((source[index / ByteBits] ^ flip) << (index % ByteBits)) & HighBit) >> ((first + index) % ByteBits);
            int position = (first + index) / ByteBits;
            int mask = HighBit >> ((first + index) % ByteBits);
            target[position] = (byte)((target[position] & ~mask) | bit);
        }
    }

    /// <summary>Writes 2- or 4-bit gray samples as <c>Gray4</c>.</summary>
    /// <param name="source">The packed samples of one row.</param>
    /// <param name="target">The output row.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="x">The first column.</param>
    /// <param name="count">The number of pixels.</param>
    private static void EmitGray4(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int x, int count)
    {
        bool invert = layout.Photometric == WhiteIsZero;
        if (layout.Bits == FourBits)
        {
            CopyPackedRow(source, target, x * FourBits, count * FourBits, invert);
            return;
        }

        const int TwoBitMask = 3;
        for (int index = 0; index < count; index++)
        {
            int bit = index * TwoBits;
            int level = ((source[bit / ByteBits] >> (ByteBits - TwoBits - (bit % ByteBits))) & TwoBitMask) * TwoToFourBitScale;
            if (invert)
            {
                level = NibbleMaximum - level;
            }

            int pixel = x + index;
            int position = pixel >> 1;
            target[position] = (pixel & 1) == 0
                ? (byte)((target[position] & NibbleMaximum) | (level << FourBits))
                : (byte)((target[position] & ~NibbleMaximum) | level);
        }
    }

    /// <summary>Writes 16-bit samples to <c>Gray16</c>, <c>Rgb48</c>, <c>Rgba64</c> or <c>Prgba64</c>, little-endian.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The output row.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane of a planar segment.</param>
    /// <param name="x">The first column.</param>
    /// <param name="count">The number of pixels.</param>
    private static void EmitWords(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane, int x, int count)
    {
        if (layout.Photometric <= BlackIsZero)
        {
            EmitGrayWords(source, target, layout, plane, x, count);
            return;
        }

        int units = layout.Format.BitsPerPixel / WordBits;
        int samples = layout.SegmentSamples;
        for (int index = 0; index < count; index++)
        {
            int output = (x + index) * units * ShortSize;
            for (int sample = 0; sample < samples; sample++)
            {
                ushort value = ReadWord(source, ((index * samples) + sample) * ShortSize, layout.BigEndian);
                int channel = layout.Planar ? plane : sample;
                BinaryPrimitives.WriteUInt16LittleEndian(target[(output + (channel * ShortSize))..], value);
            }
        }
    }

    /// <summary>Writes 16-bit gray, or gray and alpha, to <c>Gray16</c> or <c>Rgba64</c>, little-endian.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The output row.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane of a planar segment.</param>
    /// <param name="x">The first column.</param>
    /// <param name="count">The number of pixels.</param>
    private static void EmitGrayWords(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane, int x, int count)
    {
        int units = layout.Format.BitsPerPixel / WordBits;
        int samples = layout.SegmentSamples;
        int replicas = units == 1 ? 1 : RgbSamples;
        ushort flip = layout.Photometric == WhiteIsZero ? ushort.MaxValue : (ushort)0;
        for (int index = 0; index < count; index++)
        {
            Span<byte> pixel = target.Slice((x + index) * units * ShortSize, units * ShortSize);
            for (int sample = 0; sample < samples; sample++)
            {
                ushort value = ReadWord(source, ((index * samples) + sample) * ShortSize, layout.BigEndian);
                if ((layout.Planar ? plane : sample) == 0)
                {
                    WriteGrayWord(pixel, (ushort)(value ^ flip), replicas);
                }
                else
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(pixel[(AlphaOffset * ShortSize)..], value);
                }
            }
        }
    }

    /// <summary>Reads one 16-bit sample.</summary>
    /// <param name="source">The samples.</param>
    /// <param name="position">The byte position.</param>
    /// <param name="bigEndian">Whether the sample is big-endian.</param>
    /// <returns>The sample.</returns>
    private static ushort ReadWord(ReadOnlySpan<byte> source, int position, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(source[position..]) : BinaryPrimitives.ReadUInt16LittleEndian(source[position..]);

    /// <summary>Writes a gray level to the first channels of a 16-bit pixel.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <param name="value">The gray level.</param>
    /// <param name="replicas">The number of channels to fill: one for <c>Gray16</c>, three for <c>Rgba64</c>.</param>
    private static void WriteGrayWord(Span<byte> pixel, ushort value, int replicas)
    {
        for (int replica = 0; replica < replicas; replica++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(pixel[(replica * ShortSize)..], value);
        }
    }

    /// <summary>Writes 32-bit floating-point samples to <c>Gray32Float</c>, <c>Rgb128Float</c>, <c>Rgba128Float</c> or <c>Prgba128Float</c>, little-endian.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The output row.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane of a planar segment.</param>
    /// <param name="x">The first column.</param>
    /// <param name="count">The number of pixels.</param>
    private static void EmitFloats(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane, int x, int count)
    {
        int units = layout.Format.BitsPerPixel / FloatBits;
        int samples = layout.SegmentSamples;
        bool bigEndian = layout.BigEndian && layout.Predictor != FloatingPointPredictor;
        for (int index = 0; index < count; index++)
        {
            int output = (x + index) * units * LongSize;
            for (int sample = 0; sample < samples; sample++)
            {
                int position = ((index * samples) + sample) * LongSize;
                uint value = bigEndian
                    ? BinaryPrimitives.ReadUInt32BigEndian(source[position..])
                    : BinaryPrimitives.ReadUInt32LittleEndian(source[position..]);
                int channel = layout.Planar ? plane : sample;
                BinaryPrimitives.WriteUInt32LittleEndian(target[(output + (channel * LongSize))..], value);
            }
        }
    }

    /// <summary>Copies 8-bit CMYK samples to <c>Cmyk32</c>.</summary>
    /// <param name="source">The samples of one row.</param>
    /// <param name="target">The CMYK pixels.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="plane">The plane of a planar segment.</param>
    private static void EmitCmyk(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int plane)
    {
        if (!layout.Planar)
        {
            source[..target.Length].CopyTo(target);
            return;
        }

        int count = target.Length / BytesPerPixel;
        for (int index = 0; index < count; index++)
        {
            target[(index * BytesPerPixel) + plane] = source[index];
        }
    }

    /// <summary>Copies BGRA pixels decoded from JPEG data, inverting white-is-zero gray.</summary>
    /// <param name="source">The BGRA pixels of one row.</param>
    /// <param name="target">The output pixels.</param>
    /// <param name="layout">The layout.</param>
    private static void EmitJpeg(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout)
    {
        source[..target.Length].CopyTo(target);
        if (layout.Photometric != WhiteIsZero)
        {
            return;
        }

        for (int index = 0; index < target.Length; index += BytesPerPixel)
        {
            target[index] = (byte)(byte.MaxValue - target[index]);
            target[index + 1] = (byte)(byte.MaxValue - target[index + 1]);
            target[index + RedOffset] = (byte)(byte.MaxValue - target[index + RedOffset]);
        }
    }
}
