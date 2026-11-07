// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads explicit default-instance vertical metrics without retaining font data.</summary>
internal sealed class OpenTypeFontVerticalMetrics
{
    /// <summary>The SFNT offset table length.</summary>
    private const int HeaderLength = 12;

    /// <summary>The SFNT table directory entry length.</summary>
    private const int EntryLength = 16;

    /// <summary>The offset of a table's position within a directory entry.</summary>
    private const int TableOffsetPosition = 8;

    /// <summary>The offset of a table's length within a directory entry.</summary>
    private const int TableLengthPosition = 12;

    /// <summary>The mask for four-byte table alignment.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The vertical header table tag.</summary>
    private const uint HeaderTag = 0x76686561;

    /// <summary>The vertical metrics table tag.</summary>
    private const uint MetricsTag = 0x766D7478;

    /// <summary>The minimum vertical header length.</summary>
    private const int VerticalHeaderLength = 36;

    /// <summary>The vertical metric count offset.</summary>
    private const int MetricCountOffset = 34;

    /// <summary>The length of a long vertical metric.</summary>
    private const int MetricLength = 4;

    /// <summary>The length of a side bearing.</summary>
    private const int BearingLength = 2;

    /// <summary>Stores expanded unsigned advance heights.</summary>
    private readonly ushort[] _advances;

    /// <summary>Stores expanded signed top side bearings.</summary>
    private readonly short[] _bearings;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontVerticalMetrics"/> class.</summary>
    /// <param name="advances">The validated advance heights.</param>
    /// <param name="bearings">The validated top side bearings.</param>
    private OpenTypeFontVerticalMetrics(ushort[] advances, short[] bearings)
    {
        _advances = advances;
        _bearings = bearings;
    }

    /// <summary>Gets the number of glyphs in the expanded metrics.</summary>
    internal int GlyphCount => _advances.Length;

    /// <summary>Reads explicit vertical metrics, or selects synthesized metrics when absent.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="glyphCount">The validated font glyph count.</param>
    /// <returns>The explicit metrics, or null when WPF synthesizes vertical metrics.</returns>
    /// <exception cref="FileFormatException">The directory or explicit vertical metrics are malformed.</exception>
    /// <remarks>Header versions, reserved fields and metric format do not affect WPF's selection.</remarks>
    internal static OpenTypeFontVerticalMetrics? Parse(ReadOnlySpan<byte> data, int glyphCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(glyphCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(glyphCount, ushort.MaxValue);
        Require(data.Length >= HeaderLength);
        var tableCount = U16(data, MetricLength);
        var directoryEnd = HeaderLength + (EntryLength * tableCount);
        Require(directoryEnd <= data.Length);
        var header = FindTable(data, tableCount, HeaderTag);
        var metrics = FindTable(data, tableCount, MetricsTag);
        if (header.Length < VerticalHeaderLength || metrics.Length == 0)
        {
            return null;
        }

        ValidateRange(header.Offset, header.Length, directoryEnd, data.Length);
        ValidateRange(metrics.Offset, metrics.Length, directoryEnd, data.Length);
        var vhea = data.Slice((int)header.Offset, (int)header.Length);
        var metricCount = U16(vhea, MetricCountOffset);
        Require(metricCount != 0 && metricCount <= glyphCount);
        var requiredLength = (MetricLength * metricCount) + (BearingLength * (glyphCount - metricCount));
        Require(metrics.Length >= requiredLength);
        var vmtx = data.Slice((int)metrics.Offset, (int)metrics.Length);
        var advances = new ushort[glyphCount];
        var bearings = new short[glyphCount];
        for (var i = 0; i < glyphCount; i++)
        {
            advances[i] = U16(vmtx, MetricLength * Math.Min(i, metricCount - 1));
            var bearingOffset = i < metricCount
                ? (MetricLength * i) + BearingLength
                : (MetricLength * metricCount) + (BearingLength * (i - metricCount));
            bearings[i] = BinaryPrimitives.ReadInt16BigEndian(vmtx[bearingOffset..]);
        }

        return new(advances, bearings);
    }

    /// <summary>Gets the unsigned advance height in design units.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <returns>The advance height.</returns>
    internal ushort GetAdvanceHeight(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _advances[glyphId];
    }

    /// <summary>Gets the signed top side bearing in design units.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <returns>The top side bearing.</returns>
    internal short GetTopSideBearing(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _bearings[glyphId];
    }

    /// <summary>Finds a requested table without interpreting unrelated tables.</summary>
    /// <param name="data">The complete font with a validated directory length.</param>
    /// <param name="tableCount">The directory entry count.</param>
    /// <param name="tag">The requested table tag.</param>
    /// <returns>The table range, or an empty range when absent.</returns>
    private static (uint Offset, uint Length) FindTable(ReadOnlySpan<byte> data, int tableCount, uint tag)
    {
        for (var i = 0; i < tableCount; i++)
        {
            var entry = HeaderLength + (EntryLength * i);
            if (BinaryPrimitives.ReadUInt32BigEndian(data[entry..]) == tag)
            {
                return (BinaryPrimitives.ReadUInt32BigEndian(data[(entry + TableOffsetPosition)..]), BinaryPrimitives.ReadUInt32BigEndian(data[(entry + TableLengthPosition)..]));
            }
        }

        return default;
    }

    /// <summary>Validates a selected table's physical bounds using the SFNT directory rules.</summary>
    /// <param name="offset">The table offset.</param>
    /// <param name="length">The table length.</param>
    /// <param name="directoryEnd">The first byte after the directory.</param>
    /// <param name="dataLength">The complete font length.</param>
    private static void ValidateRange(uint offset, uint length, int directoryEnd, int dataLength) =>
        Require(offset >= directoryEnd && (offset & AlignmentMask) == 0 && offset <= dataLength && length <= dataLength - offset);

    /// <summary>Reads an unsigned big-endian word at a validated offset.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Rejects malformed explicit vertical metrics.</summary>
    /// <param name="condition">Whether the required condition holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new FileFormatException("The font's vertical metrics are malformed.");
    }
}
