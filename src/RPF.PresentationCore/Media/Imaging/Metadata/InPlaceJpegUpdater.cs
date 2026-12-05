// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Rewrites the existing metadata segments of a JPEG file in place without changing its length.</summary>
internal static class InPlaceJpegUpdater
{
    /// <summary>The marker prefix.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-scan marker, after which no metadata segment follows.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The first application marker, which carries the JFIF fields.</summary>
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

    /// <summary>The size of a segment header: marker prefix, marker and length.</summary>
    private const int HeaderSize = 4;

    /// <summary>The maximum size of a file the updater reads.</summary>
    private const int MaxFileBytes = 32 * 1024 * 1024;

    /// <summary>The kind of the JFIF segment.</summary>
    private const string JfifKind = "jfif";

    /// <summary>Gets the signature of an EXIF APP1 segment.</summary>
    private static ReadOnlySpan<byte> ExifSignature => "Exif\0\0"u8;

    /// <summary>Gets the signature of an XMP APP1 segment.</summary>
    private static ReadOnlySpan<byte> XmpSignature => "http://ns.adobe.com/xap/1.0/\0"u8;

    /// <summary>Gets the identifier of a JFIF APP0 segment.</summary>
    private static ReadOnlySpan<byte> JfifSignature => "JFIF\0"u8;

    /// <summary>Gets the signature of a Photoshop APP13 segment.</summary>
    private static ReadOnlySpan<byte> PhotoshopSignature => "Photoshop 3.0\0"u8;

    /// <summary>Writes new metadata into the existing segments of the JPEG file in a stream.</summary>
    /// <param name="stream">The writable, seekable stream that holds the file.</param>
    /// <param name="start">The position of the file within the stream.</param>
    /// <param name="root">The new metadata root block.</param>
    /// <returns>Whether the new metadata fits the existing segments; the stream is unchanged when it does not.</returns>
    internal static bool TrySave(Stream stream, long start, MetadataNode root)
    {
        stream.Position = start;
        var file = new byte[(int)Math.Min(stream.Length - start, MaxFileBytes)];
        stream.ReadExactly(file);
        var segments = FindSegments(file);
        var parts = FrameMetadataParts.From("jpg", root);
        if (parts is null || QuantizationChanged(file, root) || !TryUpdate(file, segments, parts))
        {
            return false;
        }

        stream.Position = start;
        stream.Write(file);
        stream.Flush();
        return true;
    }

    /// <summary>Determines whether the new metadata asks for other quantization tables than the file holds.</summary>
    /// <param name="file">The file.</param>
    /// <param name="root">The new metadata root block.</param>
    /// <returns>Whether the <c>luminance</c> or <c>chrominance</c> block was added, removed or changed; the tables are image data and fast metadata encoding cannot change them.</returns>
    private static bool QuantizationChanged(byte[] file, MetadataNode root)
    {
        var current = JpegMetadataReader.Read(file);
        return TableChanged(current, root, "luminance") || TableChanged(current, root, "chrominance");
    }

    /// <summary>Compares one quantization table block of the file with the new metadata.</summary>
    /// <param name="current">The metadata of the file, or null.</param>
    /// <param name="root">The new metadata root block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>Whether the block was added, removed or changed.</returns>
    private static bool TableChanged(MetadataNode? current, MetadataNode root, string name)
    {
        object? before = null;
        _ = current?.Values.TryGetValue(name, out before);
        _ = root.Values.TryGetValue(name, out var after);
        return !MetadataEquality.AreEqual(before, after);
    }

    /// <summary>Locates the first segment of each metadata kind.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The payload ranges by kind: EXIF, XMP, Photoshop and comment.</returns>
    private static Dictionary<string, (int Offset, int Length)> FindSegments(byte[] file)
    {
        var result = new Dictionary<string, (int Offset, int Length)>(StringComparer.Ordinal);
        for (var position = SoiSize; TryReadSegment(file, position, out var marker, out var payload, out var next); position = next)
        {
            _ = result.TryAdd(Classify(marker, file.AsSpan(payload.Offset, payload.Length)), payload);
        }

        return result;
    }

    /// <summary>Reads the segment header at a position.</summary>
    /// <param name="file">The file.</param>
    /// <param name="position">The position of the marker prefix.</param>
    /// <param name="marker">The marker.</param>
    /// <param name="payload">The payload range.</param>
    /// <param name="next">The position after the segment.</param>
    /// <returns>Whether a complete segment precedes the scan data.</returns>
    private static bool TryReadSegment(byte[] file, int position, out byte marker, out (int Offset, int Length) payload, out int next)
    {
        marker = 0;
        payload = default;
        next = position;
        if (position > file.Length - HeaderSize || file[position] != MarkerPrefix)
        {
            return false;
        }

        marker = file[position + 1];
        var length = BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(position + LengthSize));
        if (marker is StartOfScan or EndOfImage || length < LengthSize || position + LengthSize + length > file.Length)
        {
            return false;
        }

        payload = (position + HeaderSize, length - LengthSize);
        next = position + LengthSize + length;
        return true;
    }

    /// <summary>Names the kind of metadata a segment holds.</summary>
    /// <param name="marker">The marker.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The kind, or an empty string for other segments.</returns>
    private static string Classify(byte marker, ReadOnlySpan<byte> payload)
    {
        if (marker == App0 && payload.StartsWith(JfifSignature))
        {
            return JfifKind;
        }

        if (marker == App1 && payload.StartsWith(ExifSignature))
        {
            return "exif";
        }

        if (marker == App1 && payload.StartsWith(XmpSignature))
        {
            return "xmp";
        }

        if (marker == App13 && payload.StartsWith(PhotoshopSignature))
        {
            return "iptc";
        }

        return marker == Comment ? "com" : string.Empty;
    }

    /// <summary>Replaces the payloads of the existing segments with the serialized new blocks.</summary>
    /// <param name="file">The file bytes, modified when every block fits.</param>
    /// <param name="segments">The existing segment payload ranges.</param>
    /// <param name="parts">The new blocks.</param>
    /// <returns>Whether every block fits; the file is unchanged when it does not.</returns>
    private static bool TryUpdate(byte[] file, Dictionary<string, (int Offset, int Length)> segments, FrameMetadataParts parts)
    {
        var updates = new List<(int Offset, int Capacity, byte[] Payload)>();
        return TryPlan(segments, "exif", ExifPayload(parts), updates)
            && TryPlan(segments, "xmp", XmpPayload(parts, segments), updates)
            && TryPlan(segments, JfifKind, JfifPayload(parts), updates)
            && TryPlan(segments, "iptc", ResourcePayload(parts), updates)
            && TryPlan(segments, "com", CommentPayload(parts), updates)
            && Apply(file, updates);
    }

    /// <summary>Plans the replacement of one segment.</summary>
    /// <param name="segments">The existing segment payload ranges.</param>
    /// <param name="kind">The segment kind.</param>
    /// <param name="payload">The new payload, or null when the block is absent.</param>
    /// <param name="updates">The planned replacements.</param>
    /// <returns>Whether the block fits, or has nothing to write.</returns>
    private static bool TryPlan(
        Dictionary<string, (int Offset, int Length)> segments,
        string kind,
        byte[]? payload,
        List<(int Offset, int Capacity, byte[] Payload)> updates)
    {
        if (!segments.TryGetValue(kind, out var segment))
        {
            return payload is null;
        }

        if (payload is null && kind == JfifKind)
        {
            return false;
        }

        var content = payload ?? EmptyPayload(kind);
        if (content.Length > segment.Length)
        {
            return false;
        }

        updates.Add((segment.Offset, segment.Length, content));
        return true;
    }

    /// <summary>Copies the planned payloads into the file.</summary>
    /// <param name="file">The file bytes.</param>
    /// <param name="updates">The planned replacements.</param>
    /// <returns>Always true.</returns>
    private static bool Apply(byte[] file, List<(int Offset, int Capacity, byte[] Payload)> updates)
    {
        foreach (var (offset, capacity, payload) in updates)
        {
            payload.CopyTo(file, offset);
            Array.Clear(file, offset + payload.Length, capacity - payload.Length);
        }

        return true;
    }

    /// <summary>Builds the new EXIF payload.</summary>
    /// <param name="parts">The new blocks.</param>
    /// <returns>The payload, or null when there is no primary directory.</returns>
    private static byte[]? ExifPayload(FrameMetadataParts parts) =>
        parts.Ifd is { Values.Count: > 0 } ifd
            ? [.. ExifSignature, .. TiffIfdWriter.WriteStructure(MetadataPadding.WithoutPadding(ifd), parts.Thumbnail is { } thumbnail ? MetadataPadding.WithoutPadding(thumbnail) : null)]
            : null;

    /// <summary>Builds the new XMP payload, padded with spaces to the capacity of the existing segment.</summary>
    /// <param name="parts">The new blocks.</param>
    /// <param name="segments">The existing segment payload ranges.</param>
    /// <returns>The payload, or null when there is no XMP block.</returns>
    private static byte[]? XmpPayload(FrameMetadataParts parts, Dictionary<string, (int Offset, int Length)> segments)
    {
        if (parts.Xmp is not { Values.Count: > 0 } xmp)
        {
            return null;
        }

        var bare = XmpMetadataWriter.Write(xmp, 0);
        var capacity = segments.TryGetValue("xmp", out var segment) ? segment.Length - XmpSignature.Length : bare.Length;
        return capacity < bare.Length
            ? [.. XmpSignature, .. bare]
            : [.. XmpSignature, .. XmpMetadataWriter.Write(xmp, capacity - bare.Length)];
    }

    /// <summary>Builds the new JFIF payload.</summary>
    /// <param name="parts">The new blocks.</param>
    /// <returns>The payload, or null when there is no JFIF block.</returns>
    private static byte[]? JfifPayload(FrameMetadataParts parts) => parts.Jfif is null ? null : JpegMetadataWriter.JfifPayload(parts.Jfif);

    /// <summary>Builds the new Photoshop payload from the image resource block.</summary>
    /// <param name="parts">The new blocks.</param>
    /// <returns>The payload, or null when there are no image resources.</returns>
    private static byte[]? ResourcePayload(FrameMetadataParts parts)
    {
        if (parts.Resources is null)
        {
            return null;
        }

        var blocks = PhotoshopResourceWriter.Build(parts.Resources);
        return blocks.Length == 0 ? null : [.. PhotoshopSignature, .. blocks];
    }

    /// <summary>Builds the new comment payload.</summary>
    /// <param name="parts">The new blocks.</param>
    /// <returns>The payload, or null when there is no comment.</returns>
    private static byte[]? CommentPayload(FrameMetadataParts parts) => parts.Comment is null ? null : Encoding.UTF8.GetBytes(parts.Comment);

    /// <summary>Builds a payload that reads back as an empty block.</summary>
    /// <param name="kind">The segment kind.</param>
    /// <returns>The payload.</returns>
    private static byte[] EmptyPayload(string kind) => kind switch
    {
        "exif" => [.. ExifSignature, .. TiffIfdWriter.WriteStructure(new(), null)],
        "xmp" => [.. XmpSignature, .. XmpMetadataWriter.Write(new(), 0)],
        _ => [],
    };
}
