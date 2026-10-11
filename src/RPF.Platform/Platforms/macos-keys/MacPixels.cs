// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Converts the pixels of an image to the layout that Core Graphics draws.</summary>
internal static class MacPixels
{
    /// <summary>The bytes in one pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The largest value of a colour component.</summary>
    private const int MaximumComponent = 255;

    /// <summary>The offset of the green component in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red component in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha component in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Multiplies the colour of each pixel with its alpha.</summary>
    /// <param name="bgra">The pixels with straight alpha, four bytes each in the order blue, green, red, alpha.</param>
    /// <returns>New pixels with premultiplied alpha. A trailing partial pixel is dropped.</returns>
    internal static byte[] Premultiply(ReadOnlySpan<byte> bgra)
    {
        var pixels = new byte[bgra.Length - (bgra.Length % BytesPerPixel)];
        for (var offset = 0; offset < pixels.Length; offset += BytesPerPixel)
        {
            var alpha = bgra[offset + AlphaOffset];
            pixels[offset] = (byte)(bgra[offset] * alpha / MaximumComponent);
            pixels[offset + GreenOffset] = (byte)(bgra[offset + GreenOffset] * alpha / MaximumComponent);
            pixels[offset + RedOffset] = (byte)(bgra[offset + RedOffset] * alpha / MaximumComponent);
            pixels[offset + AlphaOffset] = alpha;
        }

        return pixels;
    }

    /// <summary>Divides the colour of each pixel by its alpha, which undoes <see cref="Premultiply"/>.</summary>
    /// <param name="premultiplied">The pixels with premultiplied alpha, four bytes each in the order blue, green, red, alpha.</param>
    /// <returns>New pixels with straight alpha. A trailing partial pixel is dropped.</returns>
    internal static byte[] Unpremultiply(ReadOnlySpan<byte> premultiplied)
    {
        var pixels = new byte[premultiplied.Length - (premultiplied.Length % BytesPerPixel)];
        for (var offset = 0; offset < pixels.Length; offset += BytesPerPixel)
        {
            var alpha = premultiplied[offset + AlphaOffset];
            pixels[offset + AlphaOffset] = alpha;
            if (alpha == 0)
            {
                continue;
            }

            for (var channel = 0; channel < AlphaOffset; channel++)
            {
                pixels[offset + channel] = (byte)Math.Min(MaximumComponent, premultiplied[offset + channel] * MaximumComponent / alpha);
            }
        }

        return pixels;
    }
}
