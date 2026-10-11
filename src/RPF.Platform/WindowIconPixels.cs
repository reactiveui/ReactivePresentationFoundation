// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Platform;

/// <summary>Reads the pixels of the image a window shows as its icon.</summary>
internal static class WindowIconPixels
{
    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the red byte in a pixel of red, green, blue and alpha bytes.</summary>
    private const int RedOffset = 0;

    /// <summary>The offset of the blue byte in a pixel of red, green, blue and alpha bytes.</summary>
    private const int BlueOffset = 2;

    /// <summary>The largest side of an icon image in pixels.</summary>
    private const int MaximumSide = 1024;

    /// <summary>Reads an image as blue, green, red and alpha bytes with straight alpha.</summary>
    /// <param name="source">The image.</param>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    /// <param name="bgra">Receives the pixels.</param>
    /// <returns>Whether the image is a raster image of a usable size.</returns>
    internal static bool TryRead(ImageSource source, out int width, out int height, out byte[] bgra)
    {
        ArgumentNullException.ThrowIfNull(source);
        width = 0;
        height = 0;
        bgra = [];
        return source switch
        {
            RgbaBitmapSource rgba => TryReadRgba(rgba, out width, out height, out bgra),
            BitmapSource bitmap => TryReadBitmap(bitmap, out width, out height, out bgra),
            _ => false,
        };
    }

    /// <summary>Checks that an image has a usable size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>Whether both sides are positive and not larger than <see cref="MaximumSide"/>.</returns>
    private static bool IsUsable(int width, int height) => width is > 0 and <= MaximumSide && height is > 0 and <= MaximumSide;

    /// <summary>Reads an image of red, green, blue and alpha bytes.</summary>
    /// <param name="source">The image.</param>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    /// <param name="bgra">Receives the pixels.</param>
    /// <returns>Whether the image was read.</returns>
    private static bool TryReadRgba(RgbaBitmapSource source, out int width, out int height, out byte[] bgra)
    {
        width = source.PixelWidth;
        height = source.PixelHeight;
        bgra = [];
        if (!IsUsable(width, height))
        {
            return false;
        }

        bgra = new byte[source.ByteLength];
        source.CopyPixels(bgra);
        for (var offset = 0; offset < bgra.Length; offset += BytesPerPixel)
        {
            (bgra[offset + RedOffset], bgra[offset + BlueOffset]) = (bgra[offset + BlueOffset], bgra[offset + RedOffset]);
        }

        return true;
    }

    /// <summary>Reads a bitmap, decoding its encoded bytes when it has no pixel snapshot.</summary>
    /// <param name="source">The bitmap.</param>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    /// <param name="bgra">Receives the pixels.</param>
    /// <returns>Whether the bitmap was read.</returns>
    private static bool TryReadBitmap(BitmapSource source, out int width, out int height, out byte[] bgra)
    {
        width = source.PixelWidth;
        height = source.PixelHeight;
        bgra = [];
        if (source is IBgraBitmapPixels { HasBgra32Pixels: true } pixels && source.Format != PixelFormats.Pbgra32 && IsUsable(width, height))
        {
            bgra = new byte[checked(width * height * BytesPerPixel)];
            pixels.CopyBgra32Pixels(bgra);
            return true;
        }

        using var data = SKData.CreateCopy(source.GetEncodedBytes());
        using var codec = SKCodec.Create(data);
        if (!IsUsable(codec.Info.Width, codec.Info.Height))
        {
            return false;
        }

        width = codec.Info.Width;
        height = codec.Info.Height;
        using var decoded = SKBitmap.Decode(codec, new(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        if (decoded is null)
        {
            return false;
        }

        bgra = decoded.GetPixelSpan().ToArray();
        return true;
    }
}
