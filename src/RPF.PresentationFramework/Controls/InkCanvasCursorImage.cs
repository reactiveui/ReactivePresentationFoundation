// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/PenCursorManager.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// A small raster image that is drawn without a render backend and turned into a cursor in the Windows cursor file format, which
/// stands in for the bitmap that WPF renders a drawing into to make the cursors of the pen and the eraser.
/// </summary>
internal sealed class InkCanvasCursorImage
{
    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of pixels that a cursor image is a multiple of.</summary>
    private const int Alignment = 8;

    /// <summary>The largest extent of a cursor, which the cursor file format limits to 256.</summary>
    private const int MaximumExtent = 128;

    /// <summary>The number of sample points along each side of a pixel that give the coverage of a polygon.</summary>
    private const int Samples = 4;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of bits in a row of the mask of a cursor, which is padded to 32 bits.</summary>
    private const int MaskRowBits = 32;

    /// <summary>The size of the header of a cursor file.</summary>
    private const int DirectorySize = 6;

    /// <summary>The size of the entry of an image in the header of a cursor file.</summary>
    private const int EntrySize = 16;

    /// <summary>The size of the header of the bitmap in a cursor file.</summary>
    private const int BitmapHeaderSize = 40;

    /// <summary>The type of a cursor file in its header.</summary>
    private const short CursorType = 2;

    /// <summary>The largest value of a color channel.</summary>
    private const double ChannelMaximum = 255;

    /// <summary>The middle of a pixel or of an extent.</summary>
    private const double Half = 0.5;

    /// <summary>The number that an extent of 256 pixels wraps to in the byte of a cursor file, which stores 256 as 0.</summary>
    private const int ExtentModulo = 256;

    /// <summary>The factor of the height in the bitmap header of a cursor file, which counts the rows of the mask too.</summary>
    private const int HeightFactor = 2;

    /// <summary>The offset of the transparency in the bytes of a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The offset of the red channel in the bytes of a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The pixels, as blue, green, red and alpha bytes from the top row down.</summary>
    private readonly byte[] _pixels;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasCursorImage"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal InkCanvasCursorImage(int width, int height)
    {
        Width = width;
        Height = height;
        _pixels = new byte[width * height * BytesPerPixel];
    }

    /// <summary>Gets the width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Rounds an extent up to a multiple of eight pixels, as cursors like to be, and keeps it within what the cursor file format holds.</summary>
    /// <param name="extent">The extent in pixels.</param>
    /// <returns>The extent of the image.</returns>
    internal static int AlignToBytes(double extent)
    {
        var rounded = (int)Math.Ceiling(Math.Max(extent, 1));
        var aligned = (rounded + Alignment - 1) / Alignment * Alignment;
        return Math.Min(aligned, MaximumExtent);
    }

    /// <summary>Gets the alpha of a pixel.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The alpha from 0 to 255.</returns>
    internal byte GetAlpha(int x, int y) => _pixels[(((y * Width) + x) * BytesPerPixel) + AlphaOffset];

    /// <summary>Fills the inside of a polygon, with the edges anti-aliased by sampling.</summary>
    /// <param name="polygon">The corners of the polygon in pixels.</param>
    /// <param name="color">The color.</param>
    internal void FillPolygon(IReadOnlyList<Point> polygon, Color color)
    {
        var bounds = GetPixelBounds(polygon);
        for (var y = bounds.Top; y < bounds.Bottom; y++)
        {
            for (var x = bounds.Left; x < bounds.Right; x++)
            {
                var inside = CountSamplesInside(polygon, x, y);
                if (inside > 0)
                {
                    Blend(x, y, color, inside / (double)(Samples * Samples));
                }
            }
        }
    }

    /// <summary>Draws the edge of a polygon as a line of one pixel.</summary>
    /// <param name="polygon">The corners of the polygon in pixels.</param>
    /// <param name="color">The color.</param>
    internal void OutlinePolygon(IReadOnlyList<Point> polygon, Color color)
    {
        var bounds = GetPixelBounds(polygon);
        for (var y = bounds.Top; y < bounds.Bottom; y++)
        {
            for (var x = bounds.Left; x < bounds.Right; x++)
            {
                if (IsInside(polygon, x, y) && !(IsInside(polygon, x - 1, y) && IsInside(polygon, x + 1, y) && IsInside(polygon, x, y - 1) && IsInside(polygon, x, y + 1)))
                {
                    Blend(x, y, color, 1);
                }
            }
        }
    }

    /// <summary>Draws a line of one pixel.</summary>
    /// <param name="from">The start in pixels.</param>
    /// <param name="to">The end in pixels.</param>
    /// <param name="color">The color.</param>
    internal void DrawLine(Point from, Point to, Color color)
    {
        var steps = (int)Math.Ceiling(Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)));
        for (var step = 0; step <= steps; step++)
        {
            var fraction = steps == 0 ? 0 : step / (double)steps;
            var x = (int)Math.Floor(from.X + ((to.X - from.X) * fraction));
            var y = (int)Math.Floor(from.Y + ((to.Y - from.Y) * fraction));
            if (x >= 0 && x < Width && y >= 0 && y < Height)
            {
                Blend(x, y, color, 1);
            }
        }
    }

    /// <summary>Creates the cursor, which is a cursor file with one image of 32 bits with transparency.</summary>
    /// <param name="hotspotX">The column of the point that the cursor points at.</param>
    /// <param name="hotspotY">The row of the point that the cursor points at.</param>
    /// <param name="name">The name of the cursor, which describes what it is.</param>
    /// <returns>The cursor.</returns>
    internal Cursor ToCursor(int hotspotX, int hotspotY, string name)
    {
        var maskStride = (Width + MaskRowBits - 1) / MaskRowBits * (MaskRowBits / BitsPerByte);
        var imageSize = BitmapHeaderSize + (Width * Height * BytesPerPixel) + (maskStride * Height);
        var data = new byte[DirectorySize + EntrySize + imageSize];
        using var stream = new MemoryStream(data);
        using var writer = new BinaryWriter(stream);
        writer.Write((short)0);
        writer.Write(CursorType);
        writer.Write((short)1);
        writer.Write((byte)(Width % ExtentModulo));
        writer.Write((byte)(Height % ExtentModulo));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((short)hotspotX);
        writer.Write((short)hotspotY);
        writer.Write(imageSize);
        writer.Write(DirectorySize + EntrySize);
        writer.Write(BitmapHeaderSize);
        writer.Write(Width);
        writer.Write(Height * HeightFactor);
        writer.Write((short)1);
        writer.Write((short)(BytesPerPixel * BitsPerByte));
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        for (var y = Height - 1; y >= 0; y--)
        {
            writer.Write(_pixels, y * Width * BytesPerPixel, Width * BytesPerPixel);
        }

        return Cursor.CreateCustom(data, name);
    }

    /// <summary>Determines whether a point is inside a polygon, by counting the edges that a ray from the point crosses.</summary>
    /// <param name="polygon">The corners of the polygon.</param>
    /// <param name="point">The point.</param>
    /// <returns>True when the point is inside.</returns>
    private static bool Contains(IReadOnlyList<Point> polygon, Point point)
    {
        var inside = false;
        var previous = polygon.Count - 1;
        for (var index = 0; index < polygon.Count; index++)
        {
            var current = polygon[index];
            var last = polygon[previous];
            var crosses = (current.Y > point.Y) != (last.Y > point.Y);
            if (crosses && point.X < ((last.X - current.X) * (point.Y - current.Y) / (last.Y - current.Y)) + current.X)
            {
                inside = !inside;
            }

            previous = index;
        }

        return inside;
    }

    /// <summary>Mixes a source channel over a destination channel.</summary>
    /// <param name="source">The source channel.</param>
    /// <param name="destination">The destination channel.</param>
    /// <param name="sourceAlpha">The alpha of the source from 0 to 1.</param>
    /// <param name="destinationAlpha">The alpha of the destination from 0 to 1.</param>
    /// <param name="alpha">The alpha of the result from 0 to 1.</param>
    /// <returns>The channel of the result.</returns>
    private static byte Mix(byte source, byte destination, double sourceAlpha, double destinationAlpha, double alpha) =>
        (byte)Math.Round(((source * sourceAlpha) + (destination * destinationAlpha * (1 - sourceAlpha))) / alpha);

    /// <summary>Counts the sample points of a pixel that are inside a polygon.</summary>
    /// <param name="polygon">The corners of the polygon.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The number of sample points inside.</returns>
    private static int CountSamplesInside(IReadOnlyList<Point> polygon, int x, int y)
    {
        var inside = 0;
        for (var sampleY = 0; sampleY < Samples; sampleY++)
        {
            for (var sampleX = 0; sampleX < Samples; sampleX++)
            {
                var point = new Point(x + ((sampleX + Half) / Samples), y + ((sampleY + Half) / Samples));
                inside += Contains(polygon, point) ? 1 : 0;
            }
        }

        return inside;
    }

    /// <summary>Gets the pixels that the bounds of a polygon touch, limited to the image.</summary>
    /// <param name="polygon">The corners of the polygon.</param>
    /// <returns>The first and the last plus one column and row.</returns>
    private (int Left, int Top, int Right, int Bottom) GetPixelBounds(IReadOnlyList<Point> polygon)
    {
        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;
        foreach (var point in polygon)
        {
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
        }

        return (
            Math.Max(0, (int)Math.Floor(minX)),
            Math.Max(0, (int)Math.Floor(minY)),
            Math.Min(Width, (int)Math.Ceiling(maxX)),
            Math.Min(Height, (int)Math.Ceiling(maxY)));
    }

    /// <summary>Determines whether the centre of a pixel is inside a polygon.</summary>
    /// <param name="polygon">The corners of the polygon.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>True when the centre is inside.</returns>
    private bool IsInside(IReadOnlyList<Point> polygon, int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height && Contains(polygon, new(x + Half, y + Half));

    /// <summary>Draws a color over a pixel.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="color">The color.</param>
    /// <param name="coverage">The part of the pixel that the color covers, from 0 to 1.</param>
    private void Blend(int x, int y, Color color, double coverage)
    {
        var offset = ((y * Width) + x) * BytesPerPixel;
        var sourceAlpha = color.A / ChannelMaximum * coverage;
        var destinationAlpha = _pixels[offset + AlphaOffset] / ChannelMaximum;
        var alpha = sourceAlpha + (destinationAlpha * (1 - sourceAlpha));
        if (alpha <= 0)
        {
            return;
        }

        _pixels[offset] = Mix(color.B, _pixels[offset], sourceAlpha, destinationAlpha, alpha);
        _pixels[offset + 1] = Mix(color.G, _pixels[offset + 1], sourceAlpha, destinationAlpha, alpha);
        _pixels[offset + RedOffset] = Mix(color.R, _pixels[offset + RedOffset], sourceAlpha, destinationAlpha, alpha);
        _pixels[offset + AlphaOffset] = (byte)Math.Round(alpha * ChannelMaximum);
    }
}
