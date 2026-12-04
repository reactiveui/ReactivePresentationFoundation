// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Holds the pixels of a sampler texture and, once a shader asks for one, the smaller levels that halve it down to one pixel.</summary>
internal sealed class ShaderMipChain
{
    /// <summary>The mask of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The number of channels of a pixel.</summary>
    private const int ChannelCount = 4;

    /// <summary>The number of bits of a channel.</summary>
    private const int ChannelBits = 8;

    /// <summary>The factor by which a level is smaller than the one before it, in each direction.</summary>
    private const int Reduction = 2;

    /// <summary>The number of pixels the box filter averages.</summary>
    private const uint BoxPixels = 4;

    /// <summary>The half of the number of pixels the box filter averages, which rounds the average.</summary>
    private const uint BoxRounding = 2;

    /// <summary>The gate that serializes building the levels, because rows of one surface run on several threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The pixels of the first level.</summary>
    private readonly uint[] _first;

    /// <summary>The width of the first level.</summary>
    private readonly int _width;

    /// <summary>The height of the first level.</summary>
    private readonly int _height;

    /// <summary>The levels, built on first use; the first one is the texture.</summary>
    private Level[]? _levels;

    /// <summary>Initializes a new instance of the <see cref="ShaderMipChain"/> class.</summary>
    /// <param name="texels">The pixels of the first level.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal ShaderMipChain(uint[] texels, int width, int height)
    {
        _first = texels;
        _width = width;
        _height = height;
    }

    /// <summary>Gets the number of levels, which is one more than the base two logarithm of the larger side.</summary>
    internal int Count => GetLevels().Length;

    /// <summary>Gets one level.</summary>
    /// <param name="index">The level, from zero for the texture itself.</param>
    /// <returns>The level.</returns>
    internal Level Get(int index) => GetLevels()[index];

    /// <summary>Halves a level.</summary>
    /// <param name="source">The larger level.</param>
    /// <returns>The level that averages each block of two by two pixels.</returns>
    private static Level Reduce(Level source)
    {
        var width = Math.Max(1, source.Width >> 1);
        var height = Math.Max(1, source.Height >> 1);
        var texels = new uint[width * height];
        for (var y = 0; y < height; y++)
        {
            var row0 = Math.Min(y * Reduction, source.Height - 1) * source.Width;
            var row1 = Math.Min((y * Reduction) + 1, source.Height - 1) * source.Width;
            for (var x = 0; x < width; x++)
            {
                var x0 = Math.Min(x * Reduction, source.Width - 1);
                var x1 = Math.Min((x * Reduction) + 1, source.Width - 1);
                texels[(y * width) + x] = Average(source.Texels[row0 + x0], source.Texels[row0 + x1], source.Texels[row1 + x0], source.Texels[row1 + x1]);
            }
        }

        return new(texels, width, height);
    }

    /// <summary>Averages four pixels channel by channel with rounding.</summary>
    /// <param name="a">The first pixel.</param>
    /// <param name="b">The second pixel.</param>
    /// <param name="c">The third pixel.</param>
    /// <param name="d">The fourth pixel.</param>
    /// <returns>The average.</returns>
    private static uint Average(uint a, uint b, uint c, uint d)
    {
        uint result = 0;
        for (var channel = 0; channel < ChannelCount; channel++)
        {
            var shift = channel * ChannelBits;
            var sum = ((a >> shift) & ChannelMask) + ((b >> shift) & ChannelMask) + ((c >> shift) & ChannelMask) + ((d >> shift) & ChannelMask);
            result |= ((sum + BoxRounding) / BoxPixels) << shift;
        }

        return result;
    }

    /// <summary>Gets the levels, building them on first use.</summary>
    /// <returns>The levels.</returns>
    private Level[] GetLevels()
    {
        var levels = Volatile.Read(ref _levels);
        if (levels is not null)
        {
            return levels;
        }

        lock (_gate)
        {
            levels = _levels;
            if (levels is null)
            {
                levels = Build();
                Volatile.Write(ref _levels, levels);
            }

            return levels;
        }
    }

    /// <summary>Builds every level with a two by two box filter.</summary>
    /// <returns>The levels.</returns>
    private Level[] Build()
    {
        var count = 1;
        for (var side = Math.Max(_width, _height); side > 1; side >>= 1)
        {
            count++;
        }

        var levels = new Level[count];
        levels[0] = new(_first, _width, _height);
        for (var index = 1; index < count; index++)
        {
            levels[index] = Reduce(levels[index - 1]);
        }

        return levels;
    }

    /// <summary>One level of a texture.</summary>
    /// <param name="Texels">The pixels, each a number whose bytes are blue, green, red and alpha.</param>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    internal readonly record struct Level(uint[] Texels, int Width, int Height);
}
