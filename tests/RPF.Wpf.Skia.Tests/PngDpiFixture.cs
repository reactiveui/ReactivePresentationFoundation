// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Builds a valid PNG with controlled physical-density chunks.</summary>
internal static class PngDpiFixture
{
    /// <summary>A one-pixel PNG containing one physical-density chunk.</summary>
    private const string Fixture = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAANSURBVBhXY/jPwPAfAAUAAf+mXJtdAAAAAElFTkSuQmCC";

    /// <summary>The byte offset of the existing density chunk.</summary>
    private const int ChunkOffset = 62;

    /// <summary>The complete density chunk length.</summary>
    private const int ChunkLength = 21;

    /// <summary>Creates a PNG with one density chunk.</summary>
    /// <param name="x">The horizontal density.</param>
    /// <param name="y">The vertical density.</param>
    /// <param name="unit">The density unit.</param>
    /// <returns>The encoded image.</returns>
    internal static byte[] Create(uint x, uint y, byte unit)
    {
        var data = Convert.FromBase64String(Fixture);
        WriteChunk(data.AsSpan(ChunkOffset, ChunkLength), x, y, unit);
        return data;
    }

    /// <summary>Creates a PNG with two density chunks before image data.</summary>
    /// <param name="x">The last horizontal density.</param>
    /// <param name="y">The last vertical density.</param>
    /// <param name="unit">The last density unit.</param>
    /// <returns>The encoded image.</returns>
    internal static byte[] CreateDuplicate(uint x, uint y, byte unit)
    {
        const uint InitialX = 1000;
        const uint InitialY = 2000;
        var original = Create(InitialX, InitialY, 1);
        var data = new byte[original.Length + ChunkLength];
        original.AsSpan(0, ChunkOffset + ChunkLength).CopyTo(data);
        WriteChunk(data.AsSpan(ChunkOffset + ChunkLength, ChunkLength), x, y, unit);
        original.AsSpan(ChunkOffset + ChunkLength).CopyTo(data.AsSpan(ChunkOffset + ChunkLength + ChunkLength));
        return data;
    }

    /// <summary>Creates a PNG without a density chunk or with the chunk after image data.</summary>
    /// <param name="afterData">Whether to move the chunk after image data.</param>
    /// <returns>The encoded image.</returns>
    internal static byte[] CreateWithoutPreDataDensity(bool afterData)
    {
        const int EndChunkLength = 12;
        var original = Convert.FromBase64String(Fixture);
        var data = new byte[original.Length - (afterData ? 0 : ChunkLength)];
        original.AsSpan(0, ChunkOffset).CopyTo(data);
        int remaining = original.Length - ChunkOffset - ChunkLength - (afterData ? EndChunkLength : 0);
        original.AsSpan(ChunkOffset + ChunkLength, remaining).CopyTo(data.AsSpan(ChunkOffset));
        if (afterData)
        {
            original.AsSpan(ChunkOffset, ChunkLength).CopyTo(data.AsSpan(ChunkOffset + remaining));
            original.AsSpan(original.Length - EndChunkLength).CopyTo(data.AsSpan(data.Length - EndChunkLength));
        }

        return data;
    }

    /// <summary>Writes a physical-density chunk and its PNG CRC.</summary>
    /// <param name="chunk">The output chunk.</param>
    /// <param name="x">The horizontal density.</param>
    /// <param name="y">The vertical density.</param>
    /// <param name="unit">The unit.</param>
    private static void WriteChunk(Span<byte> chunk, uint x, uint y, byte unit)
    {
        const int Size = 9;
        const int TypeOffset = 4;
        const int DataOffset = 8;
        const int YOffset = 12;
        const int UnitOffset = 16;
        const int CrcOffset = 17;
        const int CrcInputLength = 13;
        BinaryPrimitives.WriteUInt32BigEndian(chunk, Size);
        "pHYs"u8.CopyTo(chunk[TypeOffset..]);
        BinaryPrimitives.WriteUInt32BigEndian(chunk[DataOffset..], x);
        BinaryPrimitives.WriteUInt32BigEndian(chunk[YOffset..], y);
        chunk[UnitOffset] = unit;
        BinaryPrimitives.WriteUInt32BigEndian(chunk[CrcOffset..], Crc(chunk.Slice(TypeOffset, CrcInputLength)));
    }

    /// <summary>Computes the CRC-32 required by the PNG chunk format.</summary>
    /// <param name="bytes">The chunk type and payload.</param>
    /// <returns>The CRC.</returns>
    private static uint Crc(ReadOnlySpan<byte> bytes)
    {
        const uint Polynomial = 0xEDB88320;
        const int BitsPerByte = 8;
        uint value = uint.MaxValue;
        foreach (byte item in bytes)
        {
            value ^= item;
            for (int bit = 0; bit < BitsPerByte; bit++)
            {
                value = (value >> 1) ^ (Polynomial & (uint)-(int)(value & 1));
            }
        }

        return ~value;
    }
}
