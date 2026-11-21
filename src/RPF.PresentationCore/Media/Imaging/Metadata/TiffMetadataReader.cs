// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the metadata of every image file directory of a TIFF file without throwing on malformed data.</summary>
internal static class TiffMetadataReader
{
    /// <summary>The maximum number of directories followed.</summary>
    private const int MaxDirectories = 4096;

    /// <summary>The tag of the XMP packet.</summary>
    private const ushort XmpTag = 700;

    /// <summary>The tag of the IPTC-NAA records.</summary>
    private const ushort IptcTag = 33_723;

    /// <summary>The WIC short name of the directory block.</summary>
    private const string DirectoryName = "ifd";

    /// <summary>The identifier type of directory tags.</summary>
    private const string TagType = "ushort";

    /// <summary>The name of the XMP block.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>The name of the IPTC block.</summary>
    private const string IptcBlock = "iptc";

    /// <summary>Reads one root block per directory.</summary>
    /// <param name="tiff">The encoded file.</param>
    /// <returns>The root blocks in directory order.</returns>
    internal static List<MetadataNode> ReadFrames(ReadOnlySpan<byte> tiff)
    {
        var frames = new List<MetadataNode>();
        if (!TiffIfdReader.TryReadHeader(tiff, out var bigEndian, out var offset))
        {
            return frames;
        }

        var visited = new HashSet<uint>();
        while (offset != 0 && frames.Count < MaxDirectories && visited.Add(offset))
        {
            var ifd = TiffIfdReader.ReadDirectory(tiff, offset, bigEndian, DirectoryName, out var next);
            if (ifd is null)
            {
                break;
            }

            var root = new MetadataNode { Format = "tiff" };
            AttachPackets(ifd);
            root.AddBlock(DirectoryName, ifd);
            frames.Add(root);
            offset = next;
        }

        return frames;
    }

    /// <summary>Parses the XMP and IPTC packets that the directory stores in tags.</summary>
    /// <param name="ifd">The directory block.</param>
    private static void AttachPackets(MetadataNode ifd)
    {
        AttachBlock(ifd, XmpBlock, XmpMetadataReader.Read(TryGetBytes(ifd, XmpTag)));
        AttachBlock(ifd, IptcBlock, IptcMetadataReader.Read(TryGetBytes(ifd, IptcTag)));
    }

    /// <summary>Adds a parsed packet to the directory.</summary>
    /// <param name="ifd">The directory block.</param>
    /// <param name="name">The block name.</param>
    /// <param name="block">The parsed block, or null.</param>
    private static void AttachBlock(MetadataNode ifd, string name, MetadataNode? block)
    {
        if (block is null)
        {
            return;
        }

        ifd.AddBlock(name, block);
    }

    /// <summary>Gets the raw bytes of a byte-oriented tag.</summary>
    /// <param name="ifd">The directory block.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>The bytes, or an empty array when the tag is absent or not byte data.</returns>
    private static byte[] TryGetBytes(MetadataNode ifd, ushort tag) => ifd.Values.GetValueOrDefault(MetadataNode.ItemKey(TagType, tag)) switch
    {
        BitmapMetadataBlob blob => blob.InternalGetBlobValue(),
        byte[] bytes => bytes,
        _ => [],
    };
}
