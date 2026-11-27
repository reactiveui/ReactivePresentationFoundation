// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Prepares window icon pixels for the xdg-toplevel-icon-v1 protocol, whose buffers are square and hold premultiplied ARGB pixels.</summary>
internal static class WaylandIconImage
{
    /// <summary>The bytes in one pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The largest side of an icon buffer in pixels.</summary>
    internal const int MaximumSide = 512;

    /// <summary>The most icon sizes that one icon carries.</summary>
    internal const int MaximumSizes = 8;

    /// <summary>The offset of the blue byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int BlueOffset = 0;

    /// <summary>The offset of the green byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The divisor that halves a value, which rounds a division and centers an image.</summary>
    private const int Halving = 2;

    /// <summary>The largest value of a color byte.</summary>
    private const int ByteMaximum = 255;

    /// <summary>Chooses the sides of the buffers an icon carries: the sizes the compositor announced, or the side of the image when it announced none.</summary>
    /// <param name="announced">The announced sides in pixels.</param>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <returns>The distinct usable sides, at most <see cref="MaximumSizes"/> of them.</returns>
    internal static List<int> ChooseSides(IReadOnlyList<int> announced, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(announced);
        var sides = new List<int>(MaximumSizes);
        for (var index = 0; index < announced.Count && sides.Count < MaximumSizes; index++)
        {
            var side = announced[index];
            if (side > 0 && !sides.Contains(side))
            {
                sides.Add(Math.Min(side, MaximumSide));
            }
        }

        if (sides.Count == 0)
        {
            sides.Add(Math.Clamp(Math.Max(width, height), 1, MaximumSide));
        }

        return sides;
    }

    /// <summary>Draws an image into a square buffer of premultiplied pixels. The image keeps its proportions and is centered; the rest is transparent.</summary>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels of the image as blue, green, red and alpha bytes with straight alpha.</param>
    /// <param name="side">The side of the buffer in pixels.</param>
    /// <param name="destination">The buffer, which holds <paramref name="side"/> squared pixels and is cleared first.</param>
    internal static void RenderSquare(int width, int height, ReadOnlySpan<byte> bgra, int side, Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(side);
        ArgumentOutOfRangeException.ThrowIfLessThan(bgra.Length, checked(width * height * BytesPerPixel));
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, checked(side * side * BytesPerPixel));
        destination[..(side * side * BytesPerPixel)].Clear();
        var longest = Math.Max(width, height);
        var drawnWidth = Math.Max(1, (int)(((long)width * side) / longest));
        var drawnHeight = Math.Max(1, (int)(((long)height * side) / longest));
        var left = (side - drawnWidth) / Halving;
        var top = (side - drawnHeight) / Halving;
        for (var y = 0; y < drawnHeight; y++)
        {
            var rowStart = SourceStart(y, drawnHeight, height);
            var rowEnd = SourceEnd(y, drawnHeight, height);
            for (var x = 0; x < drawnWidth; x++)
            {
                var columnStart = SourceStart(x, drawnWidth, width);
                var columnEnd = SourceEnd(x, drawnWidth, width);
                var target = (((top + y) * side) + left + x) * BytesPerPixel;
                Average(bgra, width, columnStart, columnEnd, rowStart, rowEnd, destination.Slice(target, BytesPerPixel));
            }
        }
    }

    /// <summary>Finds the first source index that a destination index covers.</summary>
    /// <param name="index">The destination index.</param>
    /// <param name="drawn">The destination extent.</param>
    /// <param name="extent">The source extent.</param>
    /// <returns>The source index.</returns>
    private static int SourceStart(int index, int drawn, int extent) => (int)(((long)index * extent) / drawn);

    /// <summary>Finds the source index after the last one that a destination index covers.</summary>
    /// <param name="index">The destination index.</param>
    /// <param name="drawn">The destination extent.</param>
    /// <param name="extent">The source extent.</param>
    /// <returns>The end index, which is at least one past the start and at most the source extent.</returns>
    private static int SourceEnd(int index, int drawn, int extent)
    {
        var end = (int)((((long)(index + 1) * extent) + drawn - 1) / drawn);
        return Math.Clamp(end, SourceStart(index, drawn, extent) + 1, extent);
    }

    /// <summary>Averages a block of source pixels into one premultiplied pixel.</summary>
    /// <param name="bgra">The source pixels.</param>
    /// <param name="width">The source width in pixels.</param>
    /// <param name="columnStart">The first column of the block.</param>
    /// <param name="columnEnd">The column after the block.</param>
    /// <param name="rowStart">The first row of the block.</param>
    /// <param name="rowEnd">The row after the block.</param>
    /// <param name="pixel">Receives the blue, green, red and alpha bytes with premultiplied alpha.</param>
    private static void Average(ReadOnlySpan<byte> bgra, int width, int columnStart, int columnEnd, int rowStart, int rowEnd, Span<byte> pixel)
    {
        long blue = 0;
        long green = 0;
        long red = 0;
        long alpha = 0;
        for (var row = rowStart; row < rowEnd; row++)
        {
            for (var column = columnStart; column < columnEnd; column++)
            {
                var source = ((row * width) + column) * BytesPerPixel;
                var weight = bgra[source + AlphaOffset];
                blue += bgra[source + BlueOffset] * weight;
                green += bgra[source + GreenOffset] * weight;
                red += bgra[source + RedOffset] * weight;
                alpha += weight;
            }
        }

        var count = (long)(columnEnd - columnStart) * (rowEnd - rowStart);
        var divisor = count * ByteMaximum;
        pixel[BlueOffset] = (byte)((blue + (divisor / Halving)) / divisor);
        pixel[GreenOffset] = (byte)((green + (divisor / Halving)) / divisor);
        pixel[RedOffset] = (byte)((red + (divisor / Halving)) / divisor);
        pixel[AlphaOffset] = (byte)((alpha + (count / Halving)) / count);
    }
}
