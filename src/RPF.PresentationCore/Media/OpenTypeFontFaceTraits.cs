// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the default face weight, stretch, and style using WPF's OpenType rules.</summary>
/// <param name="Weight">The normalized OpenType weight.</param>
/// <param name="Stretch">The normalized OpenType width class.</param>
/// <param name="Style">The style code: normal (0), oblique (1), or italic (2).</param>
internal readonly record struct OpenTypeFontFaceTraits(int Weight, int Stretch, int Style)
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The head table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The minimum OS/2 length used for face classification.</summary>
    private const int Os2MinimumLength = 78;

    /// <summary>The minimum head length needed to read macStyle.</summary>
    private const int HeadMinimumLength = 46;

    /// <summary>The OS/2 version offset.</summary>
    private const int VersionOffset = 0;

    /// <summary>The OS/2 usWeightClass offset.</summary>
    private const int WeightOffset = 4;

    /// <summary>The OS/2 usWidthClass offset.</summary>
    private const int WidthOffset = 6;

    /// <summary>The OS/2 fsSelection offset.</summary>
    private const int SelectionOffset = 62;

    /// <summary>The head macStyle offset.</summary>
    private const int MacStyleOffset = 44;

    /// <summary>The fsSelection italic bit.</summary>
    private const int SelectionItalic = 0x0001;

    /// <summary>The fsSelection bold bit.</summary>
    private const int SelectionBold = 0x0020;

    /// <summary>The fsSelection oblique bit introduced in OS/2 version 4.</summary>
    private const int SelectionOblique = 0x0200;

    /// <summary>The head macStyle bold bit.</summary>
    private const int MacStyleBold = 0x0001;

    /// <summary>The head macStyle italic bit.</summary>
    private const int MacStyleItalic = 0x0002;

    /// <summary>The OS/2 version introducing the oblique selection bit.</summary>
    private const int ObliqueVersion = 4;

    /// <summary>The normal font weight.</summary>
    private const int NormalWeight = 400;

    /// <summary>The bold font weight.</summary>
    private const int BoldWeight = 700;

    /// <summary>The highest weight promoted by the bold selection bit.</summary>
    private const int BoldPromotionLimit = 500;

    /// <summary>The largest normalized weight.</summary>
    private const int MaximumWeight = 999;

    /// <summary>The width class representing normal stretch.</summary>
    private const int NormalStretch = 5;

    /// <summary>The largest width class and legacy weight class.</summary>
    private const int MaximumClass = 9;

    /// <summary>The conversion factor for legacy weight classes.</summary>
    private const int LegacyWeightScale = 100;

    /// <summary>The normal style code.</summary>
    private const int NormalStyle = 0;

    /// <summary>The oblique style code.</summary>
    private const int ObliqueStyle = 1;

    /// <summary>The italic style code.</summary>
    private const int ItalicStyle = 2;

    /// <summary>Parses face classification without retaining the font data.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The normalized face traits.</returns>
    /// <exception cref="InvalidDataException">The directory or required fallback table is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported.</exception>
    internal static OpenTypeFontFaceTraits Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (tables.TryGetValue(Os2Tag, out var os2Range) && os2Range.Length >= Os2MinimumLength)
        {
            return ReadOs2(OpenTypeFontMetrics.GetTable(data, tables, Os2Tag, Os2MinimumLength));
        }

        var head = OpenTypeFontMetrics.GetTable(data, tables, HeadTag, HeadMinimumLength);
        var macStyle = ReadUInt16(head, MacStyleOffset);
        return new(
            (macStyle & MacStyleBold) != 0 ? BoldWeight : NormalWeight,
            NormalStretch,
            (macStyle & MacStyleItalic) != 0 ? ItalicStyle : NormalStyle);
    }

    /// <summary>Reads face traits from a complete OS/2 table.</summary>
    /// <param name="os2">The OS/2 table bytes.</param>
    /// <returns>The normalized face traits.</returns>
    private static OpenTypeFontFaceTraits ReadOs2(ReadOnlySpan<byte> os2)
    {
        var version = ReadUInt16(os2, VersionOffset);
        var selection = ReadUInt16(os2, SelectionOffset);
        var rawWeight = ReadUInt16(os2, WeightOffset);
        var weight = rawWeight switch
        {
            0 => 1,
            <= MaximumClass => rawWeight * LegacyWeightScale,
            > MaximumWeight => MaximumWeight,
            _ => rawWeight,
        };
        if ((selection & SelectionBold) != 0 && weight <= BoldPromotionLimit)
        {
            weight = BoldWeight;
        }

        var rawWidth = ReadUInt16(os2, WidthOffset);
        var stretch = rawWidth switch
        {
            0 => NormalStretch,
            > MaximumClass => MaximumClass,
            _ => rawWidth,
        };
        return new(weight, stretch, ReadStyle(version, selection));
    }

    /// <summary>Reads the style selected by OS/2 version and flags.</summary>
    /// <param name="version">The OS/2 version.</param>
    /// <param name="selection">The selection flags.</param>
    /// <returns>The normalized style code.</returns>
    private static int ReadStyle(ushort version, ushort selection)
    {
        if (version >= ObliqueVersion && (selection & SelectionOblique) != 0)
        {
            return ObliqueStyle;
        }

        return (selection & SelectionItalic) != 0 ? ItalicStyle : NormalStyle;
    }

    /// <summary>Reads a big-endian unsigned word from a validated table.</summary>
    /// <param name="table">The table bytes.</param>
    /// <param name="offset">The word offset.</param>
    /// <returns>The decoded value.</returns>
    private static ushort ReadUInt16(ReadOnlySpan<byte> table, int offset) => BinaryPrimitives.ReadUInt16BigEndian(table[offset..]);
}
