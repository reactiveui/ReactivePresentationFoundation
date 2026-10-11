// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds collections with controlled CFF1 outlines and metrics.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Wraps a controlled CFF face as the second face of a mixed collection.</summary>
    /// <param name="face">The standalone CFF face.</param>
    /// <returns>The complete font collection.</returns>
    internal static byte[] WrapCffInCollection(byte[] face) =>
        CreateCollection(true, Guid.NewGuid().ToString("N"), (index, identity) => index == 0 ? CreateCollectionFace(index, identity) : face);

    /// <summary>Builds a collection containing two CFF faces or one TrueType face followed by CFF.</summary>
    /// <param name="version2">Whether to include the TTC version-two DSIG fields.</param>
    /// <param name="identity">The common native font-cache identity suffix.</param>
    /// <param name="mixed">Whether to use TrueType outlines in the first face.</param>
    /// <param name="sharedCff">Whether both CFF faces should share their table bytes.</param>
    /// <param name="secondFaceTopDictionary">Optional additional CFF metadata for the second face.</param>
    /// <returns>The complete font collection.</returns>
    internal static byte[] CreateCffCollection(
        bool version2,
        string identity,
        bool mixed = false,
        bool sharedCff = false,
        byte[]? secondFaceTopDictionary = null) => CreateCollection(version2, identity, (faceIndex, name) =>
            mixed && faceIndex == 0
                ? CreateCollectionFace(faceIndex, name)
                : CreateCffCollectionFace(faceIndex, sharedCff ? 0 : faceIndex, name, faceIndex == 1 ? secondFaceTopDictionary : null));

    /// <summary>Builds one face with Type 2 metrics deliberately distinct from the horizontal table.</summary>
    /// <param name="faceIndex">The face index for the SFNT names.</param>
    /// <param name="outlineIndex">The outline fixture index.</param>
    /// <param name="identity">The common native font-cache identity suffix.</param>
    /// <param name="topDictionary">Optional additional CFF metadata.</param>
    /// <returns>The standalone OpenType face.</returns>
    private static byte[] CreateCffCollectionFace(int faceIndex, int outlineIndex, string identity, byte[]? topDictionary)
    {
        const uint cmapTag = 0x636D6170;
        const uint headTag = 0x68656164;
        const uint hmtxTag = 0x686D7478;
        const int locationFormatOffset = 50;
        const int advanceDifference = 37;
        const int bearingDifference = 15;
        const byte endChar = 14;
        const int firstAdvance = 600;
        const int secondAdvance = 700;
        const int firstLeft = 50;
        const int secondLeft = 100;
        const int firstTop = 600;
        const int secondTop = 500;
        var glyphIndex = outlineIndex + 1;
        var advance = outlineIndex == 0 ? firstAdvance : secondAdvance;
        var left = outlineIndex == 0 ? firstLeft : secondLeft;
        var top = outlineIndex == 0 ? firstTop : secondTop;
        var tables = CreateCffFaceTables($"{identity}Face{faceIndex}");
        U16(tables[headTag], locationFormatOffset, 0);
        SetLetterAGlyph(tables[cmapTag], glyphIndex);
        var glyphMetricsOffset = glyphIndex * DoubleWordSize;
        U16(tables[hmtxTag], glyphMetricsOffset, advance - advanceDifference);
        U16(tables[hmtxTag], glyphMetricsOffset + WordSize, left + bearingDifference);

        byte[] empty = [endChar];
        byte[][] programs = [empty, empty, empty, empty, empty, empty, empty];
        programs[glyphIndex] = CreateType2Triangle(advance, left, top);
        byte[] metadata =
        [
            139, 139, 248, 136, 248, 236, 5, // FontBBox.
            141, 12, 6, // CharstringType 2.
            .. topDictionary ?? [],
        ];
        tables[CffFixtureTableTag] = CreateCffTable($"{identity}Outline{outlineIndex}", programs, topDictionary: metadata);
        return WrapCff(tables);
    }

    /// <summary>Encodes the Type 2 commands for one triangle with an explicit advance.</summary>
    /// <param name="advance">The glyph advance width.</param>
    /// <param name="left">The glyph left side bearing.</param>
    /// <param name="top">The highest point of the triangle.</param>
    /// <returns>The Type 2 CharString.</returns>
    private static byte[] CreateType2Triangle(int advance, int left, int top)
    {
        const byte move = 21;
        const byte line = 5;
        const byte endChar = 14;
        const int width = 400;
        return [.. CffFixed(advance), .. CffFixed(left), .. CffFixed(0), move,
            .. CffFixed(width), .. CffFixed(0), .. CffFixed(-width), .. CffFixed(top), line, endChar];
    }
}
