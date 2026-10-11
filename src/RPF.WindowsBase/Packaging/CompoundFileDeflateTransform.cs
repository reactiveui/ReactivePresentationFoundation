// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/IO/Packaging/CompoundFile/CompoundFileDeflateTransform.cs.
using System.Buffers.Binary;
using System.IO.Compression;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>
/// Compresses and decompresses the stored bytes of a stream in a compressed data space the way Office and Rights Management do. The data
/// is cut into blocks of 4096 bytes; each block is stored behind a header of three 32-bit values (the token 0x0FA0, the size of the block
/// before compression and its size after compression). All blocks belong to one ZLib stream that is flushed at the end of each block
/// but not finished, so the stored bytes hold the ZLib header once and no trailer.
/// </summary>
internal static class CompoundFileDeflateTransform
{
    /// <summary>The signature at the start of each block header.</summary>
    internal const uint BlockHeaderToken = 0x0FA0;

    /// <summary>The number of bytes of the data that each block holds, except the last one.</summary>
    internal const int DefaultBlockSize = 0x1000;

    /// <summary>The size of a 32-bit value in a block header.</summary>
    private const int ValueSize = sizeof(uint);

    /// <summary>The offset of the third value of a block header.</summary>
    private const int ThirdValueOffset = ValueSize + ValueSize;

    /// <summary>The length of a block header.</summary>
    private const int BlockHeaderSize = ValueSize * 3;

    /// <summary>The largest size that a block header may state. The format leaves it open, so input is limited to one mebibyte.</summary>
    private const int MaxAllowableBlockSize = 0xFFFFF;

    /// <summary>Compresses a stream into blocks and replaces what the sink holds.</summary>
    /// <param name="source">The data to compress, read from its current position.</param>
    /// <param name="sink">The destination, written from its current position and cut to the written length when it can be resized.</param>
    internal static void Compress(Stream source, Stream sink)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sink);
        using var compressed = new MemoryStream();
        var input = new byte[DefaultBlockSize];
        var header = new byte[BlockHeaderSize];
        var emitted = 0;
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            int read;
            while ((read = ReadFully(source, input)) > 0)
            {
                zlib.Write(input, 0, read);

                // A flush ends the block with a sync marker and leaves the ZLib stream open for the next one.
                zlib.Flush();
                var size = checked((int)compressed.Length - emitted);
                BinaryPrimitives.WriteUInt32LittleEndian(header, BlockHeaderToken);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(ValueSize), (uint)read);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(ThirdValueOffset), (uint)size);
                sink.Write(header, 0, header.Length);
                sink.Write(compressed.GetBuffer(), emitted, size);
                emitted += size;
            }
        }

        TruncateSink(sink);
    }

    /// <summary>Decompresses blocks and replaces what the sink holds.</summary>
    /// <param name="source">The stored bytes, read from their current position.</param>
    /// <param name="sink">The destination, written from its current position and cut to the written length when it can be resized.</param>
    /// <exception cref="FileFormatException">The blocks are malformed.</exception>
    internal static void Decompress(Stream source, Stream sink)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sink);
        using var payload = new MemoryStream();
        var sizes = new List<int>();
        var header = new byte[BlockHeaderSize];
        var largest = 0;
        while (ReadBlockHeader(source, header, out var uncompressedSize, out var compressedSize))
        {
            if (compressedSize == 0)
            {
                continue;
            }

            var block = new byte[compressedSize];
            if (ReadFully(source, block) != compressedSize)
            {
                throw new FileFormatException(SR.CorruptStream);
            }

            payload.Write(block, 0, block.Length);
            sizes.Add(uncompressedSize);
            largest = Math.Max(largest, uncompressedSize);
        }

        if (sizes.Count == 0)
        {
            TruncateSink(sink);
            return;
        }

        payload.Position = 0;
        using var zlib = new ZLibStream(payload, CompressionMode.Decompress);
        var output = new byte[Math.Max(largest, 1)];
        try
        {
            for (var index = 0; index < sizes.Count; index++)
            {
                var size = sizes[index];
                if (ReadFully(zlib, output.AsSpan(0, size)) != size)
                {
                    throw new FileFormatException(SR.CorruptStream);
                }

                sink.Write(output, 0, size);
            }

            // Bytes beyond what the headers state mean that a block header understates its data.
            if (zlib.Read(output, 0, 1) != 0)
            {
                throw new FileFormatException(SR.CorruptStream);
            }
        }
        catch (InvalidDataException error)
        {
            throw new FileFormatException(SR.CorruptStream, error);
        }

        TruncateSink(sink);
    }

    /// <summary>Cuts the sink to what was written, when it can be resized.</summary>
    /// <param name="sink">The destination.</param>
    private static void TruncateSink(Stream sink)
    {
        if (sink.CanSeek)
        {
            sink.SetLength(sink.Position);
        }
    }

    /// <summary>Reads a block header.</summary>
    /// <param name="source">The stream to read from.</param>
    /// <param name="header">The buffer for the header.</param>
    /// <param name="uncompressedSize">Receives the size of the block before compression.</param>
    /// <param name="compressedSize">Receives the size of the block after compression.</param>
    /// <returns><see langword="true"/> when a header was found, <see langword="false"/> at the end of the stream.</returns>
    /// <exception cref="FileFormatException">The header is incomplete, has the wrong signature or states an impossible size.</exception>
    private static bool ReadBlockHeader(Stream source, byte[] header, out int uncompressedSize, out int compressedSize)
    {
        uncompressedSize = 0;
        compressedSize = 0;
        var read = ReadFully(source, header);
        if (read == 0)
        {
            return false;
        }

        if (read < header.Length || BinaryPrimitives.ReadUInt32LittleEndian(header) != BlockHeaderToken)
        {
            throw new FileFormatException(SR.CorruptStream);
        }

        var uncompressed = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(ValueSize));
        var compressed = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(ThirdValueOffset));
        if (uncompressed > MaxAllowableBlockSize || compressed > MaxAllowableBlockSize)
        {
            throw new FileFormatException(SR.CorruptStream);
        }

        uncompressedSize = (int)uncompressed;
        compressedSize = (int)compressed;
        return true;
    }

    /// <summary>Reads until the buffer is full or the stream ends.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="buffer">The destination.</param>
    /// <returns>The number of bytes read.</returns>
    private static int ReadFully(Stream stream, Span<byte> buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = stream.Read(buffer[total..]);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
