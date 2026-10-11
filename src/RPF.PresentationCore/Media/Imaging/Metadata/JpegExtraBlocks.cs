// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Builds the JFIF, quantization table and Photoshop resource blocks of a JPEG file that the Windows Imaging Component documents.</summary>
internal static class JpegExtraBlocks
{
    /// <summary>The Photoshop image resource number of the resolution information.</summary>
    internal const ushort ResolutionResource = 0x03ED;

    /// <summary>The upper half of the identifier of a Photoshop image resource: the signature 8BIM shifted past the resource number.</summary>
    private const ulong ResourceIdentifierBase = 0x3842494D0000;

    /// <summary>The identifier type of IRB entries.</summary>
    private const string ResourceType = "ulonglong";

    /// <summary>The size of the JFIF fields before the thumbnail: version, units, densities and thumbnail size.</summary>
    private const int JfifFieldsSize = 9;

    /// <summary>The size of the quantization table of 8-bit entries.</summary>
    private const int TableSize = 64;

    /// <summary>The size of the resolution information of a Photoshop resource.</summary>
    private const int ResolutionSize = 16;

    /// <summary>The offset of the vertical resolution within the resolution information.</summary>
    private const int VerticalOffset = 8;

    /// <summary>The offset of the unit of the horizontal resolution within the resolution information.</summary>
    private const int HorizontalUnitOffset = 4;

    /// <summary>The offset of the width unit within the resolution information.</summary>
    private const int WidthUnitOffset = 6;

    /// <summary>The offset of the unit of the vertical resolution within the resolution information.</summary>
    private const int VerticalUnitOffset = 12;

    /// <summary>The offset of the height unit within the resolution information.</summary>
    private const int HeightUnitOffset = 14;

    /// <summary>The maximum number of unrecognized image resources kept.</summary>
    private const int MaxResources = 256;

    /// <summary>The number of bytes of one thumbnail pixel.</summary>
    private const int ThumbnailPixelSize = 3;

    /// <summary>The mask of the table identifier in the first byte of a quantization table.</summary>
    private const int TableIdMask = 0x0F;

    /// <summary>The shift of the precision in the first byte of a quantization table.</summary>
    private const int PrecisionShift = 4;

    /// <summary>The offset of the version within the JFIF segment.</summary>
    private const int VersionOffset = 5;

    /// <summary>The item number of the JFIF version.</summary>
    private const int VersionItem = 0;

    /// <summary>The item number of the density units.</summary>
    private const int UnitsItem = 1;

    /// <summary>The item number of the horizontal density.</summary>
    private const int DpiXItem = 2;

    /// <summary>The item number of the vertical density.</summary>
    private const int DpiYItem = 3;

    /// <summary>The item number of the thumbnail width.</summary>
    private const int ThumbnailWidthItem = 4;

    /// <summary>The item number of the thumbnail height.</summary>
    private const int ThumbnailHeightItem = 5;

    /// <summary>The item number of the thumbnail pixels.</summary>
    private const int ThumbnailDataItem = 6;

    /// <summary>The offset of the density units within the JFIF fields.</summary>
    private const int UnitsOffset = 2;

    /// <summary>The offset of the horizontal density within the JFIF fields.</summary>
    private const int DensityXOffset = 3;

    /// <summary>The offset of the vertical density within the JFIF fields.</summary>
    private const int DensityYOffset = 5;

    /// <summary>The offset of the thumbnail width within the JFIF fields.</summary>
    private const int ThumbnailWidthOffset = 7;

    /// <summary>The offset of the thumbnail height within the JFIF fields.</summary>
    private const int ThumbnailHeightOffset = 8;

    /// <summary>Gets the signature of a JFIF segment.</summary>
    private static ReadOnlySpan<byte> JfifSignature => "JFIF\0"u8;

    /// <summary>Adds an APP0 segment as an <c>app0</c> block, with the JFIF fields when the segment is a JFIF segment.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="payload">The segment payload.</param>
    internal static void AddJfif(MetadataNode root, ReadOnlySpan<byte> payload)
    {
        var block = new MetadataNode();
        if (payload.StartsWith(JfifSignature) && payload.Length >= VersionOffset + JfifFieldsSize)
        {
            var fields = payload[VersionOffset..];
            block.Values.Add(ItemKey(VersionItem), BinaryPrimitives.ReadUInt16BigEndian(fields));
            block.Values.Add(ItemKey(UnitsItem), fields[UnitsOffset]);
            block.Values.Add(ItemKey(DpiXItem), BinaryPrimitives.ReadUInt16BigEndian(fields[DensityXOffset..]));
            block.Values.Add(ItemKey(DpiYItem), BinaryPrimitives.ReadUInt16BigEndian(fields[DensityYOffset..]));
            block.Values.Add(ItemKey(ThumbnailWidthItem), fields[ThumbnailWidthOffset]);
            block.Values.Add(ItemKey(ThumbnailHeightItem), fields[ThumbnailHeightOffset]);
            var thumbnail = fields[ThumbnailWidthOffset] * fields[ThumbnailHeightOffset] * ThumbnailPixelSize;
            if (thumbnail > 0 && payload.Length >= VersionOffset + JfifFieldsSize + thumbnail)
            {
                block.Values.Add(ItemKey(ThumbnailDataItem), new BitmapMetadataBlob(fields.Slice(JfifFieldsSize, thumbnail).ToArray()));
            }
        }

        root.AddBlock("app0", block);
    }

    /// <summary>Adds the 8-bit quantization tables of a DQT segment as <c>luminance</c> and <c>chrominance</c> blocks.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="payload">The segment payload: tables of an identifier byte and 64 entries.</param>
    internal static void AddQuantization(MetadataNode root, ReadOnlySpan<byte> payload)
    {
        while (payload.Length > TableSize)
        {
            var precision = payload[0] >> PrecisionShift;
            if (precision != 0)
            {
                return;
            }

            var name = (payload[0] & TableIdMask) switch
            {
                0 => "luminance",
                1 => "chrominance",
                _ => null,
            };
            if (name is not null && !root.Values.ContainsKey(name))
            {
                var block = new MetadataNode { Format = name };
                block.Values.Add("TableEntry", payload.Slice(1, TableSize).ToArray());
                root.AddBlock(name, block);
            }

            payload = payload[(1 + TableSize)..];
        }
    }

    /// <summary>Adds a Photoshop image resource other than the IPTC records to the resource block.</summary>
    /// <param name="irb">The resource block.</param>
    /// <param name="id">The resource number.</param>
    /// <param name="name">The Pascal string of the resource.</param>
    /// <param name="data">The resource data.</param>
    internal static void AddResource(MetadataNode irb, ushort id, ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
    {
        if (id == ResolutionResource && data.Length >= ResolutionSize)
        {
            irb.AddBlock("8bimResInfo", CreateResolution(name, data));
            return;
        }

        if (irb.Values.Count >= MaxResources)
        {
            return;
        }

        var entry = new MetadataNode { Format = "unknown" };
        entry.Values.Add("{}", new BitmapMetadataBlob(data.ToArray()));
        irb.AddBlock(MetadataNode.ItemKey(ResourceType, (long)(ResourceIdentifierBase | id)), entry);
    }

    /// <summary>Builds the key of an item of the JFIF block.</summary>
    /// <param name="item">The item number.</param>
    /// <returns>The <c>{ushort=n}</c> key.</returns>
    private static string ItemKey(int item) => MetadataNode.ItemKey("ushort", item);

    /// <summary>Builds the block of the resolution information resource.</summary>
    /// <param name="name">The Pascal string of the resource.</param>
    /// <param name="data">The resource data: horizontal resolution, its unit, the width unit, vertical resolution, its unit and the height unit.</param>
    /// <returns>The block.</returns>
    private static MetadataNode CreateResolution(ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
    {
        var block = new MetadataNode { Format = "8bimResInfo" };
        block.Values.Add("PString", Encoding.Latin1.GetString(name));
        block.Values.Add("HResolution", BinaryPrimitives.ReadUInt32BigEndian(data));
        block.Values.Add("HResolutionUnit", BinaryPrimitives.ReadUInt16BigEndian(data[HorizontalUnitOffset..]));
        block.Values.Add("WidthUnit", BinaryPrimitives.ReadUInt16BigEndian(data[WidthUnitOffset..]));
        block.Values.Add("VResolution", BinaryPrimitives.ReadUInt32BigEndian(data[VerticalOffset..]));
        block.Values.Add("VResolutionUnit", BinaryPrimitives.ReadUInt16BigEndian(data[VerticalUnitOffset..]));
        block.Values.Add("HeightUnit", BinaryPrimitives.ReadUInt16BigEndian(data[HeightUnitOffset..]));
        return block;
    }
}
