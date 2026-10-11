// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>A premultiplied BGRA image that is sampled bilinearly with clamped edges.</summary>
internal sealed class TextureImage
{
    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the green channel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The largest channel value.</summary>
    private const float ChannelMaximum = 255;

    /// <summary>The offset from a texel centre to its corner.</summary>
    private const float HalfTexel = 0.5F;

    /// <summary>The immutable rows shared with the managed resource.</summary>
    private readonly ReadOnlyMemory<byte> _pixels;

    /// <summary>Initializes a new instance of the <see cref="TextureImage"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="pixels">The tightly packed rows.</param>
    private TextureImage(int width, int height, ReadOnlyMemory<byte> pixels)
    {
        Width = width;
        Height = height;
        _pixels = pixels;
    }

    /// <summary>Gets the width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Gets the bytes the image holds.</summary>
    internal ulong ByteLength => (ulong)_pixels.Length;

    /// <summary>Validates and wraps a managed image.</summary>
    /// <param name="texture">The managed image.</param>
    /// <param name="limit">The largest permitted side.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ViewportStatusException">The image is empty, too large or does not match its size.</exception>
    internal static TextureImage Create(ViewportTextureResource texture, uint limit)
    {
        ViewportStatusException.Require(
            texture.PixelWidth > 0 && texture.PixelHeight > 0 && texture.PixelWidth <= limit && texture.PixelHeight <= limit,
            ViewportStatus.InvalidArgument);
        ViewportStatusException.Require(texture.Pixels.Length == (long)texture.PixelWidth * texture.PixelHeight * BytesPerPixel, ViewportStatus.InvalidArgument);
        return new(texture.PixelWidth, texture.PixelHeight, texture.Pixels);
    }

    /// <summary>Samples the image with linear filtering.</summary>
    /// <param name="uv">The texture coordinates, zero at the top left and one at the bottom right.</param>
    /// <returns>The premultiplied red, green and blue channels and the alpha, each from zero through one.</returns>
    internal Vector4 Sample(Vector2 uv)
    {
        var x = (uv.X * Width) - HalfTexel;
        var y = (uv.Y * Height) - HalfTexel;
        var left = (int)MathF.Floor(x);
        var top = (int)MathF.Floor(y);
        var fx = x - left;
        var fy = y - top;
        var upper = Vector4.Lerp(Texel(left, top), Texel(left + 1, top), fx);
        var lower = Vector4.Lerp(Texel(left, top + 1), Texel(left + 1, top + 1), fx);
        return Vector4.Lerp(upper, lower, fy);
    }

    /// <summary>Reads one pixel, clamping its position into the image.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The premultiplied red, green, blue and alpha channels from zero through one.</returns>
    private Vector4 Texel(int x, int y)
    {
        var offset = ((Math.Clamp(y, 0, Height - 1) * Width) + Math.Clamp(x, 0, Width - 1)) * BytesPerPixel;
        var span = _pixels.Span;
        return new Vector4(span[offset + RedOffset], span[offset + GreenOffset], span[offset], span[offset + AlphaOffset]) / ChannelMaximum;
    }
}
