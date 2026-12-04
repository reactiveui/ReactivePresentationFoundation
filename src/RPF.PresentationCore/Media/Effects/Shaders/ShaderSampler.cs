// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Shaders;

/// <summary>Holds one bound texture of a pixel shader and samples it with clamp addressing.</summary>
internal readonly record struct ShaderSampler
{
    /// <summary>The number of bytes of a pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The shift of the red channel in a pixel read as a number.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of the green channel in a pixel read as a number.</summary>
    private const int GreenShift = 8;

    /// <summary>The shift of the alpha channel in a pixel read as a number.</summary>
    private const int AlphaShift = 24;

    /// <summary>The mask of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The factor that converts a byte channel to a float.</summary>
    private const float ByteToFloat = 1F / 255F;

    /// <summary>The offset of a texel centre from its corner.</summary>
    private const float Half = 0.5F;

    /// <summary>The number two as a float, the exponent of the footprint.</summary>
    private const float Two = 2F;

    /// <summary>What a shader reads from a sampler that has no texture, as Direct3D defines it.</summary>
    private static readonly Vector4 Unbound = new(0, 0, 0, 1);

    /// <summary>The premultiplied pixels, each a number whose bytes are blue, green, red and alpha.</summary>
    private readonly uint[]? _texels;

    /// <summary>The levels of the texture, which are built when a shader first reads one.</summary>
    private readonly ShaderMipChain? _mips;

    /// <summary>The width in pixels.</summary>
    private readonly int _width;

    /// <summary>The height in pixels.</summary>
    private readonly int _height;

    /// <summary>Whether neighbouring texels are blended.</summary>
    private readonly bool _bilinear;

    /// <summary>Initializes a new instance of the <see cref="ShaderSampler"/> struct.</summary>
    /// <param name="pixels">The premultiplied pixels in blue, green, red, alpha byte order, or null when nothing is bound.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bilinear">Whether neighbouring texels are blended.</param>
    internal ShaderSampler(byte[]? pixels, int width, int height, bool bilinear)
    {
        var valid = pixels is not null && width > 0 && height > 0 && pixels.Length >= (long)width * height * BytesPerPixel;
        _texels = valid ? CopyTexels(pixels!, width * height) : null;
        _mips = _texels is null ? null : new ShaderMipChain(_texels, width, height);
        _width = width;
        _height = height;
        _bilinear = bilinear;
    }

    /// <summary>Reads the colour at a texture coordinate.</summary>
    /// <param name="u">The horizontal coordinate, from zero at the left edge to one at the right edge.</param>
    /// <param name="v">The vertical coordinate, from zero at the top edge to one at the bottom edge.</param>
    /// <returns>The premultiplied colour as red, green, blue, alpha.</returns>
    internal Vector4 Sample(float u, float v)
    {
        if (_texels is null)
        {
            return Unbound;
        }

        return _bilinear ? SampleBilinear(_texels, _width, _height, u, v) : SampleNearest(_texels, _width, _height, u, v);
    }

    /// <summary>Reads the colour at a texture coordinate from the level of detail a shader asks for; a fractional level blends two levels when the sampler is bilinear.</summary>
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <param name="level">The level of detail, zero for the texture itself; it is limited to the levels that exist.</param>
    /// <returns>The premultiplied colour as red, green, blue, alpha.</returns>
    internal Vector4 SampleLevel(float u, float v, float level)
    {
        if (_mips is null || _texels is null)
        {
            return Unbound;
        }

        if (!(level > 0))
        {
            return Sample(u, v);
        }

        var last = _mips.Count - 1;
        var clamped = Math.Clamp(level, 0, last);
        if (!_bilinear)
        {
            var nearest = _mips.Get(Math.Min(last, (int)MathF.Floor(clamped + Half)));
            return SampleNearest(nearest.Texels, nearest.Width, nearest.Height, u, v);
        }

        var lower = (int)MathF.Floor(clamped);
        var fraction = clamped - lower;
        var near = SampleBilinearLevel(_mips.Get(lower), u, v);
        return fraction <= 0 || lower >= last ? near : Vector4.Lerp(near, SampleBilinearLevel(_mips.Get(lower + 1), u, v), fraction);
    }

    /// <summary>Computes the level of detail that a footprint of gradients selects, as a hardware sampler does.</summary>
    /// <param name="dudx">The change of the horizontal coordinate for a step of one pixel to the right.</param>
    /// <param name="dvdx">The change of the vertical coordinate for a step of one pixel to the right.</param>
    /// <param name="dudy">The change of the horizontal coordinate for a step of one pixel down.</param>
    /// <param name="dvdy">The change of the vertical coordinate for a step of one pixel down.</param>
    /// <returns>The base two logarithm of the larger footprint in texels, or zero when it is smaller than one texel.</returns>
    internal float GetLevelFromGradients(float dudx, float dvdx, float dudy, float dvdy)
    {
        var horizontal = MathF.Sqrt(MathF.Pow(dudx * _width, Two) + MathF.Pow(dvdx * _height, Two));
        var vertical = MathF.Sqrt(MathF.Pow(dudy * _width, Two) + MathF.Pow(dvdy * _height, Two));
        var footprint = Math.Max(horizontal, vertical);
        return footprint > 1 ? MathF.Log2(footprint) : 0;
    }

    /// <summary>Copies the pixels into numbers, which are read faster than separate bytes.</summary>
    /// <param name="pixels">The pixels in byte order.</param>
    /// <param name="count">The number of pixels.</param>
    /// <returns>The pixels as numbers.</returns>
    private static uint[] CopyTexels(byte[] pixels, int count)
    {
        var texels = new uint[count];
        if (BitConverter.IsLittleEndian)
        {
            MemoryMarshal.Cast<byte, uint>(pixels.AsSpan(0, count * BytesPerPixel)).CopyTo(texels);
            return texels;
        }

        for (var i = 0; i < count; i++)
        {
            texels[i] = BinaryPrimitives.ReadUInt32LittleEndian(pixels.AsSpan(i * BytesPerPixel));
        }

        return texels;
    }

    /// <summary>Converts a pixel number to a colour.</summary>
    /// <param name="texel">The pixel.</param>
    /// <returns>The colour as red, green, blue, alpha from zero through one.</returns>
    private static Vector4 ToColor(uint texel) =>
        new Vector4((int)((texel >> RedShift) & ChannelMask), (int)((texel >> GreenShift) & ChannelMask), (int)(texel & ChannelMask), (int)(texel >> AlphaShift)) * ByteToFloat;

    /// <summary>Reads the texel that contains a coordinate.</summary>
    /// <param name="texels">The pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <returns>The colour.</returns>
    private static Vector4 SampleNearest(uint[] texels, int width, int height, float u, float v)
    {
        var x = Math.Clamp((int)MathF.Floor(u * width), 0, width - 1);
        var y = Math.Clamp((int)MathF.Floor(v * height), 0, height - 1);
        return ToColor(texels[(y * width) + x]);
    }

    /// <summary>Blends the four texels around a coordinate in one level.</summary>
    /// <param name="level">The level.</param>
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <returns>The colour.</returns>
    private static Vector4 SampleBilinearLevel(ShaderMipChain.Level level, float u, float v) => SampleBilinear(level.Texels, level.Width, level.Height, u, v);

    /// <summary>Blends the four texels around a coordinate.</summary>
    /// <param name="texels">The pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <returns>The colour.</returns>
    private static Vector4 SampleBilinear(uint[] texels, int width, int height, float u, float v)
    {
        var fx = (u * width) - Half;
        var fy = (v * height) - Half;
        var left = MathF.Floor(fx);
        var top = MathF.Floor(fy);
        var x0 = Math.Clamp((int)left, 0, width - 1);
        var x1 = Math.Clamp((int)left + 1, 0, width - 1);
        var row0 = Math.Clamp((int)top, 0, height - 1) * width;
        var row1 = Math.Clamp((int)top + 1, 0, height - 1) * width;
        var upper = Vector4.Lerp(ToColor(texels[row0 + x0]), ToColor(texels[row0 + x1]), fx - left);
        var lower = Vector4.Lerp(ToColor(texels[row1 + x0]), ToColor(texels[row1 + x1]), fx - left);
        return Vector4.Lerp(upper, lower, fy - top);
    }
}
