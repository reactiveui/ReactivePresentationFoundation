// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Captures immutable input for WPF-style indexed palette conversion.</summary>
internal sealed class IndexedDitherSource : IPackedDitherSource
{
    /// <summary>The source BGRA pixels.</summary>
    private readonly byte[] _pixels;

    /// <summary>The palette colors as ARGB bytes.</summary>
    private readonly uint[] _palette;

    /// <summary>The source width.</summary>
    private readonly int _width;

    /// <summary>The source height.</summary>
    private readonly int _height;

    /// <summary>The output bits per pixel.</summary>
    private readonly int _bits;

    /// <summary>The alpha cutoff.</summary>
    private readonly int _alphaThreshold;

    /// <summary>The palette index used for transparent black.</summary>
    private readonly int _transparentIndex;

    /// <summary>The cached full-image conversion.</summary>
    private readonly byte[] _fullImage;

    /// <summary>Initializes a new instance of the <see cref="IndexedDitherSource"/> class.</summary>
    /// <param name="pixels">Owned source BGRA pixels.</param>
    /// <param name="width">The image width.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <param name="bits">The output bits per pixel.</param>
    /// <param name="palette">The resolved destination palette.</param>
    internal IndexedDitherSource(byte[] pixels, int width, double alphaThreshold, int bits, BitmapPalette palette)
    {
        const int Channels = 4;
        const int RedShift = 16;
        const int GreenShift = 8;
        const int AlphaShift = 24;
        _pixels = pixels;
        _width = width;
        _height = pixels.Length / (width * Channels);
        _bits = bits;
        _alphaThreshold = GrayBitmapConversion.AlphaThresholdByte(alphaThreshold);
        _palette = new uint[palette.Colors.Count];
        for (int i = 0; i < _palette.Length; i++)
        {
            Color color = palette.Colors[i];
            _palette[i] = ((uint)color.A << AlphaShift) | ((uint)color.R << RedShift) | ((uint)color.G << GreenShift) | color.B;
        }

        _transparentIndex = FindNearest(0, 0, 0, 0);
        _fullImage = Dither(new(0, 0, _width, _height));
    }

    /// <inheritdoc/>
    byte[] IPackedDitherSource.Convert(Int32Rect region, int bits) =>
        region.X == 0 && region.Y == 0 && region.Width == _width && region.Height == _height && bits == _bits
            ? _fullImage
            : Dither(region);

    /// <summary>Converts a rectangle using WPF's row-dependent diffusion context.</summary>
    /// <param name="region">The requested source rectangle.</param>
    /// <returns>Packed palette indices.</returns>
    private byte[] Dither(Int32Rect region)
    {
        const int BitsPerByte = 8;
        const int Components = 3;
        const int LookupSize = 4096;
        int width = region.Width;
        int stride = checked((int)((((long)width * _bits) + BitsPerByte - 1) / BitsPerByte));
        byte[] output = new byte[checked(stride * region.Height)];
        int[] current = new int[checked(width * Components)];
        int[] next = new int[current.Length];
        ushort[] lookup = new ushort[LookupSize];
        for (int y = 0; y < region.Y + region.Height; y++)
        {
            DitherRow(region, y, current, next, output, stride, lookup);
            (current, next) = (next, current);
            Array.Clear(next);
        }

        return output;
    }

    /// <summary>Processes one row of the rectangle's diffusion context.</summary>
    /// <param name="region">The output region.</param>
    /// <param name="y">The source row.</param>
    /// <param name="current">Current-row errors.</param>
    /// <param name="next">Next-row errors.</param>
    /// <param name="output">Packed output rows.</param>
    /// <param name="stride">The output row length.</param>
    /// <param name="lookup">The per-copy quantized palette lookup cache.</param>
    private void DitherRow(Int32Rect region, int y, int[] current, int[] next, byte[] output, int stride, ushort[] lookup)
    {
        const int Channels = 4;
        const int Components = 3;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BitsPerByte = 8;
        int width = region.Width;
        int direction = (y & 1) == 0 ? -1 : 1;
        int start = y < region.Y ? 0 : region.X;
        for (int x = direction < 0 ? width - 1 : 0; (uint)x < (uint)width; x += direction)
        {
            int source = ((y * _width) + start + x) * Channels;
            int errorIndex = x * Components;
            int blue = Math.Clamp(_pixels[source] + (current[errorIndex] >> 4), 0, byte.MaxValue);
            int green = Math.Clamp(_pixels[source + 1] + (current[errorIndex + 1] >> 4), 0, byte.MaxValue);
            int red = Math.Clamp(_pixels[source + RedOffset] + (current[errorIndex + RedOffset] >> 4), 0, byte.MaxValue);
            int nearest = FindCachedNearest(red, green, blue, lookup);
            IndexedDitherMath.SpreadColorError(x, width, direction, current, next, (blue, green, red), _palette[nearest]);
            if (y >= region.Y)
            {
                int index = _pixels[source + AlphaOffset] < _alphaThreshold ? _transparentIndex : nearest;
                int bit = x * _bits;
                output[((y - region.Y) * stride) + (bit / BitsPerByte)] |= (byte)(index << (BitsPerByte - _bits - (bit % BitsPerByte)));
            }
        }
    }

    /// <summary>Finds or caches the nearest entry for a quantized opaque RGB color.</summary>
    /// <param name="red">The corrected red channel.</param>
    /// <param name="green">The corrected green channel.</param>
    /// <param name="blue">The corrected blue channel.</param>
    /// <param name="lookup">The per-copy lookup cache.</param>
    /// <returns>The closest palette index.</returns>
    private int FindCachedNearest(int red, int green, int blue, ushort[] lookup)
    {
        const int NibbleShift = 4;
        const int RedShift = 8;
        int key = ((red >> NibbleShift) << RedShift) | ((green >> NibbleShift) << NibbleShift) | (blue >> NibbleShift);
        int cached = lookup[key];
        if (cached != 0)
        {
            return cached - 1;
        }

        int result = FindNearest(red, green, blue, byte.MaxValue);
        lookup[key] = (ushort)(result + 1);
        return result;
    }

    /// <summary>Finds the nearest palette entry using WPF's quantized RGB lookup.</summary>
    /// <param name="red">The corrected red channel.</param>
    /// <param name="green">The corrected green channel.</param>
    /// <param name="blue">The corrected blue channel.</param>
    /// <param name="alpha">The lookup alpha channel.</param>
    /// <returns>The first closest palette index.</returns>
    private int FindNearest(int red, int green, int blue, int alpha)
    {
        const int NibbleShift = 4;
        const int Scale = 17;
        const int GreenShift = 8;
        const int RedShift = 16;
        const int AlphaShift = 24;
        red = (red >> NibbleShift) * Scale;
        green = (green >> NibbleShift) * Scale;
        blue = (blue >> NibbleShift) * Scale;
        int best = 0;
        int bestDistance = int.MaxValue;
        for (int i = 0; i < _palette.Length; i++)
        {
            uint color = _palette[i];
            int dr = red - (byte)(color >> RedShift);
            int dg = green - (byte)(color >> GreenShift);
            int db = blue - (byte)color;
            int da = alpha - (byte)(color >> AlphaShift);
            int distance = (dr * dr) + (dg * dg) + (db * db) + (da * da);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }
}
