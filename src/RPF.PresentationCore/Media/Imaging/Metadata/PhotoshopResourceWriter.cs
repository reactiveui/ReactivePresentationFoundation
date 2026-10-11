// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Builds the Photoshop image resource blocks of an <c>irb</c> metadata block, as a JPEG APP13 segment or a TIFF directory stores them.</summary>
internal static class PhotoshopResourceWriter
{
    /// <summary>The Photoshop image resource number of the IPTC-NAA records.</summary>
    private const ushort IptcResource = 0x0404;

    /// <summary>The prefix of the identifier of an image resource entry.</summary>
    private const string ResourcePrefix = "{ulonglong=";

    /// <summary>The mask of the resource number in the identifier of an entry.</summary>
    private const ulong ResourceNumberMask = 0xFFFF;

    /// <summary>The signature part of the identifier of an entry: the characters 8BIM above the resource number.</summary>
    private const ulong ResourceIdentifierBase = 0x3842494D0000;

    /// <summary>The size of the resolution information of a resource.</summary>
    private const int ResolutionSize = 16;

    /// <summary>The offset of the unit of the horizontal resolution within the resolution information.</summary>
    private const int HorizontalUnitOffset = 4;

    /// <summary>The offset of the width unit within the resolution information.</summary>
    private const int WidthUnitOffset = 6;

    /// <summary>The offset of the vertical resolution within the resolution information.</summary>
    private const int VerticalOffset = 8;

    /// <summary>The offset of the unit of the vertical resolution within the resolution information.</summary>
    private const int VerticalUnitOffset = 12;

    /// <summary>The offset of the height unit within the resolution information.</summary>
    private const int HeightUnitOffset = 14;

    /// <summary>The largest length of a Pascal string.</summary>
    private const int MaxNameLength = 255;

    /// <summary>Gets the signature of an image resource block.</summary>
    private static ReadOnlySpan<byte> ResourceSignature => "8BIM"u8;

    /// <summary>Builds the sequence of image resource blocks of a block.</summary>
    /// <param name="irb">The <c>irb</c> block.</param>
    /// <returns>The resource blocks without a segment signature; empty when the block holds no writable resource.</returns>
    internal static byte[] Build(MetadataNode irb)
    {
        using var output = new MemoryStream();
        foreach (var (key, value) in irb.Values)
        {
            if (value is not MetadataNode block)
            {
                continue;
            }

            if (string.Equals(key, "8bimiptc", StringComparison.OrdinalIgnoreCase))
            {
                WriteIptc(output, block);
            }
            else if (string.Equals(key, "8bimResInfo", StringComparison.OrdinalIgnoreCase))
            {
                WriteResolution(output, block);
            }
            else if (TryGetResource(key, out var id) && block.Values.GetValueOrDefault("{}") is BitmapMetadataBlob blob)
            {
                WriteResource(output, id, [], blob.InternalGetBlobValue());
            }
        }

        return output.ToArray();
    }

    /// <summary>Parses the identifier of an unrecognized resource entry.</summary>
    /// <param name="key">The entry key.</param>
    /// <param name="id">The resource number.</param>
    /// <returns>Whether the key addresses an image resource with the 8BIM signature.</returns>
    private static bool TryGetResource(string key, out ushort id)
    {
        id = 0;
        if (!key.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !key.EndsWith('}')
            || !long.TryParse(key.AsSpan(ResourcePrefix.Length, key.Length - ResourcePrefix.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            || ((ulong)number & ~ResourceNumberMask) != ResourceIdentifierBase)
        {
            return false;
        }

        id = (ushort)((ulong)number & ResourceNumberMask);
        return true;
    }

    /// <summary>Writes the IPTC resource of an <c>8bimiptc</c> block.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="wrapper">The <c>8bimiptc</c> block.</param>
    private static void WriteIptc(Stream output, MetadataNode wrapper)
    {
        if (wrapper.Values.GetValueOrDefault("iptc") is not MetadataNode iptc)
        {
            return;
        }

        var records = IptcMetadataWriter.Write(iptc);
        if (records.Length > 0)
        {
            WriteResource(output, IptcResource, [], records);
        }
    }

    /// <summary>Writes the resolution information resource of an <c>8bimResInfo</c> block.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="block">The <c>8bimResInfo</c> block.</param>
    private static void WriteResolution(Stream output, MetadataNode block)
    {
        if (block.Values.GetValueOrDefault("HResolution") is not uint horizontal || block.Values.GetValueOrDefault("VResolution") is not uint vertical)
        {
            return;
        }

        var data = new byte[ResolutionSize];
        BinaryPrimitives.WriteUInt32BigEndian(data, horizontal);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(HorizontalUnitOffset), block.Values.GetValueOrDefault("HResolutionUnit") is ushort horizontalUnit ? horizontalUnit : (ushort)1);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(WidthUnitOffset), block.Values.GetValueOrDefault("WidthUnit") is ushort widthUnit ? widthUnit : (ushort)1);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(VerticalOffset), vertical);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(VerticalUnitOffset), block.Values.GetValueOrDefault("VResolutionUnit") is ushort verticalUnit ? verticalUnit : (ushort)1);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(HeightUnitOffset), block.Values.GetValueOrDefault("HeightUnit") is ushort heightUnit ? heightUnit : (ushort)1);
        var name = block.Values.GetValueOrDefault("PString") is string text ? Encoding.Latin1.GetBytes(text) : [];
        WriteResource(output, JpegExtraBlocks.ResolutionResource, name.Length > MaxNameLength ? name[..MaxNameLength] : name, data);
    }

    /// <summary>Writes one image resource block: signature, number, Pascal string padded to an even size, data size and data padded to an even size.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="id">The resource number.</param>
    /// <param name="name">The name of the resource.</param>
    /// <param name="data">The resource data.</param>
    private static void WriteResource(Stream output, ushort id, byte[] name, byte[] data)
    {
        output.Write(ResourceSignature);
        Span<byte> number = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(number, id);
        output.Write(number);
        output.WriteByte((byte)name.Length);
        output.Write(name);
        if (((name.Length + 1) & 1) != 0)
        {
            output.WriteByte(0);
        }

        Span<byte> size = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(size, (uint)data.Length);
        output.Write(size);
        output.Write(data);
        if ((data.Length & 1) != 0)
        {
            output.WriteByte(0);
        }
    }
}
