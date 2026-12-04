// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Embeds metadata segments into an encoded JPEG file.</summary>
internal static class JpegMetadataWriter
{
    /// <summary>The marker prefix.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The first application marker.</summary>
    private const byte App0 = 0xE0;

    /// <summary>The APP1 marker, which carries EXIF and XMP.</summary>
    private const byte App1 = 0xE1;

    /// <summary>The APP13 marker, which carries Photoshop image resources.</summary>
    private const byte App13 = 0xED;

    /// <summary>The comment marker.</summary>
    private const byte Comment = 0xFE;

    /// <summary>The size of the start-of-image marker.</summary>
    private const int SoiSize = 2;

    /// <summary>The size of the length field.</summary>
    private const int LengthSize = 2;

    /// <summary>The largest payload a segment can carry.</summary>
    private const int MaxPayload = ushort.MaxValue - LengthSize;

    /// <summary>The size of the JFIF fields before the thumbnail: version, units, densities and thumbnail size.</summary>
    private const int JfifFieldsSize = 9;

    /// <summary>The number of bytes of one thumbnail pixel.</summary>
    private const int ThumbnailPixelSize = 3;

    /// <summary>The version 1.02 that JFIF files declare by default.</summary>
    private const ushort DefaultJfifVersion = 0x0102;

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
    private const int ThumbnailItem = 6;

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

    /// <summary>Gets the signature of an EXIF APP1 segment.</summary>
    private static ReadOnlySpan<byte> ExifSignature => "Exif\0\0"u8;

    /// <summary>Gets the signature of a JFIF APP0 segment.</summary>
    private static ReadOnlySpan<byte> JfifIdentifier => "JFIF\0"u8;

    /// <summary>Gets the signature of a Photoshop APP13 segment.</summary>
    private static ReadOnlySpan<byte> PhotoshopSignature => "Photoshop 3.0\0"u8;

    /// <summary>Gets the signature of an XMP APP1 segment.</summary>
    private static ReadOnlySpan<byte> XmpSignature => "http://ns.adobe.com/xap/1.0/\0"u8;

    /// <summary>Inserts the metadata segments after the start of image and the JFIF segment.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <param name="parts">The blocks to embed.</param>
    /// <returns>The file with metadata; the original when there is nothing to embed.</returns>
    internal static byte[] Embed(byte[] jpeg, FrameMetadataParts parts)
    {
        var segments = BuildSegments(parts);
        var jfif = parts.Jfif is null ? null : JfifSegment(parts.Jfif);
        if (segments.Length == 0 && jfif is null)
        {
            return jpeg;
        }

        var offset = InsertionOffset(jpeg);
        var head = jfif is null ? offset : SoiSize;
        var inserted = (jfif?.Length ?? 0) + segments.Length;
        var result = new byte[jpeg.Length - (offset - head) + inserted];
        jpeg.AsSpan(0, head).CopyTo(result);
        jfif?.CopyTo(result, head);
        segments.CopyTo(result, head + (jfif?.Length ?? 0));
        jpeg.AsSpan(offset).CopyTo(result.AsSpan(head + inserted));
        return result;
    }

    /// <summary>Builds the payload of the APP0 segment of a JFIF block.</summary>
    /// <param name="jfif">The <c>app0</c> block.</param>
    /// <returns>The payload: the identifier, the fields and the thumbnail pixels.</returns>
    internal static byte[] JfifPayload(MetadataNode jfif)
    {
        var thumbnail = jfif.Values.GetValueOrDefault(JfifKey(ThumbnailItem)) is BitmapMetadataBlob blob ? blob.InternalGetBlobValue() : [];
        var width = jfif.Values.GetValueOrDefault(JfifKey(ThumbnailWidthItem)) is byte w ? w : (byte)0;
        var height = jfif.Values.GetValueOrDefault(JfifKey(ThumbnailHeightItem)) is byte h ? h : (byte)0;
        if (thumbnail.Length != width * height * ThumbnailPixelSize)
        {
            width = 0;
            height = 0;
            thumbnail = [];
        }

        var fields = new byte[JfifFieldsSize];
        BinaryPrimitives.WriteUInt16BigEndian(fields, jfif.Values.GetValueOrDefault(JfifKey(VersionItem)) is ushort version ? version : DefaultJfifVersion);
        fields[UnitsOffset] = jfif.Values.GetValueOrDefault(JfifKey(UnitsItem)) is byte units ? units : (byte)0;
        BinaryPrimitives.WriteUInt16BigEndian(fields.AsSpan(DensityXOffset), jfif.Values.GetValueOrDefault(JfifKey(DpiXItem)) is ushort dpiX ? dpiX : (ushort)1);
        BinaryPrimitives.WriteUInt16BigEndian(fields.AsSpan(DensityYOffset), jfif.Values.GetValueOrDefault(JfifKey(DpiYItem)) is ushort dpiY ? dpiY : (ushort)1);
        fields[ThumbnailWidthOffset] = width;
        fields[ThumbnailHeightOffset] = height;
        return [.. JfifIdentifier, .. fields, .. thumbnail];
    }

    /// <summary>Builds the EXIF, XMP, image resource and comment segments of the blocks.</summary>
    /// <param name="parts">The blocks to embed.</param>
    /// <returns>The segments in file order.</returns>
    private static byte[] BuildSegments(FrameMetadataParts parts)
    {
        using var segments = new MemoryStream();
        if (parts.Ifd is { Values.Count: > 0 } ifd)
        {
            AppendSegment(segments, App1, [.. ExifSignature, .. TiffIfdWriter.WriteStructure(ifd, parts.Thumbnail)]);
        }

        if (parts.Xmp is { Values.Count: > 0 } xmp)
        {
            AppendSegment(segments, App1, [.. XmpSignature, .. XmpMetadataWriter.Write(xmp)]);
        }

        AppendResources(segments, parts.Resources);
        if (parts.Comment is { } text)
        {
            AppendSegment(segments, Comment, Encoding.UTF8.GetBytes(text));
        }

        return segments.ToArray();
    }

    /// <summary>Finds the offset after the start of image and a leading JFIF segment.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <returns>The insertion offset.</returns>
    private static int InsertionOffset(byte[] jpeg)
    {
        if (jpeg.Length < SoiSize + LengthSize + LengthSize || jpeg[SoiSize] != MarkerPrefix || jpeg[SoiSize + 1] != App0)
        {
            return SoiSize;
        }

        var length = BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(SoiSize + LengthSize));
        var end = SoiSize + LengthSize + length;
        return end <= jpeg.Length ? end : SoiSize;
    }

    /// <summary>Appends the Photoshop segment of the image resource block.</summary>
    /// <param name="segments">The destination.</param>
    /// <param name="resources">The <c>irb</c> block, or null.</param>
    private static void AppendResources(Stream segments, MetadataNode? resources)
    {
        if (resources is null)
        {
            return;
        }

        var blocks = PhotoshopResourceWriter.Build(resources);
        if (blocks.Length == 0)
        {
            return;
        }

        AppendSegment(segments, App13, [.. PhotoshopSignature, .. blocks]);
    }

    /// <summary>Builds the complete APP0 segment of a JFIF block.</summary>
    /// <param name="jfif">The <c>app0</c> block.</param>
    /// <returns>The segment with marker and length, or null when the fields are too large for a segment.</returns>
    private static byte[]? JfifSegment(MetadataNode jfif)
    {
        using var segment = new MemoryStream();
        AppendSegment(segment, App0, JfifPayload(jfif));
        return segment.Length == 0 ? null : segment.ToArray();
    }

    /// <summary>Builds the key of an item of the JFIF block.</summary>
    /// <param name="item">The item number.</param>
    /// <returns>The <c>{ushort=n}</c> key.</returns>
    private static string JfifKey(int item) => MetadataNode.ItemKey("ushort", item);

    /// <summary>Appends a marker segment; a payload that does not fit the length field is dropped.</summary>
    /// <param name="segments">The destination.</param>
    /// <param name="marker">The marker.</param>
    /// <param name="payload">The payload.</param>
    private static void AppendSegment(Stream segments, byte marker, byte[] payload)
    {
        if (payload.Length > MaxPayload)
        {
            return;
        }

        Span<byte> header = stackalloc byte[SoiSize + LengthSize];
        header[0] = MarkerPrefix;
        header[1] = marker;
        BinaryPrimitives.WriteUInt16BigEndian(header[SoiSize..], (ushort)(payload.Length + LengthSize));
        segments.Write(header);
        segments.Write(payload);
    }
}
