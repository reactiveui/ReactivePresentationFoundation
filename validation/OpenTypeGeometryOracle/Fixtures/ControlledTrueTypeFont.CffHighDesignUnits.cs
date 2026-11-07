// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds CFF1 faces whose table and charstring metrics are independently controlled.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a high-design-scale face with distinguishable horizontal and vertical metrics.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="explicitMatrix">Whether to encode the exact reciprocal FontMatrix.</param>
    /// <param name="verticalMetrics">Whether to include vhea and vmtx.</param>
    /// <param name="collection">Whether to place the face second in a TTC v2.</param>
    /// <param name="letterHeights">The raw OS/2 cap and x heights, or null to omit the table.</param>
    /// <returns>The standalone SFNT or complete TTC.</returns>
    internal static byte[] CreateCffHighDesignUnits(
        int unitsPerEm,
        bool explicitMatrix,
        bool verticalMetrics,
        bool collection,
        (int Cap, int X)? letterHeights)
    {
        const uint headTag = 0x68656164;
        const uint cmapTag = 0x636D6170;
        const uint horizontalMetricsTag = 0x686D7478;
        const uint os2Tag = 0x4F532F32;
        const int checksumAdjustmentOffset = 8;
        const int unitsPerEmOffset = 18;
        const int firstDrawnGlyph = 1;
        const int secondDrawnGlyph = 2;
        const int lowercaseXHeightOffset = 0x56;
        const int capHeightOffset = 0x58;
        const int secondGlyphTableAdvance = 789;
        const int secondGlyphTableLeftBearing = -123;
        var identity = Guid.NewGuid().ToString("N");
        var tables = CreateCffFaceTables(identity);
        var head = tables[headTag];
        U32(head, checksumAdjustmentOffset, 0);
        U16(head, unitsPerEmOffset, unitsPerEm);
        tables[cmapTag] = LetterHeightMap(false);
        var horizontal = tables[horizontalMetricsTag];
        U16(horizontal, firstDrawnGlyph * DoubleWordSize, ushort.MaxValue);
        U16(horizontal, (firstDrawnGlyph * DoubleWordSize) + WordSize, short.MinValue);
        U16(horizontal, secondDrawnGlyph * DoubleWordSize, secondGlyphTableAdvance);
        U16(horizontal, (secondDrawnGlyph * DoubleWordSize) + WordSize, secondGlyphTableLeftBearing);

        if (letterHeights is { } heights)
        {
            U16(tables[os2Tag], capHeightOffset, heights.Cap);
            U16(tables[os2Tag], lowercaseXHeightOffset, heights.X);
        }
        else
        {
            _ = tables.Remove(os2Tag);
        }

        if (verticalMetrics)
        {
            AddVerticalTables(tables);
        }

        var reciprocal = 1D / unitsPerEm;
        tables[CffFixtureTableTag] = CreateCffTable(identity, CreateHighDesignUnitsPrograms(), topDictionary: explicitMatrix ? CffFontMatrix(reciprocal, reciprocal) : []);
        var face = WrapCff(tables);
        return collection ? CreateCollection(true, identity, (index, name) => index == 0 ? CreateCollectionFace(index, name) : face) : face;
    }

    /// <summary>Creates the charstrings for the high-design-scale face.</summary>
    /// <returns>The glyph programs in glyph order.</returns>
    private static byte[][] CreateHighDesignUnitsPrograms()
    {
        const int endChar = 14;
        const int firstProgramAdvance = 450;
        const int firstProgramLeft = 50;
        const int firstProgramTop = 2100;
        const int secondProgramAdvance = 600;
        const int secondProgramLeft = 70;
        const int secondProgramTop = 1880;
        byte[] empty = [endChar];
        return
        [
            empty,
            CreateType2Triangle(firstProgramAdvance, firstProgramLeft, firstProgramTop),
            CreateType2Triangle(secondProgramAdvance, secondProgramLeft, secondProgramTop),
            empty,
            empty,
            empty,
            empty,
        ];
    }
}
