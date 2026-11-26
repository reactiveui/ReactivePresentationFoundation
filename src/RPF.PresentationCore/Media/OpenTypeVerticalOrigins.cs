// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the vertical origins of the VORG table of a CFF or CFF2 OpenType font.</summary>
/// <remarks>
/// The OpenType specification (VORG, "Vertical Origin Table") lets an application take the y coordinate of the vertical origin of a
/// glyph from this table instead of computing it from the glyph bounds and the top side bearing of the vmtx table. RPF takes it from the table.
/// </remarks>
internal sealed class OpenTypeVerticalOrigins
{
    /// <summary>The VORG table tag.</summary>
    private const uint VorgTag = 0x564F5247;

    /// <summary>The length of the fixed part of the table.</summary>
    private const int HeaderLength = 8;

    /// <summary>The offset of the default origin.</summary>
    private const int DefaultOriginOffset = 4;

    /// <summary>The offset of the number of records.</summary>
    private const int CountOffset = 6;

    /// <summary>The length of a record.</summary>
    private const int RecordLength = 4;

    /// <summary>The glyph index of each record, in ascending order.</summary>
    private readonly ushort[] _glyphs;

    /// <summary>The vertical origin of each record.</summary>
    private readonly short[] _origins;

    /// <summary>The origin of the glyphs without a record.</summary>
    private readonly short _defaultOrigin;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVerticalOrigins"/> class.</summary>
    /// <param name="defaultOrigin">The origin of the glyphs without a record.</param>
    /// <param name="glyphs">The glyph indices of the records.</param>
    /// <param name="origins">The origins of the records.</param>
    private OpenTypeVerticalOrigins(short defaultOrigin, ushort[] glyphs, short[] origins)
    {
        _defaultOrigin = defaultOrigin;
        _glyphs = glyphs;
        _origins = origins;
    }

    /// <summary>Reads the VORG table of a face.</summary>
    /// <param name="data">The complete font bytes.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset.</param>
    /// <returns>The origins, or null when the face has no readable VORG table.</returns>
    internal static OpenTypeVerticalOrigins? Parse(ReadOnlySpan<byte> data, int directoryOffset)
    {
        var range = OpenTypeFontMetrics.FindTableRange(data, directoryOffset, VorgTag);
        if (range is not { } found || found.Length < HeaderLength)
        {
            return null;
        }

        var table = data.Slice(found.Offset, found.Length);
        var count = BinaryPrimitives.ReadUInt16BigEndian(table[CountOffset..]);
        if (BinaryPrimitives.ReadUInt16BigEndian(table) != 1 || table.Length < HeaderLength + (count * RecordLength))
        {
            return null;
        }

        var glyphs = new ushort[count];
        var origins = new short[count];
        for (var i = 0; i < count; i++)
        {
            var record = table[(HeaderLength + (i * RecordLength))..];
            glyphs[i] = BinaryPrimitives.ReadUInt16BigEndian(record);
            origins[i] = BinaryPrimitives.ReadInt16BigEndian(record[sizeof(ushort)..]);
            if (i > 0 && glyphs[i] <= glyphs[i - 1])
            {
                return null;
            }
        }

        return new(BinaryPrimitives.ReadInt16BigEndian(table[DefaultOriginOffset..]), glyphs, origins);
    }

    /// <summary>Gets the y coordinate of the vertical origin of a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The coordinate in design units.</returns>
    internal int GetOrigin(ushort glyphIndex)
    {
        var index = Array.BinarySearch(_glyphs, glyphIndex);
        return index >= 0 ? _origins[index] : _defaultOrigin;
    }
}
