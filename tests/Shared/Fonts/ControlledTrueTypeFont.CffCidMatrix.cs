// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds fractional Type 2 glyph programs and pretransformed controls for CID Font DICT matrices.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The fractional start point's X coordinate.</summary>
    private const double CidMatrixStartX = 20.25;

    /// <summary>The fractional start point's Y coordinate.</summary>
    private const double CidMatrixStartY = 30.25;

    /// <summary>Encodes visible and width-only glyphs with default and explicit nominal widths.</summary>
    /// <param name="factors">The coordinate multiplier for each Font DICT.</param>
    /// <returns>The CharStrings INDEX bytes.</returns>
    private static byte[] CffCidMatrixCharStrings((double First, double Second) factors)
    {
        const double firstWidth = 39.5;
        const double secondWidth = 39.75;
        return CffIndex([
            Glyph(factors.Second, null, true),
            Glyph(factors.First, null, true),
            Glyph(factors.Second, null, true),
            Glyph(factors.First, firstWidth, true),
            Glyph(factors.Second, secondWidth, true),
            Glyph(factors.Second, secondWidth, false),
            Glyph(factors.First, firstWidth, false)]);

        static byte[] Glyph(double factor, double? width, bool outline)
        {
            const byte move = 21;
            const byte end = 14;
            const byte globalIndex = 32; // Subroutine zero minus the INDEX bias of 107.
            const byte callGlobal = 29;
            byte[] operand = width is double value ? CffFixed(value * factor) : [];
            return outline
                ? [.. operand, .. CffFixed(CidMatrixStartX * factor), .. CffFixed(CidMatrixStartY * factor), move, globalIndex, callGlobal, end]
                : [.. operand, end];
        }
    }

    /// <summary>Encodes fractional Private DICT widths and local drawing commands.</summary>
    /// <param name="factors">The coordinate multiplier for each Font DICT.</param>
    /// <param name="sharePrivate">Whether both Font DICTs start with the same untransformed Private data.</param>
    /// <returns>Two Private DICTs and their immediately following Local Subrs indexes.</returns>
    private static (byte[] First, byte[] Second, byte[] FirstSubrs, byte[] SecondSubrs) CffCidMatrixPrivateData(
        (double First, double Second) factors,
        bool sharePrivate)
    {
        const double firstDefault = 501.5;
        const double firstNominal = 401.25;
        const double secondDefault = 701.25;
        const double secondNominal = 601.5;
        const int distinctLocalMagnitude = 2;
        return (
            Private(firstDefault * factors.First, firstNominal * factors.First),
            Private((sharePrivate ? firstDefault : secondDefault) * factors.Second, (sharePrivate ? firstNominal : secondNominal) * factors.Second),
            CffIndex([Local(factors.First, -1, 1)]),
            CffIndex([Local(factors.Second, sharePrivate ? -1 : 1, sharePrivate ? 1 : distinctLocalMagnitude)]));

        static byte[] Private(double defaultWidth, double nominalWidth)
        {
            const byte defaultWidthX = 20;
            const byte nominalWidthX = 21;
            const byte subrs = 19;
            const int subrsEntryLength = 6;
            byte[] widths = [.. CffReal(defaultWidth), defaultWidthX, .. CffReal(nominalWidth), nominalWidthX];
            return [.. widths, .. CffDictInteger(widths.Length + subrsEntryLength), subrs];
        }

        static byte[] Local(double factor, int sign, int magnitude)
        {
            const int ticksPerUnit = 65_536;
            const double tick = 1D / ticksPerUnit;
            const byte curve = 8;
            const byte line = 5;
            const byte returnOperator = 11;
            const int firstControl = 1;
            const int secondControl = 2;
            const int curveEnd = 3;
            const int lineEnd = 4;
            const double firstControlY = 60.25;
            const double secondControlX = 50.25;
            const double secondControlY = 90.25;
            const double curveEndX = 70.25;
            const double curveEndY = 50.25;
            (double X, double Y)[] points =
            [
                (CidMatrixStartX, CidMatrixStartY),
                (CidMatrixStartX + (sign * tick), firstControlY - tick),
                ((secondControlX * magnitude) - tick, secondControlY + tick),
                ((curveEndX * magnitude) + tick, curveEndY),
                (CidMatrixStartX - tick, (secondControlY * magnitude) + tick),
            ];

            // Transform the signed 16.16 absolute points before converting them back to relative operands.
            byte[] Delta(int index) =>
                [.. CffFixed(Fixed(points[index].X) - Fixed(points[index - 1].X)), .. CffFixed(Fixed(points[index].Y) - Fixed(points[index - 1].Y))];

            double Fixed(double value) => Math.Round(value * factor * ticksPerUnit, MidpointRounding.AwayFromZero) / ticksPerUnit;

            return [.. Delta(firstControl), .. Delta(secondControl), .. Delta(curveEnd), curve, .. Delta(lineEnd), line, returnOperator];
        }
    }
}
