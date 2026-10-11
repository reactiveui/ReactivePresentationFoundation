// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Native;

/// <summary>Turns the raw bitmaps of a native bitmap, icon or cursor into the pixels of a bitmap source.</summary>
internal static class NativeBitmapComposer
{
    /// <summary>The bytes in one 32 bit pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The bits in one pixel of a bitmap that has an alpha channel.</summary>
    private const int AlphaBitsPerPixel = 32;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The offset of the red byte in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha of an opaque pixel.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>Prepares the pixels of a native bitmap for a bitmap source.</summary>
    /// <param name="pixels">The 32 bit pixels as read from the bitmap. Bitmaps of fewer bits get an opaque alpha channel in place.</param>
    /// <param name="bitsPerPixel">The bits in each pixel of the native bitmap.</param>
    /// <returns>Premultiplied BGRA for a bitmap with an alpha channel, otherwise BGR with an unused fourth byte.</returns>
    internal static PixelFormat PrepareBitmap(byte[] pixels, int bitsPerPixel)
    {
        if (bitsPerPixel == AlphaBitsPerPixel)
        {
            return PixelFormats.Pbgra32;
        }

        MakeOpaque(pixels);
        return PixelFormats.Bgr32;
    }

    /// <summary>Combines the colour bitmap and the mask bitmap of an icon into pixels with straight alpha.</summary>
    /// <param name="color">The colour bitmap read as 32 bit pixels. It is changed in place.</param>
    /// <param name="mask">The mask bitmap read as 32 bit pixels of the same size, where white hides a pixel, or null when the icon has no mask.</param>
    /// <returns>The colour pixels with their alpha channel when it carries any alpha, otherwise with the alpha that the mask gives.</returns>
    internal static byte[] ComposeIcon(byte[] color, byte[]? mask)
    {
        ArgumentNullException.ThrowIfNull(color);
        if (HasAlpha(color))
        {
            return color;
        }

        if (mask is null)
        {
            MakeOpaque(color);
            return color;
        }

        for (var index = 0; index + AlphaOffset < color.Length && index + AlphaOffset < mask.Length; index += BytesPerPixel)
        {
            color[index + AlphaOffset] = mask[index] == 0 ? Opaque : (byte)0;
        }

        return color;
    }

    /// <summary>Builds the pixels of an icon that has only a monochrome bitmap, which holds the AND mask above the XOR image.</summary>
    /// <param name="mask">The bitmap read as 32 bit pixels, twice as high as the icon.</param>
    /// <param name="width">The width of the icon in pixels.</param>
    /// <param name="height">The height of the icon in pixels.</param>
    /// <returns>The pixels with straight alpha. A pixel that the mask hides is transparent, one that the image inverts is opaque white.</returns>
    internal static byte[] ComposeMonochromeIcon(byte[] mask, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(mask);
        var result = new byte[checked(width * height * BytesPerPixel)];
        var rowBytes = width * BytesPerPixel;
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var offset = (row * rowBytes) + (column * BytesPerPixel);
                var hidden = mask[offset] != 0;
                var image = mask[((row + height) * rowBytes) + (column * BytesPerPixel)] != 0;
                var value = image ? Opaque : (byte)0;
                result[offset] = value;
                result[offset + 1] = value;
                result[offset + RedOffset] = value;
                result[offset + AlphaOffset] = hidden && !image ? (byte)0 : Opaque;
            }
        }

        return result;
    }

    /// <summary>Sets the alpha byte of every pixel.</summary>
    /// <param name="pixels">The 32 bit pixels, changed in place.</param>
    private static void MakeOpaque(byte[] pixels)
    {
        for (var index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
        {
            pixels[index] = Opaque;
        }
    }

    /// <summary>Checks whether any pixel has an alpha other than zero.</summary>
    /// <param name="pixels">The 32 bit pixels.</param>
    /// <returns>Whether any pixel has alpha.</returns>
    private static bool HasAlpha(byte[] pixels)
    {
        for (var index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
        {
            if (pixels[index] != 0)
            {
                return true;
            }
        }

        return false;
    }
}
