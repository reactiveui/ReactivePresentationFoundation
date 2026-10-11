// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns an immutable premultiplied BGRA image that a material layer samples through the mesh texture coordinates.</summary>
public sealed class ViewportTextureResource
{
    /// <summary>The immutable top-first premultiplied BGRA rows.</summary>
    private readonly byte[] _pixels;

    /// <summary>Initializes a new instance of the <see cref="ViewportTextureResource"/> class.</summary>
    /// <param name="id">The stable texture identity.</param>
    /// <param name="revision">The independent texture revision.</param>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="pixels">The tightly packed premultiplied BGRA rows, which the resource takes over.</param>
    internal ViewportTextureResource(ulong id, ulong revision, int pixelWidth, int pixelHeight, byte[] pixels)
    {
        Id = id;
        Revision = revision;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        _pixels = pixels;
    }

    /// <summary>Gets the stable managed texture identity.</summary>
    public ulong Id { get; }

    /// <summary>Gets the independent texture revision.</summary>
    public ulong Revision { get; }

    /// <summary>Gets the width in pixels.</summary>
    public int PixelWidth { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int PixelHeight { get; }

    /// <summary>Gets the immutable tightly packed premultiplied BGRA rows, top row first.</summary>
    public ReadOnlyMemory<byte> Pixels => _pixels;
}
