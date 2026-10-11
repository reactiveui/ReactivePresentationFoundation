// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Media.Imaging;

/// <summary>Applies decode-time crop, rotation and scaling to a decoded bitmap.</summary>
internal static class BitmapDecodeTransform
{
    /// <summary>The byte count of one BGRA32 pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Applies the options in WPF order: crop, rotate, then scale.</summary>
    /// <param name="source">The decoded bitmap.</param>
    /// <param name="sourceRect">The source rectangle, or empty for the whole image.</param>
    /// <param name="rotation">The rotation to apply.</param>
    /// <param name="decodeWidth">The requested pixel width, or zero.</param>
    /// <param name="decodeHeight">The requested pixel height, or zero.</param>
    /// <returns>The transformed bitmap, or the original when no option applies.</returns>
    internal static BitmapSource Apply(BitmapSource source, Int32Rect sourceRect, Rotation rotation, int decodeWidth, int decodeHeight)
    {
        var whole = new Int32Rect(0, 0, source.PixelWidth, source.PixelHeight);
        var rect = sourceRect.IsEmpty || sourceRect.Equals(whole) ? whole : sourceRect;
        if (rect.Equals(whole) && rotation == Rotation.Rotate0 && decodeWidth == 0 && decodeHeight == 0)
        {
            return source;
        }

        var pixels = new byte[checked(source.PixelWidth * source.PixelHeight * BytesPerPixel)];
        ((IBgraBitmapPixels)source).CopyBgra32Pixels(pixels);
        var raster = Crop(new(pixels, source.PixelWidth, source.PixelHeight), rect);
        raster = Rotate(Scale(raster, decodeWidth, decodeHeight), rotation);
        return BitmapSource.CreateBgra32(raster.Pixels, raster.Width, raster.Height, source.DpiX, source.DpiY);
    }

    /// <summary>Gets the size of the bitmap that <see cref="Apply"/> produces, without touching pixels.</summary>
    /// <param name="width">The pixel width of the decoded bitmap.</param>
    /// <param name="height">The pixel height of the decoded bitmap.</param>
    /// <param name="sourceRect">The source rectangle, or empty for the whole image.</param>
    /// <param name="rotation">The rotation to apply.</param>
    /// <param name="decodeWidth">The requested pixel width, or zero.</param>
    /// <param name="decodeHeight">The requested pixel height, or zero.</param>
    /// <returns>The width and height of the result.</returns>
    /// <exception cref="ArgumentException">The source rectangle does not lie within the image.</exception>
    internal static (int Width, int Height) OutputSize(int width, int height, Int32Rect sourceRect, Rotation rotation, int decodeWidth, int decodeHeight)
    {
        var whole = new Int32Rect(0, 0, width, height);
        var rect = sourceRect.IsEmpty || sourceRect.Equals(whole) ? whole : sourceRect;
        ValidateCrop(rect, width, height);
        int scaledWidth = rect.Width;
        int scaledHeight = rect.Height;
        if (decodeWidth != 0 || decodeHeight != 0)
        {
            scaledWidth = decodeWidth != 0 ? decodeWidth : Math.Max(1, (int)((long)rect.Width * decodeHeight / rect.Height));
            scaledHeight = decodeHeight != 0 ? decodeHeight : Math.Max(1, (int)((long)rect.Height * decodeWidth / rect.Width));
        }

        return rotation is Rotation.Rotate90 or Rotation.Rotate270 ? (scaledHeight, scaledWidth) : (scaledWidth, scaledHeight);
    }

    /// <summary>Checks that a crop rectangle lies within an image.</summary>
    /// <param name="rect">The crop rectangle.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    private static void ValidateCrop(Int32Rect rect, int width, int height)
    {
        if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X + rect.Width > width || rect.Y + rect.Height > height)
        {
            throw new ArgumentException("The source rectangle must lie within the image.", nameof(rect));
        }
    }

    /// <summary>Crops a raster.</summary>
    /// <param name="raster">The source.</param>
    /// <param name="rect">The crop rectangle.</param>
    /// <returns>The cropped raster.</returns>
    private static Raster Crop(Raster raster, Int32Rect rect)
    {
        ValidateCrop(rect, raster.Width, raster.Height);
        if (rect.Width == raster.Width && rect.Height == raster.Height)
        {
            return raster;
        }

        var result = new byte[rect.Width * rect.Height * BytesPerPixel];
        for (var row = 0; row < rect.Height; row++)
        {
            Buffer.BlockCopy(raster.Pixels, (((rect.Y + row) * raster.Width) + rect.X) * BytesPerPixel, result, row * rect.Width * BytesPerPixel, rect.Width * BytesPerPixel);
        }

        return new(result, rect.Width, rect.Height);
    }

    /// <summary>Rotates a raster clockwise.</summary>
    /// <param name="raster">The source.</param>
    /// <param name="rotation">The rotation.</param>
    /// <returns>The rotated raster.</returns>
    private static Raster Rotate(Raster raster, Rotation rotation)
    {
        if (rotation == Rotation.Rotate0)
        {
            return raster;
        }

        var swap = rotation != Rotation.Rotate180;
        var newWidth = swap ? raster.Height : raster.Width;
        var newHeight = swap ? raster.Width : raster.Height;
        var result = new byte[raster.Pixels.Length];
        for (var y = 0; y < raster.Height; y++)
        {
            for (var x = 0; x < raster.Width; x++)
            {
                var (nx, ny) = rotation switch
                {
                    Rotation.Rotate90 => (raster.Height - 1 - y, x),
                    Rotation.Rotate180 => (raster.Width - 1 - x, raster.Height - 1 - y),
                    _ => (y, raster.Width - 1 - x),
                };
                Buffer.BlockCopy(raster.Pixels, ((y * raster.Width) + x) * BytesPerPixel, result, ((ny * newWidth) + nx) * BytesPerPixel, BytesPerPixel);
            }
        }

        return new(result, newWidth, newHeight);
    }

    /// <summary>Scales a raster with nearest-neighbour sampling, keeping the aspect ratio when one size is zero.</summary>
    /// <param name="raster">The source.</param>
    /// <param name="decodeWidth">The requested width, or zero.</param>
    /// <param name="decodeHeight">The requested height, or zero.</param>
    /// <returns>The scaled raster.</returns>
    private static Raster Scale(Raster raster, int decodeWidth, int decodeHeight)
    {
        if (decodeWidth == 0 && decodeHeight == 0)
        {
            return raster;
        }

        var targetWidth = decodeWidth != 0 ? decodeWidth : Math.Max(1, (int)((long)raster.Width * decodeHeight / raster.Height));
        var targetHeight = decodeHeight != 0 ? decodeHeight : Math.Max(1, (int)((long)raster.Height * decodeWidth / raster.Width));
        var result = new byte[checked(targetWidth * targetHeight * BytesPerPixel)];
        for (var y = 0; y < targetHeight; y++)
        {
            var sy = Math.Min(raster.Height - 1, (int)((long)y * raster.Height / targetHeight));
            for (var x = 0; x < targetWidth; x++)
            {
                var sx = Math.Min(raster.Width - 1, (int)((long)x * raster.Width / targetWidth));
                Buffer.BlockCopy(raster.Pixels, ((sy * raster.Width) + sx) * BytesPerPixel, result, ((y * targetWidth) + x) * BytesPerPixel, BytesPerPixel);
            }
        }

        return new(result, targetWidth, targetHeight);
    }

    /// <summary>Holds tightly packed BGRA pixels with their size.</summary>
    /// <param name="Pixels">The pixels.</param>
    /// <param name="Width">The pixel width.</param>
    /// <param name="Height">The pixel height.</param>
    private readonly record struct Raster(byte[] Pixels, int Width, int Height);
}
