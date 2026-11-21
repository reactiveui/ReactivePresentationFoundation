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

    /// <summary>Gets the signature of an EXIF APP1 segment.</summary>
    private static ReadOnlySpan<byte> ExifSignature => "Exif\0\0"u8;

    /// <summary>Gets the signature of an XMP APP1 segment.</summary>
    private static ReadOnlySpan<byte> XmpSignature => "http://ns.adobe.com/xap/1.0/\0"u8;

    /// <summary>Inserts the metadata segments after the start of image and the JFIF segment.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <param name="parts">The blocks to embed.</param>
    /// <returns>The file with metadata; the original when there is nothing to embed.</returns>
    internal static byte[] Embed(byte[] jpeg, FrameMetadataParts parts)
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

        AppendIptc(segments, parts.Iptc);
        if (parts.Comment is { } text)
        {
            AppendSegment(segments, Comment, Encoding.UTF8.GetBytes(text));
        }

        if (segments.Length == 0)
        {
            return jpeg;
        }

        var offset = InsertionOffset(jpeg);
        var result = new byte[jpeg.Length + (int)segments.Length];
        jpeg.AsSpan(0, offset).CopyTo(result);
        segments.ToArray().CopyTo(result, offset);
        jpeg.AsSpan(offset).CopyTo(result.AsSpan(offset + (int)segments.Length));
        return result;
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

    /// <summary>Appends the Photoshop segment of an IPTC block.</summary>
    /// <param name="segments">The destination.</param>
    /// <param name="iptc">The block, or null.</param>
    private static void AppendIptc(Stream segments, MetadataNode? iptc)
    {
        if (iptc is null)
        {
            return;
        }

        var records = IptcMetadataWriter.Write(iptc);
        if (records.Length == 0)
        {
            return;
        }

        AppendSegment(segments, App13, IptcMetadataWriter.WritePhotoshopPayload(records));
    }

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
