// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads optional default-instance vertical metrics without synthesizing absent data.</summary>
/// <remarks>
/// Supports vhea versions 1.0 and 1.1 and the complete compressed vmtx arrays.
/// Values remain in design units. Variations, VORG, CFF origins, black-box-derived
/// bottom bearings and platform fallback metrics are outside this reader's contract.
/// Header extrema are retained as declared, rather than checked against glyph outlines.
/// </remarks>
internal sealed partial class OpenTypeVerticalMetrics
{
    /// <summary>The expanded advance heights indexed by glyph ID.</summary>
    private readonly ushort[] _advances;

    /// <summary>The signed top side bearings indexed by glyph ID.</summary>
    private readonly short[] _bearings;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVerticalMetrics"/> class.</summary>
    /// <param name="header">The validated raw vertical header.</param>
    /// <param name="advances">The owned expanded advances.</param>
    /// <param name="bearings">The owned top side bearings.</param>
    private OpenTypeVerticalMetrics(VerticalHeader header, ushort[] advances, short[] bearings)
    {
        Header = header;
        _advances = advances;
        _bearings = bearings;
    }

    /// <summary>Gets the raw versioned vertical header fields.</summary>
    internal VerticalHeader Header { get; }

    /// <summary>Gets the complete glyph count, including the missing glyph.</summary>
    internal int GlyphCount => _advances.Length;

    /// <summary>Reads existing vertical tables without changing the horizontal metric contract.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The immutable metrics, or null when both vertical tables are absent.</returns>
    /// <exception cref="InvalidDataException">A table pair, glyph count, layout or metric array is malformed.</exception>
    /// <exception cref="NotSupportedException">The container or vhea version is unsupported.</exception>
    internal static OpenTypeVerticalMetrics? Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        var hasHeader = tables.ContainsKey(VheaTag);
        var hasMetrics = tables.ContainsKey(VmtxTag);
        if (!hasHeader && !hasMetrics)
        {
            return null;
        }

        Require(hasHeader && hasMetrics);
        var vhea = OpenTypeFontMetrics.GetTable(data, tables, VheaTag, HeaderLength);
        var header = ReadHeader(vhea);
        var glyphCount = ReadGlyphCount(OpenTypeFontMetrics.GetTable(data, tables, MaxpTag, MaximumProfilePrefixLength));
        var metricCount = U16(vhea, MetricCountOffset);
        Require(metricCount != 0 && metricCount <= glyphCount);
        var requiredLength = (MetricRecordLength * metricCount) + (WordSize * (glyphCount - metricCount));
        var vmtx = OpenTypeFontMetrics.GetTable(data, tables, VmtxTag, requiredLength);
        var advances = new ushort[glyphCount];
        var bearings = new short[glyphCount];
        for (var i = 0; i < glyphCount; i++)
        {
            advances[i] = U16(vmtx, MetricRecordLength * Math.Min(i, metricCount - 1));
            var position = i < metricCount ? (MetricRecordLength * i) + WordSize : (MetricRecordLength * metricCount) + (WordSize * (i - metricCount));
            bearings[i] = I16(vmtx, position);
        }

        return new(header, advances, bearings);
    }

    /// <summary>Gets an unscaled default-instance advance height.</summary>
    /// <param name="glyphId">The glyph ID.</param>
    /// <returns>The unsigned design-unit advance.</returns>
    internal ushort GetAdvanceHeight(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _advances[glyphId];
    }

    /// <summary>Gets an unscaled default-instance top side bearing.</summary>
    /// <param name="glyphId">The glyph ID.</param>
    /// <returns>The signed design-unit bearing.</returns>
    internal short GetTopSideBearing(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _bearings[glyphId];
    }

    /// <summary>Reads the versioned vertical header after validating reserved fields.</summary>
    /// <param name="vhea">The complete minimum-sized header.</param>
    /// <returns>The raw header fields.</returns>
    private static VerticalHeader ReadHeader(ReadOnlySpan<byte> vhea)
    {
        var version = U32(vhea, 0);
        if (version is not (VersionOne or VersionOnePointOne))
        {
            throw new NotSupportedException("The vhea table version is unsupported.");
        }

        Require(version != VersionOne || I16(vhea, LineGapOffset) == 0);
        for (var offset = ReservedStart; offset <= MetricFormatOffset; offset += WordSize)
        {
            Require(U16(vhea, offset) == 0);
        }

        return new(
            version,
            I16(vhea, AscentOffset),
            I16(vhea, DescentOffset),
            I16(vhea, LineGapOffset),
            U16(vhea, AdvanceMaxOffset),
            I16(vhea, MinimumTopOffset),
            I16(vhea, MinimumBottomOffset),
            I16(vhea, MaximumExtentOffset));
    }

    /// <summary>Reads a nonzero glyph count from a supported maxp layout.</summary>
    /// <param name="maxp">The maximum-profile table, at least six bytes long.</param>
    /// <returns>The validated glyph count.</returns>
    private static ushort ReadGlyphCount(ReadOnlySpan<byte> maxp)
    {
        var version = U32(maxp, 0);
        Require(version == 0x00005000 || (version == 0x00010000 && maxp.Length >= TrueTypeMaximumProfileLength));
        var count = U16(maxp, GlyphCountOffset);
        Require(count != 0);
        return count;
    }

    /// <summary>Reads an unsigned big-endian word from a validated table layout.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Reads a signed big-endian word from a validated table layout.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The signed word.</returns>
    private static short I16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16BigEndian(data[offset..]);

    /// <summary>Reads an unsigned big-endian double word from a validated layout.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned double word.</returns>
    private static uint U32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Rejects malformed vertical table pairs, fields and metric arrays.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The SFNT vertical metrics contain missing, truncated or inconsistent data.");
    }
}
