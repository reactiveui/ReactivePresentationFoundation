// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes BGRA pixels as baseline 4:4:4 JPEG images.</summary>
internal static class JpegEncoder
{
    /// <summary>The number of color components.</summary>
    private const int Components = 3;

    /// <summary>The largest dimension representable by a frame header.</summary>
    private const int MaximumDimension = ushort.MaxValue;

    /// <summary>The longest zero run an AC symbol can carry.</summary>
    private const int MaximumRun = 15;

    /// <summary>The AC symbol for sixteen zeros.</summary>
    private const int ZeroRunLength = 0xF0;

    /// <summary>The number of bits in a thirty-two bit integer.</summary>
    private const int IntegerBits = 32;

    /// <summary>The shift placing a run length above a size category.</summary>
    private const int RunShift = 4;

    /// <summary>Encodes a JPEG payload.</summary>
    /// <param name="bgra">The tightly packed BGRA pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="quality">The quality from one to one hundred.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="metadata">The frame metadata whose quantization tables replace the tables of the quality level, or null.</param>
    /// <returns>The JPEG file bytes.</returns>
    /// <exception cref="ArgumentException">A quantization table in the metadata does not have 64 entries from 1 to 255.</exception>
    internal static byte[] Encode(byte[] bgra, int width, int height, int quality, double dpiX, double dpiY, BitmapMetadata? metadata)
    {
        if (width > MaximumDimension || height > MaximumDimension)
        {
            throw new NotSupportedException("JPEG images cannot exceed 65535 pixels in either dimension.");
        }

        using MemoryStream output = new();
        var luma = JpegQuantization.ReadTable(metadata, JpegQuantization.LuminanceBlock) ?? JpegTables.Scale(JpegTables.LuminanceQuantization, quality);
        var chroma = JpegQuantization.ReadTable(metadata, JpegQuantization.ChrominanceBlock) ?? JpegTables.Scale(JpegTables.ChrominanceQuantization, quality);
        JpegHeaders.Write(output, width, height, luma, chroma, dpiX, dpiY);
        JpegBitWriter writer = new(output);
        JpegPlanes planes = new(bgra, width, height);
        EncodeScan(writer, planes, luma, chroma);
        writer.Flush();
        output.WriteByte(JpegHeaders.Prefix);
        output.WriteByte(JpegHeaders.EndOfImage);
        return output.ToArray();
    }

    /// <summary>Counts the bits needed to represent a magnitude.</summary>
    /// <param name="value">The signed coefficient.</param>
    /// <returns>The size category.</returns>
    private static int Category(int value) => value == 0 ? 0 : IntegerBits - BitOperations.LeadingZeroCount((uint)Math.Abs(value));

    /// <summary>Writes every minimum coded unit of the image.</summary>
    /// <param name="writer">The entropy writer.</param>
    /// <param name="planes">The color planes.</param>
    /// <param name="luma">The luminance quantization.</param>
    /// <param name="chroma">The chrominance quantization.</param>
    private static void EncodeScan(JpegBitWriter writer, JpegPlanes planes, int[] luma, int[] chroma)
    {
        var previous = new int[Components];
        var block = new int[JpegHeaders.BlockArea];
        for (var top = 0; top < planes.Height; top += JpegPlanes.BlockSize)
        {
            for (var left = 0; left < planes.Width; left += JpegPlanes.BlockSize)
            {
                for (var c = 0; c < Components; c++)
                {
                    EncodeComponent(writer, planes, c, (left, top), c == 0 ? luma : chroma, block, ref previous[c]);
                }
            }
        }
    }

    /// <summary>Transforms and codes one component block.</summary>
    /// <param name="writer">The entropy writer.</param>
    /// <param name="planes">The color planes.</param>
    /// <param name="component">The component index.</param>
    /// <param name="origin">The block's left and top sample.</param>
    /// <param name="quantization">The quantization table.</param>
    /// <param name="block">The scratch coefficient buffer.</param>
    /// <param name="previousDc">The previous DC value of the component.</param>
    private static void EncodeComponent(JpegBitWriter writer, JpegPlanes planes, int component, (int Left, int Top) origin, int[] quantization, int[] block, ref int previousDc)
    {
        JpegBlockTransform.Forward(planes.Data[component], planes.Width, origin.Left, origin.Top, quantization, block);
        var isLuma = component == 0;
        var dc = isLuma ? JpegTables.LuminanceDc : JpegTables.ChrominanceDc;
        var difference = block[0] - previousDc;
        previousDc = block[0];
        var size = Category(difference);
        dc.Write(writer, size);
        WriteMagnitude(writer, difference, size);
        EncodeAc(writer, block, isLuma ? JpegTables.LuminanceAc : JpegTables.ChrominanceAc);
    }

    /// <summary>Run-length codes the AC coefficients of a block.</summary>
    /// <param name="writer">The entropy writer.</param>
    /// <param name="block">The zigzag coefficients.</param>
    /// <param name="ac">The AC table.</param>
    private static void EncodeAc(JpegBitWriter writer, int[] block, JpegHuffmanTable ac)
    {
        var run = 0;
        for (var i = 1; i < JpegHeaders.BlockArea; i++)
        {
            if (block[i] == 0)
            {
                run++;
                continue;
            }

            for (; run > MaximumRun; run -= MaximumRun + 1)
            {
                ac.Write(writer, ZeroRunLength);
            }

            var size = Category(block[i]);
            ac.Write(writer, (run << RunShift) | size);
            WriteMagnitude(writer, block[i], size);
            run = 0;
        }

        if (run == 0)
        {
            return;
        }

        ac.Write(writer, 0);
    }

    /// <summary>Writes the additional bits of a coefficient.</summary>
    /// <param name="writer">The entropy writer.</param>
    /// <param name="value">The coefficient.</param>
    /// <param name="size">The size category.</param>
    private static void WriteMagnitude(JpegBitWriter writer, int value, int size)
    {
        if (size == 0)
        {
            return;
        }

        writer.WriteBits(value < 0 ? value - 1 : value, size);
    }
}
