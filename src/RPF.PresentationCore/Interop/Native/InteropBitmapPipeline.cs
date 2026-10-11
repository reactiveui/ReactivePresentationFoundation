// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Native;

/// <summary>Applies the source rectangle and the size options of an interop bitmap to 32 bit pixels: clip first, then scale or rotate, as the Windows imaging pipeline does.</summary>
internal static class InteropBitmapPipeline
{
    /// <summary>The bytes in one 32 bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in one 32 bit pixel.</summary>
    private const int BitsPerPixel = 32;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of colour channels with an alpha channel on top.</summary>
    private const int ChannelCount = 4;

    /// <summary>The largest channel value.</summary>
    private const double ChannelMaximum = 255.0;

    /// <summary>The degrees of a quarter turn.</summary>
    private const double QuarterTurn = 90.0;

    /// <summary>The amount that rounds a value to the nearest integer when it is truncated.</summary>
    private const double Rounding = 0.5;

    /// <summary>Applies the clip and size options.</summary>
    /// <param name="pixels">The tightly packed 32 bit pixels.</param>
    /// <param name="width">The width of the pixels; receives the width of the result.</param>
    /// <param name="height">The height of the pixels; receives the height of the result.</param>
    /// <param name="sourceRect">The part of the bitmap to use, or the empty rectangle for all of it.</param>
    /// <param name="options">The size options, or null for none.</param>
    /// <param name="straightAlpha">Whether the alpha of the pixels is straight rather than premultiplied.</param>
    /// <returns>The resulting pixels.</returns>
    internal static byte[] Apply(byte[] pixels, ref int width, ref int height, Int32Rect sourceRect, BitmapSizeOptions? options, bool straightAlpha)
    {
        var current = pixels;
        if (!sourceRect.IsEmpty)
        {
            current = Clip(current, ref width, ref height, sourceRect);
        }

        if (options is null)
        {
            return current;
        }

        if (options.DoesScale)
        {
            options.GetScaledWidthAndHeight(width, height, out var scaledWidth, out var scaledHeight);
            return Scale(current, (width, height), (Math.Max(scaledWidth, 1), Math.Max(scaledHeight, 1)), straightAlpha, out width, out height);
        }

        return options.Rotation == Rotation.Rotate0 ? current : Rotate(current, ref width, ref height, options.Rotation);
    }

    /// <summary>Cuts a rectangle out of the pixels.</summary>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="width">The width of the pixels; receives the width of the result.</param>
    /// <param name="height">The height of the pixels; receives the height of the result.</param>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The pixels of the rectangle.</returns>
    private static byte[] Clip(byte[] pixels, ref int width, ref int height, Int32Rect rect)
    {
        if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X > width - rect.Width || rect.Y > height - rect.Height)
        {
            throw new ArgumentException("The source rectangle is not inside the bitmap.", nameof(rect));
        }

        var result = new byte[checked(rect.Width * rect.Height * BytesPerPixel)];
        var rowBytes = rect.Width * BytesPerPixel;
        for (var row = 0; row < rect.Height; row++)
        {
            pixels.AsSpan((((rect.Y + row) * width) + rect.X) * BytesPerPixel, rowBytes).CopyTo(result.AsSpan(row * rowBytes, rowBytes));
        }

        width = rect.Width;
        height = rect.Height;
        return result;
    }

    /// <summary>Turns the pixels by a multiple of a quarter turn.</summary>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="width">The width of the pixels; receives the width of the result.</param>
    /// <param name="height">The height of the pixels; receives the height of the result.</param>
    /// <param name="rotation">The rotation.</param>
    /// <returns>The rotated pixels.</returns>
    private static byte[] Rotate(byte[] pixels, ref int width, ref int height, Rotation rotation)
    {
        var matrix = new RotateTransform(QuarterTurn * (int)rotation).Value;
        _ = BitmapPixelOperations.TryClassify(matrix, out var swapsAxes, out var flipX, out var flipY);
        var result = BitmapPixelOperations.Permute(pixels, width, height, BitsPerPixel, swapsAxes, flipX, flipY);
        if (swapsAxes)
        {
            (width, height) = (height, width);
        }

        return result;
    }

    /// <summary>Resamples the pixels by averaging the area that each result pixel covers.</summary>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="source">The size of the pixels.</param>
    /// <param name="target">The size of the result.</param>
    /// <param name="straightAlpha">Whether the alpha is straight, so that colours are weighted by it.</param>
    /// <param name="width">Receives the width of the result.</param>
    /// <param name="height">Receives the height of the result.</param>
    /// <returns>The resampled pixels.</returns>
    private static byte[] Scale(byte[] pixels, (int Width, int Height) source, (int Width, int Height) target, bool straightAlpha, out int width, out int height)
    {
        width = target.Width;
        height = target.Height;
        var result = new byte[checked(target.Width * target.Height * BytesPerPixel)];
        var scaleX = (double)source.Width / target.Width;
        var scaleY = (double)source.Height / target.Height;
        Span<double> sum = stackalloc double[ChannelCount];
        for (var row = 0; row < target.Height; row++)
        {
            var top = row * scaleY;
            var bottom = Math.Min(top + scaleY, source.Height);
            for (var column = 0; column < target.Width; column++)
            {
                var left = column * scaleX;
                var right = Math.Min(left + scaleX, source.Width);
                var area = Accumulate(pixels, source.Width, (left, top, right, bottom), straightAlpha, sum);
                Store(result.AsSpan(((row * target.Width) + column) * BytesPerPixel, BytesPerPixel), sum, area, straightAlpha);
            }
        }

        return result;
    }

    /// <summary>Adds up the pixels that an area covers, weighting each by the part of it inside the area.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="stridePixels">The width of the source pixels.</param>
    /// <param name="bounds">The left, top, right and bottom edges of the area in source pixels.</param>
    /// <param name="straightAlpha">Whether the alpha is straight.</param>
    /// <param name="sum">Receives the weighted channel sums.</param>
    /// <returns>The total weight.</returns>
    private static double Accumulate(byte[] pixels, int stridePixels, (double Left, double Top, double Right, double Bottom) bounds, bool straightAlpha, Span<double> sum)
    {
        sum.Clear();
        var total = 0.0;
        var lastRow = (int)Math.Ceiling(bounds.Bottom);
        var lastColumn = (int)Math.Ceiling(bounds.Right);
        for (var y = (int)bounds.Top; y < lastRow; y++)
        {
            var heightWeight = Math.Min(y + 1, bounds.Bottom) - Math.Max(y, bounds.Top);
            for (var x = (int)bounds.Left; x < lastColumn; x++)
            {
                var weight = heightWeight * (Math.Min(x + 1, bounds.Right) - Math.Max(x, bounds.Left));
                var offset = ((y * stridePixels) + x) * BytesPerPixel;
                var alphaWeight = straightAlpha ? weight * pixels[offset + AlphaOffset] / ChannelMaximum : weight;
                for (var channel = 0; channel < AlphaOffset; channel++)
                {
                    sum[channel] += pixels[offset + channel] * alphaWeight;
                }

                sum[AlphaOffset] += pixels[offset + AlphaOffset] * weight;
                total += weight;
            }
        }

        return total;
    }

    /// <summary>Writes the average of a summed area into a pixel.</summary>
    /// <param name="pixel">The destination pixel.</param>
    /// <param name="sum">The channel sums.</param>
    /// <param name="area">The total weight.</param>
    /// <param name="straightAlpha">Whether the alpha is straight, so that the colours are divided by the alpha.</param>
    private static void Store(Span<byte> pixel, ReadOnlySpan<double> sum, double area, bool straightAlpha)
    {
        if (area <= 0)
        {
            return;
        }

        var alpha = sum[AlphaOffset] / area;
        var divisor = area;
        if (straightAlpha)
        {
            divisor = alpha <= 0 ? 0 : sum[AlphaOffset] / ChannelMaximum;
        }

        for (var channel = 0; channel < AlphaOffset; channel++)
        {
            pixel[channel] = divisor <= 0 ? (byte)0 : (byte)Math.Clamp((sum[channel] / divisor) + Rounding, 0, ChannelMaximum);
        }

        pixel[AlphaOffset] = (byte)Math.Clamp(alpha + Rounding, 0, ChannelMaximum);
    }
}
