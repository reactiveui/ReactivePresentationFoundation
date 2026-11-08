// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace RPF.FontOracle;

/// <summary>Builds CFF1 faces whose table and charstring metrics are independently controlled.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The number of ticks in a Type 2 signed 16.16 design unit.</summary>
    private const int HighDesignUnitTicks = 65_536;

    /// <summary>The smallest positive Type 2 signed 16.16 coordinate.</summary>
    private const double HighDesignTick = 1D / HighDesignUnitTicks;

    /// <summary>The independently drawn .notdef contour.</summary>
    private static readonly Point[] HighDesignNotdefPoints =
        [new(24, 12), new(24, 30), new(35, 60), new(54, 40), new(30, 20)];

    /// <summary>The contour with positive coordinates and a fractional advance.</summary>
    private static readonly Point[] HighDesignFirstPoints =
        [new(20.25, 30.25), new(20.25, 60.25), new(50.25, 90.25), new(70.25, 50.25), new(20.25, 90.25)];

    /// <summary>The signed contour with coordinates on either side of rounding boundaries.</summary>
    private static readonly Point[] HighDesignSecondPoints =
    [
        new(-1001 - HighDesignTick, 600.25 - HighDesignTick),
        new(-1000.5 + HighDesignTick, 600.5 + HighDesignTick),
        new(200.25 - HighDesignTick, 800.5 + HighDesignTick),
        new(299.75 - HighDesignTick, 600 + HighDesignTick),
        new(30.25 - HighDesignTick, -100 - HighDesignTick),
    ];

    /// <summary>Builds a high-design-scale face with distinguishable horizontal and vertical metrics.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale, or null to omit FontMatrix.</param>
    /// <param name="verticalMetrics">Whether to include vhea and vmtx.</param>
    /// <param name="collection">Whether to place the face second in a TTC v2.</param>
    /// <param name="letterHeights">The raw OS/2 cap and x heights, or null to omit the table.</param>
    /// <returns>The standalone SFNT or complete TTC.</returns>
    internal static byte[] CreateCffHighDesignUnits(
        int unitsPerEm,
        double? matrixFactor,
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

        var diagonal = matrixFactor / unitsPerEm;
        tables[CffFixtureTableTag] = CreateCffTable(identity, CreateHighDesignUnitsPrograms(), topDictionary: diagonal is double scale ? CffFontMatrix(scale, scale) : []);
        var face = WrapCff(tables);
        return collection ? CreateCollection(true, identity, (index, name) => index == 0 ? CreateCollectionFace(index, name) : face) : face;
    }

    /// <summary>Builds a name-keyed face with three drawn glyphs, explicit vertical metrics and a uniform Top DICT matrix.</summary>
    /// <param name="unitsPerEm">The selected face's design units per em.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale encoded in the Top DICT.</param>
    /// <param name="charStringFactor">The multiplier applied directly to the glyph points and advance widths.</param>
    /// <returns>The standalone SFNT bytes.</returns>
    internal static byte[] CreateCffUniformMatrixFace(int unitsPerEm, double matrixFactor, double charStringFactor)
    {
        const uint headTag = 0x68656164;
        const int unitsPerEmOffset = 18;
        const byte endChar = 14;
        const double notdefAdvance = 390;
        const double firstAdvance = 503.75;
        const double secondAdvance = 202.5 - HighDesignTick;
        var identity = Guid.NewGuid().ToString("N");
        var tables = CreateCffFaceTables(identity);
        U16(tables[headTag], unitsPerEmOffset, unitsPerEm);
        AddVerticalTables(tables);

        byte[][] programs =
        [
            UniformMatrixProgram(HighDesignNotdefPoints, notdefAdvance, charStringFactor),
            UniformMatrixProgram(HighDesignFirstPoints, firstAdvance, charStringFactor),
            UniformMatrixProgram(HighDesignSecondPoints, secondAdvance, charStringFactor),
            [endChar], [endChar], [endChar], [endChar],
        ];
        var diagonal = matrixFactor / unitsPerEm;
        byte[] topDictionary = [.. Convert.FromHexString("8B8BF888F8EC058D0C06"), .. CffFontMatrix(diagonal, diagonal)];
        tables[CffFixtureTableTag] = CreateCffTable(identity, programs, topDictionary: topDictionary);
        return WrapCff(tables);
    }

    /// <summary>Encodes a width, move, cubic and line from absolute coordinates rounded to Type 2 ticks.</summary>
    /// <param name="points">The move, cubic controls, cubic endpoint and line endpoint.</param>
    /// <param name="width">The explicit advance width.</param>
    /// <param name="factor">The scale applied to the absolute values before writing relative operands.</param>
    /// <returns>The complete glyph program.</returns>
    private static byte[] UniformMatrixProgram(Point[] points, double width, double factor)
    {
        const byte move = 21;
        const byte curve = 8;
        const byte line = 5;
        const byte end = 14;
        const int firstControl = 1;
        const int secondControl = 2;
        const int curveEnd = 3;
        const int lineEnd = 4;
        double Fixed(double value) => Math.Round(value * factor * HighDesignUnitTicks, MidpointRounding.AwayFromZero) / HighDesignUnitTicks;
        var rounded = new Point[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            rounded[index] = new(Fixed(points[index].X), Fixed(points[index].Y));
        }

        byte[] Delta(int index) => [.. CffFixed(rounded[index].X - rounded[index - 1].X), .. CffFixed(rounded[index].Y - rounded[index - 1].Y)];

        return [.. CffFixed(Fixed(width)), .. CffFixed(rounded[0].X), .. CffFixed(rounded[0].Y), move,
            .. Delta(firstControl), .. Delta(secondControl), .. Delta(curveEnd), curve, .. Delta(lineEnd), line, end];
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
