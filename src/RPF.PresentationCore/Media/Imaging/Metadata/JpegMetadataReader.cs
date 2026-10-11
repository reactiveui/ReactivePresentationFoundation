// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the metadata segments of a JPEG file without throwing on malformed data.</summary>
internal static class JpegMetadataReader
{
    /// <summary>The marker prefix.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-scan marker, after which no metadata segment follows.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The start-of-image marker.</summary>
    private const byte StartOfImage = 0xD8;

    /// <summary>The end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The first application marker.</summary>
    private const byte App0 = 0xE0;

    /// <summary>The APP1 marker, which carries EXIF and XMP.</summary>
    private const byte App1 = 0xE1;

    /// <summary>The APP13 marker, which carries Photoshop image resources.</summary>
    private const byte App13 = 0xED;

    /// <summary>The comment marker.</summary>
    private const byte Comment = 0xFE;

    /// <summary>The marker of the quantization tables.</summary>
    private const byte QuantizationTable = 0xDB;

    /// <summary>The first restart marker.</summary>
    private const byte FirstRestart = 0xD0;

    /// <summary>The last restart marker.</summary>
    private const byte LastRestart = 0xD7;

    /// <summary>The temporary marker without a length.</summary>
    private const byte Temporary = 0x01;

    /// <summary>The size of a segment header: marker prefix, marker and length.</summary>
    private const int SegmentHeader = 4;

    /// <summary>The size of the length field.</summary>
    private const int LengthSize = 2;

    /// <summary>The size of the JPEG start-of-image marker.</summary>
    private const int SoiSize = 2;

    /// <summary>The maximum number of segments inspected.</summary>
    private const int MaxSegments = 4096;

    /// <summary>The WIC short name of the container.</summary>
    private const string ContainerName = "jpg";

    /// <summary>The name of the EXIF block.</summary>
    private const string ExifBlock = "app1";

    /// <summary>The name of the XMP block.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>The name of the Photoshop block.</summary>
    private const string PhotoshopBlock = "app13";

    /// <summary>The name of the directory block.</summary>
    private const string DirectoryBlock = "ifd";

    /// <summary>The name of the thumbnail directory block.</summary>
    private const string ThumbnailBlock = "thumb";

    /// <summary>The name of the image resource block.</summary>
    private const string ResourceBlock = "irb";

    /// <summary>The name of the comment block.</summary>
    private const string CommentBlock = "com";

    /// <summary>The identifier of the comment text.</summary>
    private const string CommentText = "TextEntry";

    /// <summary>Gets the signature of an EXIF APP1 segment.</summary>
    private static ReadOnlySpan<byte> ExifSignature => "Exif\0\0"u8;

    /// <summary>Gets the signature of an XMP APP1 segment.</summary>
    private static ReadOnlySpan<byte> XmpSignature => "http://ns.adobe.com/xap/1.0/\0"u8;

    /// <summary>Gets the signature of a Photoshop APP13 segment.</summary>
    private static ReadOnlySpan<byte> PhotoshopSignature => "Photoshop 3.0\0"u8;

    /// <summary>Reads the metadata blocks of a JPEG file.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <returns>The root block, or null when the data is not a JPEG file.</returns>
    internal static MetadataNode? Read(ReadOnlySpan<byte> jpeg)
    {
        if (jpeg.Length < SoiSize || jpeg[0] != MarkerPrefix || jpeg[1] != StartOfImage)
        {
            return null;
        }

        var root = new MetadataNode { Format = ContainerName };
        var position = SoiSize;
        for (var count = 0; count < MaxSegments && TryReadSegment(jpeg, ref position, out var marker, out var payload); count++)
        {
            ReadSegment(root, marker, payload);
        }

        return root;
    }

    /// <summary>Finds the next segment that has a payload.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <param name="position">The position; advanced past the segment.</param>
    /// <param name="marker">The segment marker.</param>
    /// <param name="payload">The segment payload without the length field.</param>
    /// <returns>Whether a segment was read before the scan data.</returns>
    private static bool TryReadSegment(ReadOnlySpan<byte> jpeg, ref int position, out byte marker, out ReadOnlySpan<byte> payload)
    {
        marker = 0;
        payload = default;
        while (SkipToMarker(jpeg, ref position))
        {
            marker = jpeg[position + 1];
            if (marker is StartOfScan or EndOfImage)
            {
                return false;
            }

            if (marker == Temporary || marker is >= FirstRestart and <= LastRestart)
            {
                position += LengthSize;
                continue;
            }

            return TryReadPayload(jpeg, ref position, out payload);
        }

        return false;
    }

    /// <summary>Moves to the next marker prefix.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <param name="position">The position.</param>
    /// <returns>Whether a marker with a following byte was found.</returns>
    private static bool SkipToMarker(ReadOnlySpan<byte> jpeg, ref int position)
    {
        while (position < jpeg.Length - 1 && jpeg[position] != MarkerPrefix)
        {
            position++;
        }

        while (position < jpeg.Length - 1 && jpeg[position + 1] == MarkerPrefix)
        {
            position++;
        }

        return position <= jpeg.Length - LengthSize;
    }

    /// <summary>Reads the payload of the segment at the position.</summary>
    /// <param name="jpeg">The encoded file.</param>
    /// <param name="position">The position of the marker prefix; advanced past the segment.</param>
    /// <param name="payload">The payload without the length field.</param>
    /// <returns>Whether the segment is complete.</returns>
    private static bool TryReadPayload(ReadOnlySpan<byte> jpeg, ref int position, out ReadOnlySpan<byte> payload)
    {
        payload = default;
        if (position > jpeg.Length - SegmentHeader)
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt16BigEndian(jpeg[(position + LengthSize)..]);
        if (length < LengthSize || position + LengthSize + length > jpeg.Length)
        {
            return false;
        }

        payload = jpeg.Slice(position + SegmentHeader, length - LengthSize);
        position += LengthSize + length;
        return true;
    }

    /// <summary>Adds the blocks of one segment to the root block.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="marker">The segment marker.</param>
    /// <param name="payload">The segment payload.</param>
    private static void ReadSegment(MetadataNode root, byte marker, ReadOnlySpan<byte> payload)
    {
        if (marker == App0)
        {
            JpegExtraBlocks.AddJfif(root, payload);
        }
        else if (marker == App1)
        {
            ReadApp1(root, payload);
        }
        else if (marker == App13)
        {
            ReadApp13(root, payload);
        }
        else if (marker == Comment)
        {
            AddComment(root, payload);
        }
        else if (marker == QuantizationTable)
        {
            JpegExtraBlocks.AddQuantization(root, payload);
        }
    }

    /// <summary>Adds a comment segment as a <c>com</c> block.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="payload">The segment payload.</param>
    private static void AddComment(MetadataNode root, ReadOnlySpan<byte> payload)
    {
        var comment = new MetadataNode { Format = CommentBlock };
        comment.AddItem(CommentText, Encoding.UTF8.GetString(payload).TrimEnd((char)0));
        root.AddBlock(CommentBlock, comment);
    }

    /// <summary>Reads an EXIF or XMP APP1 segment.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="payload">The segment payload.</param>
    private static void ReadApp1(MetadataNode root, ReadOnlySpan<byte> payload)
    {
        if (payload.StartsWith(XmpSignature))
        {
            var xmp = XmpMetadataReader.Read(payload[XmpSignature.Length..]);
            if (xmp is not null && !root.Values.ContainsKey(XmpBlock))
            {
                root.AddBlock(XmpBlock, xmp);
            }

            return;
        }

        if (!payload.StartsWith(ExifSignature) || root.Values.ContainsKey(ExifBlock))
        {
            return;
        }

        var tiff = payload[ExifSignature.Length..];
        if (!TiffIfdReader.TryReadHeader(tiff, out var bigEndian, out var first))
        {
            return;
        }

        var app1 = new MetadataNode { Format = ExifBlock };
        var ifd = TiffIfdReader.ReadDirectory(tiff, first, bigEndian, DirectoryBlock, out var next);
        if (ifd is not null)
        {
            app1.AddBlock(DirectoryBlock, ifd);
        }

        if (next != 0 && TiffIfdReader.ReadDirectory(tiff, next, bigEndian, DirectoryBlock, out _) is { } thumb)
        {
            app1.AddBlock(ThumbnailBlock, thumb);
        }

        root.AddBlock(ExifBlock, app1);
    }

    /// <summary>Reads a Photoshop APP13 segment into the image resource and IPTC blocks.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="payload">The segment payload.</param>
    private static void ReadApp13(MetadataNode root, ReadOnlySpan<byte> payload)
    {
        if (!payload.StartsWith(PhotoshopSignature) || root.Values.ContainsKey(PhotoshopBlock))
        {
            return;
        }

        var app13 = new MetadataNode { Format = PhotoshopBlock };
        app13.AddBlock(ResourceBlock, PhotoshopResources.ReadBlock(payload[PhotoshopSignature.Length..]));
        root.AddBlock(PhotoshopBlock, app13);
    }
}
