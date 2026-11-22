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

    /// <summary>What a shader reads from a sampler that has no texture, as Direct3D defines it.</summary>
    private static readonly Vector4 Unbound = new(0, 0, 0, 1);

    /// <summary>The premultiplied pixels, each a number whose bytes are blue, green, red and alpha.</summary>
    private readonly uint[]? _texels;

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

        return _bilinear ? SampleBilinear(_texels, u, v) : SampleNearest(_texels, u, v);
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
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <returns>The colour.</returns>
    private Vector4 SampleNearest(uint[] texels, float u, float v)
    {
        var x = Math.Clamp((int)MathF.Floor(u * _width), 0, _width - 1);
        var y = Math.Clamp((int)MathF.Floor(v * _height), 0, _height - 1);
        return ToColor(texels[(y * _width) + x]);
    }

    /// <summary>Blends the four texels around a coordinate.</summary>
    /// <param name="texels">The pixels.</param>
    /// <param name="u">The horizontal coordinate.</param>
    /// <param name="v">The vertical coordinate.</param>
    /// <returns>The colour.</returns>
    private Vector4 SampleBilinear(uint[] texels, float u, float v)
    {
        var fx = (u * _width) - Half;
        var fy = (v * _height) - Half;
        var left = MathF.Floor(fx);
        var top = MathF.Floor(fy);
        var x0 = Math.Clamp((int)left, 0, _width - 1);
        var x1 = Math.Clamp((int)left + 1, 0, _width - 1);
        var row0 = Math.Clamp((int)top, 0, _height - 1) * _width;
        var row1 = Math.Clamp((int)top + 1, 0, _height - 1) * _width;
        var upper = Vector4.Lerp(ToColor(texels[row0 + x0]), ToColor(texels[row0 + x1]), fx - left);
        var lower = Vector4.Lerp(ToColor(texels[row1 + x0]), ToColor(texels[row1 + x1]), fx - left);
        return Vector4.Lerp(upper, lower, fy - top);
    }
}
