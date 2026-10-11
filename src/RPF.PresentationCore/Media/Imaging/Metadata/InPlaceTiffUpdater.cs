// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Rewrites the directory entries of a TIFF file in place without changing its length.</summary>
internal static class InPlaceTiffUpdater
{
    /// <summary>The name of the directory block.</summary>
    private const string DirectoryName = "ifd";

    /// <summary>The maximum number of directories followed.</summary>
    private const int MaxDirectories = 4096;

    /// <summary>The raw item that stores the XMP packet.</summary>
    private const string XmpItem = "{ushort=700}";

    /// <summary>The raw item that stores the IPTC records.</summary>
    private const string IptcItem = "{ushort=33723}";

    /// <summary>Writes new metadata into the existing entries of one directory of the TIFF file in a stream.</summary>
    /// <param name="stream">The writable, seekable stream that holds the file.</param>
    /// <param name="start">The position of the file within the stream.</param>
    /// <param name="frameIndex">The index of the directory.</param>
    /// <param name="edited">The new metadata root block of the frame.</param>
    /// <returns>Whether the new metadata fits the existing space; the stream is unchanged when it does not.</returns>
    internal static bool TrySave(Stream stream, long start, int frameIndex, MetadataNode edited)
    {
        var file = InPlaceStreamFile.Read(stream, start);
        var frames = TiffMetadataReader.ReadFrames(file);
        if (frameIndex >= frames.Count
            || !TryFindDirectory(file, frameIndex, out var offset, out var bigEndian)
            || frames[frameIndex].Values.GetValueOrDefault(DirectoryName) is not MetadataNode before
            || edited.Values.GetValueOrDefault(DirectoryName) is not MetadataNode after)
        {
            return false;
        }

        var result = (byte[])file.Clone();
        if (!new TiffDirectoryPatch(result, bigEndian).Patch(offset, before, after, 0))
        {
            return false;
        }

        var reread = TiffMetadataReader.ReadFrames(result);
        if (reread.Count != frames.Count || !AreEqualIgnoringPackets(reread[frameIndex], edited))
        {
            return false;
        }

        InPlaceStreamFile.Write(stream, start, result);
        return true;
    }

    /// <summary>Finds the offset of a directory in the chain.</summary>
    /// <param name="file">The file.</param>
    /// <param name="frameIndex">The index of the directory.</param>
    /// <param name="offset">The offset of the directory.</param>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>Whether the directory exists.</returns>
    private static bool TryFindDirectory(byte[] file, int frameIndex, out uint offset, out bool bigEndian)
    {
        offset = 0;
        if (!TiffIfdReader.TryReadHeader(file, out bigEndian, out var current))
        {
            return false;
        }

        var visited = new HashSet<uint>();
        for (var index = 0; current != 0 && index < MaxDirectories && visited.Add(current); index++)
        {
            if (TiffIfdReader.ReadDirectory(file, current, bigEndian, DirectoryName, out var next) is null)
            {
                return false;
            }

            if (index == frameIndex)
            {
                offset = current;
                return true;
            }

            current = next;
        }

        return false;
    }

    /// <summary>Compares two frames without the raw packet items that duplicate the parsed XMP and IPTC blocks.</summary>
    /// <param name="left">The first frame root.</param>
    /// <param name="right">The second frame root.</param>
    /// <returns>Whether the frames hold the same metadata.</returns>
    private static bool AreEqualIgnoringPackets(MetadataNode left, MetadataNode right)
    {
        var first = MetadataPadding.WithoutPadding(left);
        var second = MetadataPadding.WithoutPadding(right);
        StripPacket(first, "xmp", XmpItem);
        StripPacket(second, "xmp", XmpItem);
        StripPacket(first, "iptc", IptcItem);
        StripPacket(second, "iptc", IptcItem);
        return MetadataEquality.NodesEqual(first, second);
    }

    /// <summary>Removes a raw packet item from the directory when the parsed block exists in it.</summary>
    /// <param name="root">The frame root.</param>
    /// <param name="block">The name of the parsed block.</param>
    /// <param name="item">The key of the raw item.</param>
    private static void StripPacket(MetadataNode root, string block, string item)
    {
        var directory = root.Values.GetValueOrDefault(DirectoryName) as MetadataNode;
        _ = directory?.Values.ContainsKey(block) == true && directory.Values.Remove(item);
    }
}
