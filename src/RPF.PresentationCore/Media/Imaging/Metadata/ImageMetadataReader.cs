// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Selects the metadata reader for an encoded container.</summary>
internal static class ImageMetadataReader
{
    /// <summary>Reads the metadata root block of every frame.</summary>
    /// <param name="bytes">The encoded container.</param>
    /// <param name="format">The detected container format.</param>
    /// <returns>One root block per frame in container order; empty when the format has no metadata reader.</returns>
    internal static IReadOnlyList<MetadataNode> ReadFrames(ReadOnlySpan<byte> bytes, BitmapContainerFormat format) => format switch
    {
        BitmapContainerFormat.Jpeg => Single(JpegMetadataReader.Read(bytes)),
        BitmapContainerFormat.Png => Single(PngMetadataReader.Read(bytes)),
        BitmapContainerFormat.Tiff => TiffMetadataReader.ReadFrames(bytes),
        BitmapContainerFormat.Wmp => TiffMetadataReader.ReadWmpFrames(bytes),
        BitmapContainerFormat.Gif => GifMetadataReader.TryRead(bytes, out _, out var frames) ? frames : [],
        _ => [],
    };

    /// <summary>Reads the container-level metadata of a GIF file.</summary>
    /// <param name="bytes">The encoded container.</param>
    /// <returns>The container block, or null when the format has no container-level metadata.</returns>
    internal static MetadataNode? ReadGifContainer(ReadOnlySpan<byte> bytes) =>
        GifMetadataReader.TryRead(bytes, out var container, out _) ? container : null;

    /// <summary>Wraps an optional block in a list.</summary>
    /// <param name="node">The block, or null.</param>
    /// <returns>A list with the block, or an empty list.</returns>
    private static IReadOnlyList<MetadataNode> Single(MetadataNode? node) => node is null ? [] : [node];
}
