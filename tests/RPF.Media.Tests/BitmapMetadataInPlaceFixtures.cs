// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Builds files with valid checksums and runs in-place metadata edits for the format-specific writer tests.</summary>
internal static class BitmapMetadataInPlaceFixtures
{
    /// <summary>The reflected CRC-32 polynomial.</summary>
    private const uint Polynomial = 0xEDB88320;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The size of the PNG signature.</summary>
    private const int SignatureSize = 8;

    /// <summary>The size of a chunk header: length and type.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of the CRC field.</summary>
    private const int CrcSize = 4;

    /// <summary>Builds a PNG file whose chunks all carry valid CRCs.</summary>
    /// <param name="chunks">The chunk type and data pairs placed between IHDR and IEND; IHDR describes a 1x1 RGB image.</param>
    /// <returns>The file.</returns>
    internal static byte[] PngFile(params (string Type, byte[] Data)[] chunks)
    {
        var buffer = new List<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        AddChunk(buffer, "IHDR", [0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x02, 0x00, 0x00, 0x00]);
        foreach (var (type, data) in chunks)
        {
            AddChunk(buffer, type, data);
        }

        AddChunk(buffer, "IEND", []);
        return [.. buffer];
    }

    /// <summary>Checks that the chunk structure of a PNG file is intact and every CRC is correct.</summary>
    /// <param name="png">The file.</param>
    /// <returns>An empty string, or a description of the first problem.</returns>
    internal static string VerifyPng(byte[] png)
    {
        var position = SignatureSize;
        var chunkTypes = new List<string>();
        while (position < png.Length)
        {
            if (position + HeaderSize > png.Length)
            {
                return $"truncated header at {position}";
            }

            var length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position));
            if (position + HeaderSize + length + CrcSize > png.Length)
            {
                return $"truncated chunk at {position}";
            }

            var type = Encoding.ASCII.GetString(png, position + sizeof(uint), sizeof(uint));
            var expected = Crc(png.AsSpan(position + sizeof(uint), sizeof(uint) + length));
            var actual = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position + HeaderSize + length));
            if (expected != actual)
            {
                return $"bad CRC in {type} at {position}";
            }

            chunkTypes.Add(type);
            position += HeaderSize + length + CrcSize;
        }

        return chunkTypes.Count > 0 && chunkTypes[^1] == "IEND" ? string.Empty : "missing IEND";
    }

    /// <summary>Decodes a file from a writable stream, edits the metadata of one frame and saves it in place.</summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <param name="frameCount">The number of frames the host reports.</param>
    /// <param name="frameIndex">The frame whose writer is used.</param>
    /// <param name="edit">Edits the writer.</param>
    /// <param name="position">The position of the file in the stream, where decoding starts.</param>
    /// <returns>The result of <see cref="InPlaceBitmapMetadataWriter.TrySave"/>.</returns>
    internal static bool SaveFrame(MemoryStream stream, int frameCount, int frameIndex, Action<InPlaceBitmapMetadataWriter> edit, long position = 0)
    {
        var saved = false;
        WithHost(frameCount, () =>
        {
            stream.Position = position;
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default);
            var writer = decoder.Frames[frameIndex].CreateInPlaceBitmapMetadataWriter()!;
            edit(writer);
            saved = writer.TrySave();
        });
        return saved;
    }

    /// <summary>Decodes a file from a writable stream, edits the container metadata and saves it in place.</summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <param name="edit">Edits the writer.</param>
    /// <returns>The result of <see cref="InPlaceBitmapMetadataWriter.TrySave"/>.</returns>
    internal static bool SaveContainer(MemoryStream stream, Action<InPlaceBitmapMetadataWriter> edit)
    {
        var saved = false;
        WithHost(1, () =>
        {
            stream.Position = 0;
            var writer = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default).CreateInPlaceBitmapMetadataWriter();
            edit(writer);
            saved = writer.TrySave();
        });
        return saved;
    }

    /// <summary>Reads the metadata of a frame from the current content of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="frameCount">The number of frames the host reports.</param>
    /// <param name="frameIndex">The frame.</param>
    /// <returns>The frame metadata.</returns>
    internal static BitmapMetadata Reread(MemoryStream stream, int frameCount, int frameIndex)
    {
        BitmapMetadata? result = null;
        WithDecoder(stream.ToArray(), frameCount, decoder => result = (BitmapMetadata?)decoder.Frames[frameIndex].Metadata);
        return result!;
    }

    /// <summary>Reads the container metadata of a GIF file from the current content of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The decoder metadata.</returns>
    internal static BitmapMetadata RereadContainer(MemoryStream stream)
    {
        BitmapMetadata? result = null;
        WithDecoder(stream.ToArray(), 1, decoder => result = decoder.Metadata);
        return result!;
    }

    /// <summary>Wraps an XMP packet body and pads the packet so that it can grow in place.</summary>
    /// <param name="body">The attributes and child elements of the description.</param>
    /// <param name="padding">The number of spaces before the packet trailer.</param>
    /// <returns>The packet text.</returns>
    internal static string PaddedXmp(string body, int padding) =>
        Xmp(body).Replace("<?xpacket end", $"{new string(' ', padding)}<?xpacket end", StringComparison.Ordinal);

    /// <summary>Computes the CRC-32 of PNG chunk bytes.</summary>
    /// <param name="bytes">The chunk type and data.</param>
    /// <returns>The CRC.</returns>
    private static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < BitsPerByte; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0 : Polynomial);
            }
        }

        return crc ^ uint.MaxValue;
    }

    /// <summary>Appends a PNG chunk with a valid CRC.</summary>
    /// <param name="buffer">The file buffer.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddChunk(List<byte> buffer, string type, byte[] data)
    {
        var length = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        buffer.AddRange(length);
        var body = new List<byte>(Encoding.ASCII.GetBytes(type));
        body.AddRange(data);
        buffer.AddRange(body);
        var crc = new byte[CrcSize];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc([.. body]));
        buffer.AddRange(crc);
    }
}
