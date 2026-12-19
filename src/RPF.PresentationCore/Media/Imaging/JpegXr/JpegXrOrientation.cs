// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, setROI, and jxrgluelib/JXRGlueJxr.c, PKImageDecode_GetSize_WMP),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Imaging;

/// <summary>Turns and flips decoded JPEG XR pixels as the orientation entry of the container says.</summary>
/// <remarks>
/// The orientation values are those of jxrlib: bit 2 turns the image a quarter clockwise, and then bit 0 flips it vertically and bit 1 horizontally.
/// A turned image swaps its width and height.
/// </remarks>
internal static class JpegXrOrientation
{
    /// <summary>The bit that flips the image vertically.</summary>
    private const int FlipVerticalBit = 1;

    /// <summary>The bit that flips the image horizontally.</summary>
    private const int FlipHorizontalBit = 2;

    /// <summary>The bit that turns the image a quarter clockwise.</summary>
    private const int RotateBit = 4;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bytes of a BGR24 pixel.</summary>
    private const int ThreeBytes = 3;

    /// <summary>The bytes of a 32-bit pixel.</summary>
    private const int FourBytes = 4;

    /// <summary>The position of the third byte of a pixel.</summary>
    private const int ThirdByte = 2;

    /// <summary>Returns whether an orientation turns the image, which swaps its width and height.</summary>
    /// <param name="orientation">The orientation.</param>
    /// <returns><see langword="true"/> for a quarter turn.</returns>
    internal static bool Rotates(int orientation) => (orientation & RotateBit) != 0;

    /// <summary>Writes the turned and flipped image.</summary>
    /// <param name="source">The image in its stored orientation.</param>
    /// <param name="sourceStride">The distance between two stored rows.</param>
    /// <param name="size">The stored width and height.</param>
    /// <param name="bitsPerPixel">The bits of one pixel: one, or a whole number of bytes.</param>
    /// <param name="orientation">The orientation, from zero to seven.</param>
    /// <param name="target">The buffer that receives the image; for one bit per pixel its rows must be zero.</param>
    /// <param name="targetStride">The distance between two written rows.</param>
    internal static void Apply(ReadOnlySpan<byte> source, int sourceStride, (int Width, int Height) size, int bitsPerPixel, int orientation, Span<byte> target, int targetStride)
    {
        var rotate = Rotates(orientation);
        var (width, height) = rotate ? (size.Height, size.Width) : size;
        var flipVertical = (orientation & FlipVerticalBit) != 0;
        var flipHorizontal = (orientation & FlipHorizontalBit) != 0;
        var firstColumn = flipHorizontal ? width - 1 : 0;
        var columnStep = flipHorizontal ? -1 : 1;
        for (var y = 0; y < height; y++)
        {
            var row = flipVertical ? height - 1 - y : y;

            // The stored pixel of the first written pixel, and the step through the stored image for each written pixel.
            var (x0, y0, stepX, stepY) = rotate
                ? (row, size.Height - 1 - firstColumn, 0, -columnStep)
                : (firstColumn, row, columnStep, 0);
            var line = target.Slice(y * targetStride, targetStride);
            if (bitsPerPixel == 1)
            {
                CopyBits(source, sourceStride, (x0, y0, stepX, stepY), line, width);
            }
            else
            {
                var pixelSize = bitsPerPixel / BitsPerByte;
                var start = (y0 * sourceStride) + (x0 * pixelSize);
                CopyBytes(source, start, (stepY * sourceStride) + (stepX * pixelSize), line[..(width * pixelSize)], pixelSize);
            }
        }
    }

    /// <summary>Copies the pixels of one written row of a format with whole bytes per pixel.</summary>
    /// <param name="source">The stored image.</param>
    /// <param name="start">The offset of the first stored pixel.</param>
    /// <param name="step">The distance between two stored pixels, which can be negative.</param>
    /// <param name="line">The written row.</param>
    /// <param name="pixelSize">The bytes of one pixel.</param>
    private static void CopyBytes(ReadOnlySpan<byte> source, int start, int step, Span<byte> line, int pixelSize)
    {
        if (step == pixelSize)
        {
            source.Slice(start, line.Length).CopyTo(line);
            return;
        }

        var position = start;
        if (pixelSize == 1)
        {
            for (var x = 0; x < line.Length; x++, position += step)
            {
                line[x] = source[position];
            }
        }
        else if (pixelSize == ThreeBytes)
        {
            for (var x = 0; x < line.Length; x += ThreeBytes, position += step)
            {
                line[x] = source[position];
                line[x + 1] = source[position + 1];
                line[x + ThirdByte] = source[position + ThirdByte];
            }
        }
        else if (pixelSize == FourBytes)
        {
            var words = MemoryMarshal.Cast<byte, uint>(line);
            for (var x = 0; x < words.Length; x++, position += step)
            {
                words[x] = MemoryMarshal.Read<uint>(source[position..]);
            }
        }
        else
        {
            for (var x = 0; x < line.Length; x += pixelSize, position += step)
            {
                source.Slice(position, pixelSize).CopyTo(line.Slice(x, pixelSize));
            }
        }
    }

    /// <summary>Copies the pixels of one written row of a format with one bit per pixel.</summary>
    /// <param name="source">The stored image.</param>
    /// <param name="sourceStride">The distance between two stored rows.</param>
    /// <param name="walk">The first stored pixel and the step through the stored image for each written pixel.</param>
    /// <param name="line">The written row, whose bits are zero.</param>
    /// <param name="width">The number of written pixels.</param>
    private static void CopyBits(ReadOnlySpan<byte> source, int sourceStride, (int X, int Y, int StepX, int StepY) walk, Span<byte> line, int width)
    {
        const int HighBit = BitsPerByte - 1;
        var (sx, sy) = (walk.X, walk.Y);
        for (var x = 0; x < width; x++, sx += walk.StepX, sy += walk.StepY)
        {
            var bit = (source[(sy * sourceStride) + (sx / BitsPerByte)] >> (HighBit - (sx % BitsPerByte))) & 1;
            line[x / BitsPerByte] |= (byte)(bit << (HighBit - (x % BitsPerByte)));
        }
    }
}
