// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.IO.Compression;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the ICC profile embedded in a JPEG, PNG or TIFF file.</summary>
internal static class EmbeddedColorProfiles
{
    /// <summary>The marker prefix.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-scan marker.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The APP2 marker.</summary>
    private const byte App2 = 0xE2;

    /// <summary>The size of the start-of-image marker.</summary>
    private const int SoiSize = 2;

    /// <summary>The size of the marker and length of a segment.</summary>
    private const int SegmentHeader = 4;

    /// <summary>The size of the length field.</summary>
    private const int LengthSize = 2;

    /// <summary>The size of the PNG signature.</summary>
    private const int PngSignatureSize = 8;

    /// <summary>The size of a PNG chunk header.</summary>
    private const int ChunkHeader = 8;

    /// <summary>The size of a PNG chunk header and CRC.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The maximum size of a decompressed profile.</summary>
    private const int MaxProfileBytes = 32 * 1024 * 1024;

    /// <summary>The size of the decompression buffer.</summary>
    private const int BufferSize = 80 * 1024;

    /// <summary>The maximum number of PNG chunks inspected.</summary>
    private const int MaxChunks = 100_000;

    /// <summary>The key of the TIFF tag that holds an ICC profile.</summary>
    private const string TiffProfileItem = "{ushort=34675}";

    /// <summary>The size of the sequence number and count after the JPEG profile signature.</summary>
    private const int SequenceFields = 2;

    /// <summary>Gets the signature of a JPEG APP2 profile segment.</summary>
    private static ReadOnlySpan<byte> IccSignature => "ICC_PROFILE\0"u8;

    /// <summary>Reads the embedded profile of a frame.</summary>
    /// <param name="bytes">The encoded container.</param>
    /// <param name="format">The container format.</param>
    /// <param name="frameIndex">The frame index.</param>
    /// <param name="frameRoot">The metadata root of the frame, or null.</param>
    /// <returns>A collection with the profile, or null when the frame has no valid embedded profile.</returns>
    internal static ReadOnlyCollection<ColorContext>? Read(ReadOnlySpan<byte> bytes, BitmapContainerFormat format, int frameIndex, MetadataNode? frameRoot)
    {
        var profile = format switch
        {
            BitmapContainerFormat.Jpeg when frameIndex == 0 => FromJpeg(bytes),
            BitmapContainerFormat.Png when frameIndex == 0 => FromPng(bytes),
            BitmapContainerFormat.Tiff or BitmapContainerFormat.Wmp => FromTiff(frameRoot),
            _ => null,
        };
        return profile is not null && ColorContext.TryCreateEmbedded(profile) is { } context ? Array.AsReadOnly([context]) : null;
    }

    /// <summary>Joins the APP2 profile segments of a JPEG file.</summary>
    /// <param name="jpeg">The file.</param>
    /// <returns>The profile, or null when the segments are missing or incomplete.</returns>
    private static byte[]? FromJpeg(ReadOnlySpan<byte> jpeg)
    {
        byte[]?[]? parts = null;
        for (var position = SoiSize; TryReadSegment(jpeg, position, out var marker, out var payload, out var next); position = next)
        {
            if (marker == App2 && payload.StartsWith(IccSignature) && payload.Length >= IccSignature.Length + SequenceFields)
            {
                AddPart(ref parts, payload[IccSignature.Length], payload[IccSignature.Length + 1], payload[(IccSignature.Length + SequenceFields)..]);
            }
        }

        return Join(parts);
    }

    /// <summary>Reads the segment header at a position.</summary>
    /// <param name="jpeg">The file.</param>
    /// <param name="position">The position of the marker prefix.</param>
    /// <param name="marker">The marker.</param>
    /// <param name="payload">The payload.</param>
    /// <param name="next">The position after the segment.</param>
    /// <returns>Whether a complete segment precedes the scan data.</returns>
    private static bool TryReadSegment(ReadOnlySpan<byte> jpeg, int position, out byte marker, out ReadOnlySpan<byte> payload, out int next)
    {
        marker = 0;
        payload = default;
        next = position;
        if (position > jpeg.Length - SegmentHeader || jpeg[position] != MarkerPrefix)
        {
            return false;
        }

        marker = jpeg[position + 1];
        var length = BinaryPrimitives.ReadUInt16BigEndian(jpeg[(position + LengthSize)..]);
        if (marker is StartOfScan or EndOfImage || length < LengthSize || position + LengthSize + length > jpeg.Length)
        {
            return false;
        }

        payload = jpeg.Slice(position + SegmentHeader, length - LengthSize);
        next = position + LengthSize + length;
        return true;
    }

    /// <summary>Stores one profile segment.</summary>
    /// <param name="parts">The segments by sequence number, created by the first segment.</param>
    /// <param name="sequence">The one-based sequence number.</param>
    /// <param name="total">The number of segments.</param>
    /// <param name="data">The segment data.</param>
    private static void AddPart(ref byte[]?[]? parts, byte sequence, byte total, ReadOnlySpan<byte> data)
    {
        parts ??= new byte[total][];
        if (total != parts.Length || sequence < 1 || sequence > parts.Length)
        {
            return;
        }

        parts[sequence - 1] = data.ToArray();
    }

    /// <summary>Concatenates the segments of a profile.</summary>
    /// <param name="parts">The segments, or null.</param>
    /// <returns>The profile, or null when a segment is missing.</returns>
    private static byte[]? Join(byte[]?[]? parts)
    {
        if (parts is not { Length: > 0 })
        {
            return null;
        }

        var result = new List<byte>();
        foreach (var part in parts)
        {
            if (part is null)
            {
                return null;
            }

            result.AddRange(part);
        }

        return [.. result];
    }

    /// <summary>Decompresses the iCCP chunk of a PNG file.</summary>
    /// <param name="png">The file.</param>
    /// <returns>The profile, or null when there is no readable profile before the image data.</returns>
    private static byte[]? FromPng(ReadOnlySpan<byte> png)
    {
        var position = PngSignatureSize;
        for (var count = 0; count < MaxChunks && position <= png.Length - ChunkOverhead; count++)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(png[position..]);
            if (length > png.Length - position - ChunkOverhead)
            {
                return null;
            }

            var type = png.Slice(position + sizeof(uint), sizeof(uint));
            if (type.SequenceEqual("IDAT"u8) || type.SequenceEqual("IEND"u8))
            {
                return null;
            }

            if (type.SequenceEqual("iCCP"u8))
            {
                return Inflate(png.Slice(position + ChunkHeader, (int)length));
            }

            position += ChunkOverhead + (int)length;
        }

        return null;
    }

    /// <summary>Reads the profile of an iCCP chunk: a name, a compression method and a zlib stream.</summary>
    /// <param name="data">The chunk data.</param>
    /// <returns>The profile, or null when the chunk is malformed.</returns>
    private static byte[]? Inflate(ReadOnlySpan<byte> data)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0 || data.Length < separator + SequenceFields || data[separator + 1] != 0)
        {
            return null;
        }

        try
        {
            using var input = new MemoryStream(data[(separator + SequenceFields)..].ToArray());
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[BufferSize];
            int read;
            while ((read = zlib.Read(buffer)) > 0)
            {
                if (output.Length + read > MaxProfileBytes)
                {
                    return null;
                }

                output.Write(buffer, 0, read);
            }

            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Reads the profile stored in the directory of a TIFF or JPEG XR frame.</summary>
    /// <param name="frameRoot">The metadata root of the frame, or null.</param>
    /// <returns>The profile, or null.</returns>
    private static byte[]? FromTiff(MetadataNode? frameRoot) =>
        (frameRoot?.Values.GetValueOrDefault("ifd") as MetadataNode)?.Values.GetValueOrDefault(TiffProfileItem) switch
        {
            BitmapMetadataBlob blob => blob.InternalGetBlobValue(),
            byte[] bytes => bytes,
            _ => null,
        };
}
