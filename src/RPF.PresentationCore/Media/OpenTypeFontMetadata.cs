// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads raw default-instance face metadata without platform metric synthesis.</summary>
/// <remarks>
/// Head and hhea are required. Missing OS/2 and post tables remain absent.
/// Only the common post header is consumed; glyph-name payloads are not validated.
/// Names, WPF fallbacks, simulation, variation adjustments, outlines and subsetting are outside this reader's contract.
/// </remarks>
internal sealed partial class OpenTypeFontMetadata
{
    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontMetadata"/> class.</summary>
    /// <param name="head">The validated font header.</param>
    /// <param name="hhea">The validated horizontal header.</param>
    /// <param name="os2">The optional OS/2 fields.</param>
    /// <param name="post">The optional post header.</param>
    private OpenTypeFontMetadata(ReadOnlySpan<byte> head, ReadOnlySpan<byte> hhea, OpenTypeOs2Metadata? os2, OpenTypePostMetadata? post)
    {
        UnitsPerEm = U16(head, UnitsPerEmOffset);
        FontRevisionRaw = I32(head, FontRevisionOffset);
        MacStyleFlags = U16(head, MacStyleOffset);
        Horizontal = new(I16(hhea, AscentOffset), I16(hhea, DescentOffset), I16(hhea, LineGapOffset));
        Os2 = os2;
        Post = post;
    }

    /// <summary>Gets the validated head design scale.</summary>
    internal ushort UnitsPerEm { get; }

    /// <summary>Gets the raw signed 16.16 head revision, rather than the localized name version.</summary>
    internal int FontRevisionRaw { get; }

    /// <summary>Gets the uninterpreted head macStyle bits.</summary>
    internal ushort MacStyleFlags { get; }

    /// <summary>Gets the raw horizontal-header line fields.</summary>
    internal OpenTypeHorizontalMetrics Horizontal { get; }

    /// <summary>Gets OS/2 metadata, or null when the table is absent.</summary>
    internal OpenTypeOs2Metadata? Os2 { get; }

    /// <summary>Gets the post header, or null when the table is absent.</summary>
    internal OpenTypePostMetadata? Post { get; }

    /// <summary>Reads known metadata tables while preserving raw values and field absence.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The immutable metadata snapshot.</returns>
    /// <exception cref="InvalidDataException">A required table or consumed field is truncated or malformed.</exception>
    /// <exception cref="NotSupportedException">The container or an optional table version is unsupported.</exception>
    internal static OpenTypeFontMetadata Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        var head = OpenTypeFontMetrics.GetTable(data, tables, 0x68656164, HeadLength);
        var hhea = OpenTypeFontMetrics.GetTable(data, tables, 0x68686561, HorizontalHeaderLength);
        Require(U32(head, 0) == 0x00010000 && U32(head, HeadMagicOffset) == 0x5F0F3CF5);
        Require(U16(head, UnitsPerEmOffset) is >= MinimumUnitsPerEm and <= MaximumUnitsPerEm);
        Require(U32(hhea, 0) == 0x00010000 && U16(hhea, MetricFormatOffset) == 0);
        var os2 = tables.TryGetValue(0x4F532F32, out var os2Range) ? ReadOs2(data.Slice(os2Range.Offset, os2Range.Length)) : null;
        var post = tables.TryGetValue(0x706F7374, out var postRange) ? ReadPost(data.Slice(postRange.Offset, postRange.Length)) : null;
        return new(head, hhea, os2, post);
    }

    /// <summary>Reads OS/2 fields present in the declared supported version.</summary>
    /// <param name="table">The complete OS/2 table.</param>
    /// <returns>The raw metadata.</returns>
    private static OpenTypeOs2Metadata ReadOs2(ReadOnlySpan<byte> table)
    {
        Require(table.Length >= WordSize);
        var version = U16(table, 0);
        var minimum = GetOs2MinimumLength(version);
        Require(table.Length >= minimum);
        if (version == 0)
        {
            Require(table.Length == LegacyOs2Length || table.Length >= Os2VersionZeroLength);
        }

        OpenTypeTypographicMetrics? typographic = table.Length >= Os2VersionZeroLength
            ? new(I16(table, TypoAscentOffset), I16(table, TypoDescentOffset), I16(table, TypoLineGapOffset), U16(table, WinAscentOffset), U16(table, WinDescentOffset))
            : null;
        OpenTypeLetterHeights? heights = version >= Os2LetterHeightVersion ? new(I16(table, XHeightOffset), I16(table, CapHeightOffset)) : null;
        OpenTypeOpticalSizes? optical = version == Os2OpticalSizeVersion ? new(U16(table, LowerOpticalOffset), U16(table, UpperOpticalOffset)) : null;
        return new(
            version,
            U16(table, WeightOffset),
            U16(table, WidthOffset),
            U16(table, EmbeddingOffset),
            U16(table, SelectionOffset),
            new(I16(table, StrikeoutPositionOffset), I16(table, StrikeoutSizeOffset)),
            typographic,
            heights,
            optical);
    }

    /// <summary>Finds the readable minimum for a known OS/2 version.</summary>
    /// <param name="version">The declared version.</param>
    /// <returns>The minimum table size.</returns>
    private static int GetOs2MinimumLength(ushort version) => version switch
    {
        0 => LegacyOs2Length,
        1 => Os2VersionOneLength,
        Os2LetterHeightVersion or Os2VersionThree or Os2VersionFour => Os2VersionTwoLength,
        Os2OpticalSizeVersion => Os2VersionFiveLength,
        _ => throw new NotSupportedException("The OS/2 table version is unsupported."),
    };

    /// <summary>Reads the common header of a supported OpenType post format.</summary>
    /// <param name="table">The complete post table.</param>
    /// <returns>The raw post header.</returns>
    private static OpenTypePostMetadata ReadPost(ReadOnlySpan<byte> table)
    {
        Require(table.Length >= PostHeaderLength);
        var version = U32(table, 0);
        if (version is not (0x00010000 or 0x00020000 or 0x00025000 or 0x00030000))
        {
            throw new NotSupportedException("The post table version is unsupported.");
        }

        return new(version, I32(table, ItalicAngleOffset), new(I16(table, UnderlinePositionOffset), I16(table, UnderlineThicknessOffset)), U32(table, FixedPitchOffset));
    }

    /// <summary>Reads an unsigned big-endian word after validating its containing layout.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Reads a signed big-endian word after validating its containing layout.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The signed word.</returns>
    private static short I16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16BigEndian(data[offset..]);

    /// <summary>Reads an unsigned big-endian double word after validating its containing layout.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned double word.</returns>
    private static uint U32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Reads a signed big-endian double word after validating its containing layout.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The signed double word.</returns>
    private static int I32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt32BigEndian(data[offset..]);

    /// <summary>Rejects malformed metadata before reading any field outside its bounds.</summary>
    /// <param name="condition">Whether the metadata invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The SFNT face metadata contains missing, truncated or inconsistent data.");
    }
}
