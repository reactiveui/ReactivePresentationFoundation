// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the table directory of one SFNT face.</summary>
internal sealed class TrueTypeTableDirectory
{
    /// <summary>The offset of the table count in the offset table.</summary>
    private const int TableCountOffset = 4;

    /// <summary>The size of the offset table.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of one table record.</summary>
    private const int RecordSize = 16;

    /// <summary>The offset of the table offset within a record.</summary>
    private const int RecordOffsetField = 8;

    /// <summary>The offset of the table length within a record.</summary>
    private const int RecordLengthField = 12;

    /// <summary>The table ranges by tag.</summary>
    private readonly Dictionary<uint, (int Offset, int Length)> _tables = [];

    /// <summary>The complete font bytes.</summary>
    private readonly byte[] _bytes;

    /// <summary>Initializes a new instance of the <see cref="TrueTypeTableDirectory"/> class.</summary>
    /// <param name="bytes">The complete font bytes.</param>
    /// <param name="directoryOffset">The offset of the face's offset table.</param>
    /// <exception cref="InvalidDataException">The directory is truncated or references data outside the font.</exception>
    internal TrueTypeTableDirectory(byte[] bytes, int directoryOffset)
    {
        _bytes = bytes;
        if ((long)directoryOffset + HeaderSize > bytes.Length)
        {
            throw new InvalidDataException("The font table directory is truncated.");
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(directoryOffset + TableCountOffset));
        for (var index = 0; index < count; index++)
        {
            ReadRecord(directoryOffset + HeaderSize + (index * RecordSize));
        }
    }

    /// <summary>Copies a table when it is present.</summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table bytes, or null when the font has no such table.</returns>
    internal byte[]? Find(uint tag) =>
        _tables.TryGetValue(tag, out var range) ? _bytes.AsSpan(range.Offset, range.Length).ToArray() : null;

    /// <summary>Copies a required table.</summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table bytes.</returns>
    /// <exception cref="NotSupportedException">The font has no such table.</exception>
    internal byte[] Require(uint tag) =>
        Find(tag) ?? throw new NotSupportedException("Only fonts with TrueType outlines can be subset.");

    /// <summary>Reads and validates one table record.</summary>
    /// <param name="record">The record offset.</param>
    private void ReadRecord(int record)
    {
        if ((long)record + RecordSize > _bytes.Length)
        {
            throw new InvalidDataException("The font table directory is truncated.");
        }

        var span = _bytes.AsSpan(record);
        var offset = BinaryPrimitives.ReadUInt32BigEndian(span[RecordOffsetField..]);
        var length = BinaryPrimitives.ReadUInt32BigEndian(span[RecordLengthField..]);
        if ((long)offset + length > _bytes.Length)
        {
            throw new InvalidDataException("A font table extends beyond the end of the font.");
        }

        _tables[BinaryPrimitives.ReadUInt32BigEndian(span)] = ((int)offset, (int)length);
    }
}
