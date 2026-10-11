// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.FontOracle;

/// <summary>Builds independent embedding-rights payloads, including native short-table edge cases.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint EmbeddingOs2Tag = 0x4F532F32;

    /// <summary>The font header tag.</summary>
    private const uint EmbeddingHeadTag = 0x68656164;

    /// <summary>The embedding flags' byte offset in OS/2.</summary>
    private const int EmbeddingFlagsOffset = 8;

    /// <summary>The observed short length that leaves the low flags byte in alignment padding.</summary>
    private const int EmbeddingPaddedLength = 9;

    /// <summary>Creates a uniquely named fixture with a controlled OS/2 table and repaired checksums.</summary>
    /// <param name="flags">The complete independent fsType word.</param>
    /// <param name="tableLength">The declared OS/2 byte count; null removes the table.</param>
    /// <param name="paddingByte">The first physical alignment byte after a nine-byte OS/2 table.</param>
    /// <returns>The rebuilt standalone font bytes.</returns>
    internal static byte[] CreateEmbedding(int flags, int? tableLength = Os2Size, byte paddingByte = 0)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        if (tableLength is { } length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(length);
            var os2 = Os2();
            U16(os2, EmbeddingFlagsOffset, flags);
            Array.Resize(ref os2, length);
            tables[EmbeddingOs2Tag] = os2;
        }
        else
        {
            _ = tables.Remove(EmbeddingOs2Tag);
        }

        U32(tables[EmbeddingHeadTag], 0x08, 0);
        var font = Wrap(tables);
        if (tableLength == EmbeddingPaddedLength && paddingByte != 0)
        {
            SetEmbeddingPadding(font, paddingByte);
        }

        return font;
    }

    /// <summary>Repairs table and whole-font checksums after setting a deliberately nonzero physical padding byte.</summary>
    /// <param name="font">The exclusively owned wrapped fixture bytes.</param>
    /// <param name="paddingByte">The observed low flags byte beyond the declared OS/2 table.</param>
    private static void SetEmbeddingPadding(byte[] font, byte paddingByte)
    {
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(0x04));
        var headOffset = 0;
        for (var index = 0; index < tableCount; index++)
        {
            var record = DirectoryHeaderSize + (index * DirectoryRecordSize);
            var tag = BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record));
            var offset = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + 0x08)));
            if (tag == EmbeddingHeadTag)
            {
                headOffset = offset;
            }
            else if (tag == EmbeddingOs2Tag)
            {
                font[offset + EmbeddingPaddedLength] = paddingByte;
                U32(font, record + 0x04, Checksum(font.AsSpan(offset, Align(EmbeddingPaddedLength))));
            }
        }

        U32(font, headOffset + 0x08, 0);
        U32(font, headOffset + 0x08, unchecked(0xB1B0AFBA - Checksum(font)));
    }
}
