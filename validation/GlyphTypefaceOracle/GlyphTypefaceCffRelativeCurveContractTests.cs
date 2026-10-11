// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the Type 2 rrcurveto and rcurveline operand and fallback contract.</summary>
public sealed class GlyphTypefaceCffRelativeCurveContractTests
{
    /// <summary>Moves to (30, 40) and selects the default width of 500.</summary>
    private const string Move = "A9B315";

    /// <summary>Selects a width of 460, moves to (30, 40), and draws two lines to (130, 140).</summary>
    private const string WidthMoveAndLines = $"C7{Move}EF8B8BEF05";

    /// <summary>Selects a width of 460 before any move by declaring a horizontal stem.</summary>
    private const string WidthByStem = "C78B9501";

    /// <summary>Draws relative lines by (84, 20) and (30, 60), then ends the glyph.</summary>
    private const string Finish = "DF9FA9C7050E";

    /// <summary>The glyph containing the curve program.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>Provides counts around the cubic and line boundaries and the Type 2 stack limit.</summary>
    /// <returns>The scenario, opcode, prefix program, and operand count.</returns>
    public static IEnumerable<Func<(string Scenario, string Opcode, string Prefix, int Count)>> CurvePrograms()
    {
        const int smallCountLimit = 18;
        const int stackLimit = 48;
        (string Name, string Opcode)[] operators = [("rrcurveto", "08"), ("rcurveline", "18")];
        (string Context, string Prefix)[] contexts =
        [
            ("before a move", string.Empty),
            ("after width selection but before a move", WidthByStem),
            ("after a move", Move),
            ("after width selection and two lines", WidthMoveAndLines),
        ];
        int[] counts = [.. Enumerable.Range(0, smallCountLimit + 1), stackLimit - 1, stackLimit];
        foreach (var (name, opcode) in operators)
        {
            foreach (var (context, prefix) in contexts)
            {
                foreach (var count in counts)
                {
                    yield return () => ($"{name} with {count} operands {context}", opcode, prefix, count);
                }
            }
        }
    }

    /// <summary>Both operators consume complete cubics, draw a trailing pair, and discard other remainders.</summary>
    /// <param name="scenario">The operator, operand count, and drawing context.</param>
    /// <param name="opcode">The Type 2 operator in hexadecimal.</param>
    /// <param name="prefix">The charstring before the operands, in hexadecimal.</param>
    /// <param name="count">The number of operands for the operator.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(CurvePrograms))]
    public async Task RelativeCurveUsesCompleteCubicsAndOptionalLine(string scenario, string opcode, string prefix, int count)
    {
        const ushort neighbor = 2;
        const int encodedTen = 149;
        const int operandsPerCubic = 6;
        const int defaultAdvance = 500;
        const int explicitAdvance = 460;
        const int neighborLeft = 50;
        const int neighborSize = 100;
        var neighborBounds = new Rect(neighborLeft, -neighborSize, neighborSize, neighborSize);
        var beforeMove = prefix is "" or WidthByStem;
        var hasExplicitWidth = prefix is WidthByStem or WidthMoveAndLines;
        var operands = new byte[count];
        for (var index = 0; index < operands.Length; index++)
        {
            operands[index] = (byte)(encodedTen + index);
        }

        var program = prefix + Convert.ToHexString(operands) + opcode + (beforeMove ? Move : string.Empty) + Finish;
        var font = CreateCff(Convert.FromHexString(program), GlyphTypefaceCffContractTests.Widths());
        var expected = prefix.Length == 0 || count < operandsPerCubic ? null : ExpectedPath(count, prefix);
        var advance = hasExplicitWidth ? explicitAdvance : defaultAdvance;
        var standalone = GlyphTypefaceCffContractTests.CreateFace(font);
        var collection = GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1");

        foreach (var face in new[] { standalone, collection })
        {
            using (Assert.Multiple())
            {
                await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(TestGlyph);
                await Assert.That(face.AdvanceHeights[TestGlyph]).IsEqualTo(1D);
                await Assert.That(face.GetGlyphOutline(neighbor, UnitsPerEm, 0).Bounds).IsEqualTo(neighborBounds);
                await Assert.That(face.AdvanceWidths[neighbor]).IsEqualTo((double)defaultAdvance / UnitsPerEm);
                await Assert.That(face.LeftSideBearings[neighbor]).IsEqualTo((double)neighborLeft / UnitsPerEm);
                await AssertCurve(face, expected, advance, scenario);
            }
        }
    }

    /// <summary>A selected width lets a curve start a contour that a subsequent line continues.</summary>
    /// <param name="prefix">The Type 2 instructions before the curve, in hexadecimal.</param>
    /// <param name="advance">The width selected by a valid charstring.</param>
    /// <param name="local">An optional local subroutine body, in hexadecimal.</param>
    /// <param name="global">An optional global subroutine body, in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B9501", 500, null, null)] // hstem selects the default width.
    [Arguments("8B9503", 500, null, null)] // vstem selects the default width.
    [Arguments("8B9512", 500, null, null)] // hstemhm selects the default width.
    [Arguments("8B9517", 500, null, null)] // vstemhm selects the default width.
    [Arguments("8B951380", 500, null, null)] // hintmask consumes the pending stem pair.
    [Arguments("C78B951480", 460, null, null)] // cntrmask consumes the width and pending stem pair.
    [Arguments("200A", 460, "C78B95010B", null)] // A local subroutine selects the width.
    [Arguments("201D", 460, null, "C78B95010B")] // A global subroutine selects the width.
    [Arguments("13", 0, null, null)] // An empty hintmask leaves the width unresolved.
    [Arguments("14", 0, null, null)] // An empty cntrmask leaves the width unresolved.
    [Arguments("0C00", 0, null, null)] // dotsection leaves the width unresolved.
    public async Task RelativeCurveBeforeMoveRequiresSelectedWidth(string prefix, int advance, string? local, string? global)
    {
        const string operands = "95969798999A";
        const string path = "F1M0,0C10,-11 22,-24 36,-39L120,-59 150,-119z";
        var expected = advance == 0 ? null : Geometry.Parse(path);
        foreach (var opcode in new[] { "08", "18" })
        {
            var program = Convert.FromHexString($"{prefix}{operands}{opcode}{Finish}");
            var font = CreateCff(
                program,
                GlyphTypefaceCffContractTests.Widths(),
                local is null ? null : [Convert.FromHexString(local)],
                global is null ? null : [Convert.FromHexString(global)]);
            var face = GlyphTypefaceCffContractTests.CreateFace(font);
            await AssertCurve(face, expected, advance, $"opcode {opcode} after {prefix}");
        }
    }

    /// <summary>Compares the visible path and metrics, or the table metrics when the glyph is discarded.</summary>
    /// <param name="face">The initialized face.</param>
    /// <param name="expected">The expected path, if the charstring is valid.</param>
    /// <param name="advance">The width selected by a valid charstring.</param>
    /// <param name="scenario">The operator, operand count, and drawing context.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertCurve(GlyphTypeface face, Geometry? expected, int advance, string scenario)
    {
        const int baseline = 800;
        const int fallbackAdvance = 600;
        const int fallbackLeft = 120;
        const double em = UnitsPerEm;
        var outline = face.GetGlyphOutline(TestGlyph, em, 0);
        await Assert.That(outline.IsEmpty()).IsEqualTo(expected is null).Because(scenario);
        await Assert.That(outline.Bounds).IsEqualTo(expected?.Bounds ?? Rect.Empty).Because(scenario);

        // The fallback metrics describe a zero-area black box at the horizontal table bearing.
        var metricBounds = expected?.Bounds ?? new Rect(fallbackLeft, 0, 0, 0);
        var metricAdvance = expected is null ? fallbackAdvance : advance;
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(metricAdvance / em).Because(scenario);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(metricBounds.Left / em);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo((metricAdvance - metricBounds.Right) / em);
        await Assert.That(face.TopSideBearings[TestGlyph]).IsEqualTo((baseline + metricBounds.Top) / em);
        await Assert.That(face.BottomSideBearings[TestGlyph]).IsEqualTo((em - baseline - metricBounds.Bottom) / em);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]).IsEqualTo(metricBounds.Bottom / em);

        if (expected is null)
        {
            return;
        }

        // Parse the native path to normalize adjacent line or cubic segments before comparing coordinates.
        var normalized = Geometry.Parse(outline.ToString(CultureInfo.InvariantCulture));
        await Assert.That(normalized.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture)).Because(scenario);
    }

    /// <summary>Builds the independent outline from absolute coordinates for the visible operands.</summary>
    /// <param name="count">The original operand count.</param>
    /// <param name="prefix">The charstring before the operands, in hexadecimal.</param>
    /// <returns>The expected outline in design units.</returns>
    private static Geometry ExpectedPath(int count, string prefix)
    {
        const int operandsPerCubic = 6;
        const int operandsPerPoint = 2;
        const int firstDelta = 10;
        const int startX = 30;
        const int startY = 40;
        const int lastLineX = 130;
        const int lastLineY = 140;
        const int finishFirstX = 84;
        const int finishFirstY = 20;
        const int finishLastX = 114;
        const int finishLastY = 80;
        var (firstPath, x, y) = prefix switch
        {
            WidthByStem => ("F1M0,0", 0, 0),
            WidthMoveAndLines => ("F1M30,-40L130,-40 130,-140", lastLineX, lastLineY),
            _ => ("F1M30,-40", startX, startY),
        };
        var path = new StringBuilder(firstPath);
        var curveOperands = count - (count % operandsPerCubic);
        for (var index = 0; index < curveOperands; index += operandsPerCubic)
        {
            _ = path.Append('C');
            for (var point = 0; point < operandsPerCubic; point += operandsPerPoint)
            {
                x += firstDelta + index + point;
                y += firstDelta + index + point + 1;
                _ = path.Append(CultureInfo.InvariantCulture, $"{x},{-y} ");
            }
        }

        if (count - curveOperands == operandsPerPoint)
        {
            x += firstDelta + curveOperands;
            y += firstDelta + curveOperands + 1;
            _ = path.Append(CultureInfo.InvariantCulture, $"L{x},{-y}");
        }

        if (prefix == WidthByStem)
        {
            x += startX;
            y += startY;
            _ = path.Append(CultureInfo.InvariantCulture, $"z M{x},{-y}");
        }

        _ = path.Append(CultureInfo.InvariantCulture, $"L{x + finishFirstX},{-y - finishFirstY} {x + finishLastX},{-y - finishLastY}z");
        return Geometry.Parse(path.ToString());
    }
}
