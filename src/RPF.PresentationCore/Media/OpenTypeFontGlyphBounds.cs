// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads glyph-header bounds from a standalone TrueType font.</summary>
/// <remarks>
/// The supplied array must be an exclusively owned, immutable font snapshot for the lifetime
/// of this instance. With that ownership guarantee, concurrent reads are safe. Glyph outline
/// format and contour contents are intentionally not inspected.
/// </remarks>
internal sealed class OpenTypeFontGlyphBounds
{
    /// <summary>The OpenType CFF font signature.</summary>
    private const uint CffSignature = 0x4F54544F;

    /// <summary>The font header table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The glyph locations table tag.</summary>
    private const uint LocationTag = 0x6C6F6361;

    /// <summary>The glyph data table tag.</summary>
    private const uint GlyphTag = 0x676C7966;

    /// <summary>The offset of indexToLocFormat in the font header.</summary>
    private const int LocationFormatOffset = 50;

    /// <summary>The size of an SFNT word.</summary>
    private const int WordSize = 2;

    /// <summary>The size of an SFNT double word.</summary>
    private const int DWordSize = 4;

    /// <summary>The number of location entries needed for one glyph.</summary>
    private const int LocationEntryCount = 2;

    /// <summary>The multiplier for a short location entry.</summary>
    private const int ShortLocationScale = 2;

    /// <summary>The minimum glyph header length.</summary>
    private const int GlyphHeaderSize = 10;

    /// <summary>The offset of xMin in a glyph header.</summary>
    private const int XMinOffset = 2;

    /// <summary>The offset of yMin in a glyph header.</summary>
    private const int YMinOffset = 4;

    /// <summary>The offset of xMax in a glyph header.</summary>
    private const int XMaxOffset = 6;

    /// <summary>The offset of yMax in a glyph header.</summary>
    private const int YMaxOffset = 8;

    /// <summary>Stores the immutable, exclusively owned font snapshot.</summary>
    private readonly byte[] _data;

    /// <summary>Stores the exclusive glyph index limit.</summary>
    private readonly int _glyphCount;

    /// <summary>Stores the validated location table range, or an empty range.</summary>
    private readonly OpenTypeFontMetrics.TableRange _locations;

    /// <summary>Stores the validated glyph table range, or an empty range.</summary>
    private readonly OpenTypeFontMetrics.TableRange _glyphs;

    /// <summary>Indicates whether location offsets use the short encoding.</summary>
    private readonly bool _shortLocations;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontGlyphBounds"/> class.</summary>
    /// <param name="data">The exclusively owned font snapshot.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="locations">The location table range.</param>
    /// <param name="glyphs">The glyph table range.</param>
    /// <param name="shortLocations">Whether location offsets use the short encoding.</param>
    private OpenTypeFontGlyphBounds(byte[] data, int glyphCount, OpenTypeFontMetrics.TableRange locations, OpenTypeFontMetrics.TableRange glyphs, bool shortLocations)
    {
        _data = data;
        _glyphCount = glyphCount;
        _locations = locations;
        _glyphs = glyphs;
        _shortLocations = shortLocations;
    }

    /// <summary>Creates a reader over an exclusively owned font snapshot.</summary>
    /// <param name="data">The complete standalone SFNT font, which must not be mutated.</param>
    /// <param name="glyphCount">The number of glyphs in the font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>A reader with cached table ranges.</returns>
    /// <exception cref="NotSupportedException">The font is not a supported TrueType font.</exception>
    /// <exception cref="InvalidDataException">The directory or required header is malformed.</exception>
    internal static OpenTypeFontGlyphBounds Create(byte[] data, int glyphCount, int directoryOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegative(glyphCount);
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(directoryOffset)) == CffSignature)
        {
            throw new NotSupportedException("CFF glyph bounds are not supported.");
        }

        var head = OpenTypeFontMetrics.GetTable(data, tables, HeadTag, LocationFormatOffset + WordSize);
        var shortLocations = BinaryPrimitives.ReadInt16BigEndian(head[LocationFormatOffset..]) == 0;
        _ = tables.TryGetValue(LocationTag, out var locations);
        _ = tables.TryGetValue(GlyphTag, out var glyphs);
        return new(data, glyphCount, locations, glyphs, shortLocations);
    }

    /// <summary>Gets the signed difference between the glyph header's xMax and xMin.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The width in design units, or zero if the glyph header is unavailable.</returns>
    internal int GetWidth(ushort glyphIndex)
    {
        var header = GetHeader(glyphIndex);
        if (header.IsEmpty)
        {
            return 0;
        }

        var minimumX = BinaryPrimitives.ReadInt16BigEndian(header[XMinOffset..]);
        var maximumX = BinaryPrimitives.ReadInt16BigEndian(header[XMaxOffset..]);
        return maximumX - minimumX;
    }

    /// <summary>Gets the glyph header's signed yMax value.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The maximum y in design units, or zero if the header is unavailable.</returns>
    internal int GetYMax(ushort glyphIndex)
    {
        var header = GetHeader(glyphIndex);
        return header.IsEmpty ? 0 : BinaryPrimitives.ReadInt16BigEndian(header[YMaxOffset..]);
    }

    /// <summary>Gets the glyph header's signed yMin value.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The minimum y in design units, or zero if the header is unavailable.</returns>
    internal int GetYMin(ushort glyphIndex)
    {
        var header = GetHeader(glyphIndex);
        return header.IsEmpty ? 0 : BinaryPrimitives.ReadInt16BigEndian(header[YMinOffset..]);
    }

    /// <summary>Gets a bounded glyph header without examining its outline.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The header, or an empty span when unavailable.</returns>
    private ReadOnlySpan<byte> GetHeader(ushort glyphIndex)
    {
        var entrySize = _shortLocations ? WordSize : DWordSize;
        var entryOffset = glyphIndex * entrySize;
        if (glyphIndex >= _glyphCount || entryOffset > _locations.Length - (LocationEntryCount * entrySize))
        {
            return default;
        }

        var entries = _data.AsSpan(_locations.Offset + entryOffset);
        var start = _shortLocations ? (uint)BinaryPrimitives.ReadUInt16BigEndian(entries) * ShortLocationScale : BinaryPrimitives.ReadUInt32BigEndian(entries);
        var end = _shortLocations ? (uint)BinaryPrimitives.ReadUInt16BigEndian(entries[entrySize..]) * ShortLocationScale : BinaryPrimitives.ReadUInt32BigEndian(entries[entrySize..]);
        return end < start || end > (uint)_glyphs.Length || end - start < GlyphHeaderSize
            ? default
            : _data.AsSpan(_glyphs.Offset + (int)start, GlyphHeaderSize);
    }
}
