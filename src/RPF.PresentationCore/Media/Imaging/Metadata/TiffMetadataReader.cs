// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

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

    /// <summary>The tag of the Photoshop image resources.</summary>
    private const ushort ResourcesTag = 34_377;

    /// <summary>The name of the image resource block.</summary>
    private const string ResourcesBlock = "irb";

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
            AttachPackets(ifd, bigEndian);
            root.AddBlock(DirectoryName, ifd);
            frames.Add(root);
            offset = next;
        }

        return frames;
    }

    /// <summary>Parses the XMP and IPTC packets that the directory stores in tags.</summary>
    /// <param name="ifd">The directory block.</param>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    private static void AttachPackets(MetadataNode ifd, bool bigEndian)
    {
        AttachBlock(ifd, XmpBlock, XmpMetadataReader.Read(TryGetBytes(ifd, XmpTag, bigEndian)));
        AttachBlock(ifd, IptcBlock, IptcMetadataReader.Read(TryGetBytes(ifd, IptcTag, bigEndian)));
        var resources = TryGetBytes(ifd, ResourcesTag, bigEndian);
        if (resources.Length == 0 || ifd.Values.ContainsKey(ResourcesBlock))
        {
            return;
        }

        ifd.AddBlock(ResourcesBlock, PhotoshopResources.ReadBlock(resources));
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

    /// <summary>Restores the bytes of a byte stream that a file stores as LONG values.</summary>
    /// <param name="longs">The values as read.</param>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The bytes in file order.</returns>
    private static byte[] LongsToBytes(uint[] longs, bool bigEndian)
    {
        var bytes = new byte[longs.Length * sizeof(uint)];
        for (var i = 0; i < longs.Length; i++)
        {
            var target = bytes.AsSpan(i * sizeof(uint));
            if (bigEndian)
            {
                BinaryPrimitives.WriteUInt32BigEndian(target, longs[i]);
            }
            else
            {
                BinaryPrimitives.WriteUInt32LittleEndian(target, longs[i]);
            }
        }

        return bytes;
    }

    /// <summary>Gets the raw bytes of a byte-oriented tag.</summary>
    /// <param name="ifd">The directory block.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="bigEndian">Whether the file is big-endian, which decides how LONG values map back to bytes.</param>
    /// <returns>The bytes, or an empty array when the tag is absent or not byte data.</returns>
    private static byte[] TryGetBytes(MetadataNode ifd, ushort tag, bool bigEndian) => ifd.Values.GetValueOrDefault(MetadataNode.ItemKey(TagType, tag)) switch
    {
        BitmapMetadataBlob blob => blob.InternalGetBlobValue(),
        byte[] bytes => bytes,
        uint[] longs => LongsToBytes(longs, bigEndian),
        uint single => LongsToBytes([single], bigEndian),
        _ => [],
    };
}
