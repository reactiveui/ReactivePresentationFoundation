// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace System.Windows.Media.Imaging;

/// <summary>Reduces a BGRA frame to at most 256 palette entries.</summary>
internal sealed class GifPalette
{
    /// <summary>The largest number of exact colors that still leaves room for transparency.</summary>
    private const int MaximumExactColors = 255;

    /// <summary>The alpha below which a pixel is transparent.</summary>
    private const byte TransparencyThreshold = 128;

    /// <summary>The number of red levels in the fallback cube.</summary>
    private const int RedLevels = 6;

    /// <summary>The number of green levels in the fallback cube.</summary>
    private const int GreenLevels = 7;

    /// <summary>The number of blue levels in the fallback cube.</summary>
    private const int BlueLevels = 6;

    /// <summary>The number of channels in a palette entry.</summary>
    private const int Channels = 3;

    /// <summary>The index of the last color channel.</summary>
    private const int ChannelsMinusOne = 2;

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The bits in a color channel.</summary>
    private const int BitsPerChannel = 8;

    /// <summary>The maximum channel value.</summary>
    private const int ChannelMaximum = 255;

    /// <summary>The half step used for rounding.</summary>
    private const int Rounding = 127;

    /// <summary>The smallest legal table size.</summary>
    private const int MinimumTableSize = 2;

    /// <summary>Initializes a new instance of the <see cref="GifPalette"/> class.</summary>
    /// <param name="frame">The frame to index.</param>
    internal GifPalette(EncoderFrame frame)
    {
        Indices = new byte[frame.Width * frame.Height];
        List<int> colors = [];
        var transparent = IndexExactly(frame, colors) ?? IndexByCube(frame, colors);
        if (transparent)
        {
            TransparentIndex = colors.Count;
            colors.Add(0);
            ApplyTransparency(frame);
        }

        var tableSize = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(MinimumTableSize, colors.Count));
        Table = new byte[tableSize * Channels];
        for (var i = 0; i < colors.Count; i++)
        {
            Table[i * Channels] = (byte)(colors[i] >> (BitsPerChannel * ChannelsMinusOne));
            Table[(i * Channels) + 1] = (byte)(colors[i] >> BitsPerChannel);
            Table[(i * Channels) + ChannelsMinusOne] = (byte)colors[i];
        }

        TableBits = BitOperations.Log2((uint)tableSize);
    }

    /// <summary>Gets the palette index of transparent pixels, or negative one.</summary>
    internal int TransparentIndex { get; } = -1;

    /// <summary>Gets the palette indices in row order.</summary>
    internal byte[] Indices { get; }

    /// <summary>Gets the RGB color table, padded to a power of two entries.</summary>
    internal byte[] Table { get; }

    /// <summary>Gets log2 of the number of table entries.</summary>
    internal int TableBits { get; }

    /// <summary>Packs three channels into an RGB value.</summary>
    /// <param name="r">The red channel.</param>
    /// <param name="g">The green channel.</param>
    /// <param name="b">The blue channel.</param>
    /// <returns>The packed color.</returns>
    private static int Pack(int r, int g, int b) => (r << (BitsPerChannel * ChannelsMinusOne)) | (g << BitsPerChannel) | b;

    /// <summary>Quantizes a channel to a number of evenly spaced levels.</summary>
    /// <param name="value">The channel value.</param>
    /// <param name="levels">The number of levels.</param>
    /// <returns>The level index.</returns>
    private static int Level(int value, int levels) => ((value * (levels - 1)) + Rounding) / ChannelMaximum;

    /// <summary>Expands a level index to a channel value.</summary>
    /// <param name="level">The level index.</param>
    /// <param name="levels">The number of levels.</param>
    /// <returns>The channel value.</returns>
    private static int Expand(int level, int levels) => (level * ChannelMaximum) / (levels - 1);

    /// <summary>Indexes by exact color when the frame has few enough colors.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="colors">Receives the palette.</param>
    /// <returns>Whether transparency is present, or null when the frame has too many colors.</returns>
    private bool? IndexExactly(EncoderFrame frame, List<int> colors)
    {
        Dictionary<int, byte> map = [];
        var transparent = false;
        var pixels = frame.Pixels;
        for (var i = 0; i < pixels.Length; i += EncoderFrame.BytesPerPixel)
        {
            if (pixels[i + AlphaOffset] < TransparencyThreshold)
            {
                transparent = true;
                continue;
            }

            var color = Pack(pixels[i + RedOffset], pixels[i + GreenOffset], pixels[i]);
            if (map.ContainsKey(color))
            {
                continue;
            }

            if (map.Count == MaximumExactColors)
            {
                return null;
            }

            map[color] = (byte)map.Count;
            colors.Add(color);
        }

        for (var i = 0; i < Indices.Length; i++)
        {
            var offset = i * EncoderFrame.BytesPerPixel;
            Indices[i] = pixels[offset + AlphaOffset] < TransparencyThreshold ? (byte)0 : map[Pack(pixels[offset + RedOffset], pixels[offset + GreenOffset], pixels[offset])];
        }

        return transparent;
    }

    /// <summary>Indexes against a fixed color cube.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="colors">Receives the palette.</param>
    /// <returns>Whether transparency is present.</returns>
    private bool IndexByCube(EncoderFrame frame, List<int> colors)
    {
        colors.Clear();
        for (var r = 0; r < RedLevels; r++)
        {
            for (var g = 0; g < GreenLevels; g++)
            {
                for (var b = 0; b < BlueLevels; b++)
                {
                    colors.Add(Pack(Expand(r, RedLevels), Expand(g, GreenLevels), Expand(b, BlueLevels)));
                }
            }
        }

        var transparent = false;
        var pixels = frame.Pixels;
        for (var i = 0; i < Indices.Length; i++)
        {
            var offset = i * EncoderFrame.BytesPerPixel;
            transparent |= pixels[offset + AlphaOffset] < TransparencyThreshold;
            var r = Level(pixels[offset + RedOffset], RedLevels);
            var g = Level(pixels[offset + GreenOffset], GreenLevels);
            Indices[i] = (byte)((((r * GreenLevels) + g) * BlueLevels) + Level(pixels[offset], BlueLevels));
        }

        return transparent;
    }

    /// <summary>Points transparent pixels at the transparent palette entry.</summary>
    /// <param name="frame">The frame.</param>
    private void ApplyTransparency(EncoderFrame frame)
    {
        for (var i = 0; i < Indices.Length; i++)
        {
            if (frame.Pixels[(i * EncoderFrame.BytesPerPixel) + AlphaOffset] < TransparencyThreshold)
            {
                Indices[i] = (byte)TransparentIndex;
            }
        }
    }
}
