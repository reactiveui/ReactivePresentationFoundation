// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads a sequence of Photoshop image resource blocks, as a JPEG APP13 segment or a TIFF directory stores them, into an <c>irb</c> metadata block.</summary>
internal static class PhotoshopResources
{
    /// <summary>The Photoshop image resource type of IPTC-NAA records.</summary>
    private const ushort IptcResource = 0x0404;

    /// <summary>The size of the length field of a resource name and of the resource number.</summary>
    private const int LengthSize = 2;

    /// <summary>The size of the data size field of a resource.</summary>
    private const int ResourceSizeField = 4;

    /// <summary>The name of the image resource block.</summary>
    private const string ResourceBlock = "irb";

    /// <summary>The name of the IPTC wrapper block.</summary>
    private const string IptcWrapperBlock = "8bimiptc";

    /// <summary>The name of the IPTC block.</summary>
    private const string IptcBlock = "iptc";

    /// <summary>Gets the signature of an image resource block.</summary>
    private static ReadOnlySpan<byte> ResourceSignature => "8BIM"u8;

    /// <summary>Reads the image resources.</summary>
    /// <param name="resources">The sequence of image resource blocks, without a segment signature.</param>
    /// <returns>The <c>irb</c> block with the IPTC, resolution and other resources.</returns>
    internal static MetadataNode ReadBlock(ReadOnlySpan<byte> resources)
    {
        var irb = new MetadataNode { Format = ResourceBlock };
        var position = 0;
        while (TryReadResource(resources, ref position, out var id, out var name, out var data))
        {
            if (id != IptcResource)
            {
                JpegExtraBlocks.AddResource(irb, id, name, data);
            }
            else if (IptcMetadataReader.Read(data) is { } iptc)
            {
                var wrapper = new MetadataNode { Format = IptcWrapperBlock };
                wrapper.AddBlock(IptcBlock, iptc);
                irb.AddBlock(IptcWrapperBlock, wrapper);
            }
        }

        return irb;
    }

    /// <summary>Reads one Photoshop image resource.</summary>
    /// <param name="resources">The sequence of image resource blocks.</param>
    /// <param name="position">The position; advanced past the resource.</param>
    /// <param name="id">The resource identifier.</param>
    /// <param name="name">The Pascal string of the resource.</param>
    /// <param name="data">The resource data.</param>
    /// <returns>Whether a resource was read.</returns>
    private static bool TryReadResource(ReadOnlySpan<byte> resources, ref int position, out ushort id, out ReadOnlySpan<byte> name, out ReadOnlySpan<byte> data)
    {
        id = 0;
        name = default;
        data = default;
        if (position > resources.Length - ResourceSignature.Length - LengthSize - 1 || !resources[position..].StartsWith(ResourceSignature))
        {
            return false;
        }

        var cursor = position + ResourceSignature.Length;
        id = BinaryPrimitives.ReadUInt16BigEndian(resources[cursor..]);
        cursor += LengthSize;
        var nameLength = resources[cursor] + 1;
        name = resources.Slice(cursor + 1, Math.Min(nameLength - 1, resources.Length - cursor - 1));
        cursor += nameLength + (nameLength & 1);
        if (cursor > resources.Length - ResourceSizeField)
        {
            return false;
        }

        var size = BinaryPrimitives.ReadUInt32BigEndian(resources[cursor..]);
        cursor += ResourceSizeField;
        if (size > resources.Length - cursor)
        {
            return false;
        }

        data = resources.Slice(cursor, (int)size);
        position = cursor + (int)size + (int)(size & 1);
        return true;
    }
}
