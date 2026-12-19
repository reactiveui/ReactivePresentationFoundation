// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>The blocks of a frame's metadata that encoders can embed, independent of the container the metadata came from.</summary>
internal sealed class FrameMetadataParts
{
    /// <summary>Gets the primary image file directory with its EXIF, GPS and interoperability sub-directories.</summary>
    internal MetadataNode? Ifd { get; private init; }

    /// <summary>Gets the thumbnail directory of a JPEG file.</summary>
    internal MetadataNode? Thumbnail { get; private init; }

    /// <summary>Gets the XMP block.</summary>
    internal MetadataNode? Xmp { get; private init; }

    /// <summary>Gets the IPTC block.</summary>
    internal MetadataNode? Iptc { get; private init; }

    /// <summary>Gets the Photoshop image resource block of a JPEG or TIFF file.</summary>
    internal MetadataNode? Resources { get; private init; }

    /// <summary>Gets the JFIF block of a JPEG file.</summary>
    internal MetadataNode? Jfif { get; private init; }

    /// <summary>Gets the JPEG comment text.</summary>
    internal string? Comment { get; private init; }

    /// <summary>Gets the PNG root block, or the GIF frame block, when the metadata came from that container.</summary>
    internal MetadataNode? Root { get; private init; }

    /// <summary>Gets a value indicating whether any block can be embedded.</summary>
    internal bool IsEmpty => Ifd is null && Jfif is null && Resources is null && Thumbnail is null && Xmp is null && Iptc is null && Comment is null && Root is null;

    /// <summary>Extracts the embeddable blocks of metadata.</summary>
    /// <param name="metadata">The frame metadata, or null.</param>
    /// <returns>The parts, or null when there is no metadata.</returns>
    internal static FrameMetadataParts? From(BitmapMetadata? metadata) => metadata is null ? null : From(metadata.FormatName, metadata.RootNode);

    /// <summary>Extracts the embeddable blocks of a metadata tree.</summary>
    /// <param name="format">The short name of the metadata format.</param>
    /// <param name="root">The root block.</param>
    /// <returns>The parts, or null when the format has no embeddable blocks.</returns>
    internal static FrameMetadataParts? From(string format, MetadataNode root)
    {
        return format switch
        {
            "jpg" => new FrameMetadataParts
            {
                Ifd = Find(root, "/app1/ifd"),
                Thumbnail = Find(root, "/app1/thumb"),
                Xmp = Find(root, "/xmp"),
                Iptc = Find(root, "/app13/irb/8bimiptc/iptc"),
                Resources = Find(root, "/app13/irb"),
                Jfif = Find(root, "/app0"),
                Comment = FindText(root, "/com/TextEntry"),
            },
            "tiff" or "wmphoto" => new FrameMetadataParts
            {
                Ifd = Find(root, "/ifd"),
                Xmp = Find(root, "/ifd/xmp"),
                Iptc = Find(root, "/ifd/iptc"),
                Resources = Find(root, "/ifd/irb"),
            },
            "png" or "gif" => new FrameMetadataParts { Root = root, Xmp = Find(root, "/xmp") },
            _ => null,
        };
    }

    /// <summary>Finds a block by absolute path.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="path">The path.</param>
    /// <returns>The block, or null when absent or not a block.</returns>
    private static MetadataNode? Find(MetadataNode root, string path) =>
        MetadataQuery.TryResolve(root, MetadataQuery.Split(path), out var value) ? value as MetadataNode : null;

    /// <summary>Finds a text item by absolute path.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="path">The path.</param>
    /// <returns>The text, or null.</returns>
    private static string? FindText(MetadataNode root, string path) =>
        MetadataQuery.TryResolve(root, MetadataQuery.Split(path), out var value) ? value as string : null;
}
