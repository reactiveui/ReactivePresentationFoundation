// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests portable PNG serialization independently of a graphics host.</summary>
public sealed class BgraPngEncoderTests
{
    /// <summary>The source BGRA rows, including a transparent pixel with nonzero color.</summary>
    private static readonly byte[] Pixels = [0, 0, 255, 255, 255, 0, 0, 128, 7, 11, 17, 0, 30, 40, 50, 255];

    /// <summary>The expected PNG filter bytes followed by unpremultiplied RGBA rows.</summary>
    private static readonly byte[] ExpectedRows = [0, 255, 0, 0, 255, 0, 0, 255, 128, 0, 17, 11, 7, 0, 50, 40, 30, 255];

    /// <summary>Checks PNG chunks, zlib data, pixel order and representable resolution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodePreservesRowsAndDensity()
    {
        const int Width = 2;
        const int Height = 2;
        const int DpiX = 120;
        const int DpiY = 144;
        const uint ExpectedX = 4724;
        const uint ExpectedY = 5669;
        var png = BgraPngEncoder.Encode(Pixels, Width, Height, DpiX, DpiY);
        var density = FindChunk(png, "pHYs"u8);
        await Assert.That(BinaryPrimitives.ReadUInt32BigEndian(density)).IsEqualTo(ExpectedX);
        await Assert.That(BinaryPrimitives.ReadUInt32BigEndian(density.AsSpan(sizeof(uint)))).IsEqualTo(ExpectedY);
        await Assert.That(density[8]).IsEqualTo((byte)1);
        var compressed = FindChunk(png, "IDAT"u8);
        await using var input = new MemoryStream(compressed);
        await using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        var rows = new byte[ExpectedRows.Length];
        zlib.ReadExactly(rows);
        await Assert.That(rows.SequenceEqual(ExpectedRows)).IsTrue();
        await Assert.That(zlib.ReadByte()).IsEqualTo(-1);
    }

    /// <summary>Unrepresentable density is omitted instead of wrapping the PNG field.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExcessiveDensityIsOmitted()
    {
        const int Width = 2;
        const int Height = 2;
        var png = BgraPngEncoder.Encode(Pixels, Width, Height, double.MaxValue, 0);
        await Assert.That(HasChunk(png, "pHYs"u8)).IsFalse();
    }

    /// <summary>Checks the sequence of complete PNG chunks for a type.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="type">The four-byte chunk type.</param>
    /// <returns>Whether the type is present.</returns>
    private static bool HasChunk(byte[] png, ReadOnlySpan<byte> type) => FindChunkOrNull(png, type) is not null;

    /// <summary>Finds a required PNG chunk.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="type">The four-byte chunk type.</param>
    /// <returns>The chunk payload.</returns>
    private static byte[] FindChunk(byte[] png, ReadOnlySpan<byte> type) => FindChunkOrNull(png, type) ?? throw new InvalidOperationException("The PNG chunk is missing.");

    /// <summary>Finds a PNG chunk by type.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="type">The four-byte chunk type.</param>
    /// <returns>The chunk payload, if present.</returns>
    private static byte[]? FindChunkOrNull(byte[] png, ReadOnlySpan<byte> type)
    {
        const int SignatureLength = 8;
        const int ChunkOverhead = 12;
        const int DataOffset = 8;
        int length = 0;
        for (int offset = SignatureLength; offset <= png.Length - ChunkOverhead; offset += ChunkOverhead + length)
        {
            length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            if (png.AsSpan(offset + sizeof(uint), sizeof(uint)).SequenceEqual(type))
            {
                return png.AsSpan(offset + DataOffset, length).ToArray();
            }
        }

        return null;
    }
}
