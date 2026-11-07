// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the Type 2 hvcurveto and vhcurveto operand and contour contract.</summary>
public sealed class GlyphTypefaceCffAlternatingCurveContractTests
{
    /// <summary>Moves to (30, 40) and selects the default width.</summary>
    private const string Move = "A9B315";

    /// <summary>Selects an explicit width and draws two lines ending at (130, 140).</summary>
    private const string WidthMoveAndLines = $"C7{Move}EF8B8BEF05";

    /// <summary>Selects an explicit width with a horizontal stem.</summary>
    private const string WidthByStem = "C78B9501";

    /// <summary>The Type 2 encoding of the four deltas 10, 11, 12 and 13.</summary>
    private const string CurveOperands = "95969798";

    /// <summary>Draws lines by (84, 20) and (30, 60), then ends the glyph.</summary>
    private const string Finish = "DF9FA9C7050E";

    /// <summary>The glyph containing the alternating curve program.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>Supplies every arity through eighteen and the two largest supported operand counts.</summary>
    /// <returns>The opcode, drawing context, and operand count for each program.</returns>
    public static IEnumerable<Func<(string Opcode, string Context, int Count)>> AlternatingCurvePrograms()
    {
        int[] counts = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 47, 48];
        foreach (var opcode in new[] { "1E", "1F" })
        {
            foreach (var context in new[] { "unresolved width", "after move", "after lines", "after stem" })
            {
                foreach (var count in counts)
                {
                    yield return () => (opcode, context, count);
                }
            }
        }
    }

    /// <summary>Each complete group alternates axes and a single extra operand changes the last endpoint.</summary>
    /// <param name="opcode">The Type 2 opcode in hexadecimal.</param>
    /// <param name="context">The instructions preceding the curve.</param>
    /// <param name="count">The number of operands for the curve operator.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(AlternatingCurvePrograms))]
    public async Task AlternatingCurveUsesCompleteGroupsAndOptionalEndpoint(string opcode, string context, int count)
    {
        const int operandsPerCurve = 4;
        const int defaultAdvance = 500;
        const int explicitAdvance = 460;
        var (prefix, expectedStart, nextMove, advance) = context switch
        {
            "after move" => (Move, "F1M30,-40", false, defaultAdvance),
            "after lines" => (WidthMoveAndLines, "F1M30,-40L130,-40 130,-140", false, explicitAdvance),
            "after stem" => (WidthByStem, "F1M0,0", true, explicitAdvance),
            _ => (string.Empty, string.Empty, true, 0),
        };
        var curves = count / operandsPerCurve;
        var remainder = count % operandsPerCurve;
        var operands = string.Concat(Enumerable.Repeat(CurveOperands, curves));

        // Only the one-operand remainder extends the final endpoint. The other remainders are discarded.
        string[] trailing = [string.Empty, "9C", "9C78", "9C78A0"];
        var suffix = nextMove ? Move + Finish : Finish;
        var expected = curves == 0 || advance == 0
            ? null
            : ExpectedPath(expectedStart, opcode, curves, remainder == 1, nextMove);
        await AssertFaces($"{prefix}{operands}{trailing[remainder]}{opcode}{suffix}", expected, advance, $"{opcode}, {context}, {count} operands");
    }

    /// <summary>A stem or mask that resolves the width permits a curve before any move.</summary>
    /// <param name="prefix">The Type 2 instructions before the curve, in hexadecimal.</param>
    /// <param name="advance">The width selected by a valid charstring.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B9501", 500)] // hstem
    [Arguments("8B9503", 500)] // vstem
    [Arguments("8B9512", 500)] // hstemhm
    [Arguments("8B9517", 500)] // vstemhm
    [Arguments("8B951380", 500)] // hintmask with a pending stem
    [Arguments("C78B951480", 460)] // cntrmask with a width and pending stem
    [Arguments("13", 0)] // empty hintmask
    [Arguments("14", 0)] // empty cntrmask
    [Arguments("0C00", 0)] // dotsection
    public async Task AlternatingCurveBeforeMoveRequiresSelectedWidth(string prefix, int advance)
    {
        foreach (var opcode in new[] { "1E", "1F" })
        {
            var expected = advance == 0 ? null : ExpectedPath("F1M0,0", opcode, curves: 1, extraEndpoint: true, nextMove: false);
            await AssertFaces($"{prefix}{CurveOperands}9C{opcode}{Finish}", expected, advance, $"{opcode} after {prefix}");
        }
    }

    /// <summary>Builds the expected geometry using relative cubic and line commands.</summary>
    /// <param name="start">The initial figure and any preceding segments.</param>
    /// <param name="opcode">The Type 2 opcode in hexadecimal.</param>
    /// <param name="curves">The number of complete cubic segments.</param>
    /// <param name="extraEndpoint">Whether the last cubic has an extra cross-axis delta.</param>
    /// <param name="nextMove">Whether the final lines start a new figure.</param>
    /// <returns>The geometry in design units.</returns>
    private static PathGeometry ExpectedPath(string start, string opcode, int curves, bool extraEndpoint, bool nextMove)
    {
        var path = new StringBuilder(start);
        var horizontal = opcode == "1F";
        for (var index = 0; index < curves; index++)
        {
            // SVG relative cubic points are measured from the segment start.
            _ = (horizontal, extraEndpoint && index == curves - 1) switch
            {
                (true, true) => path.Append("c10,0 21,-12 38,-25"),
                (true, false) => path.Append("c10,0 21,-12 21,-25"),
                (false, true) => path.Append("c0,-10 11,-22 24,-39"),
                _ => path.Append("c0,-10 11,-22 24,-22"),
            };
            horizontal = !horizontal;
        }

        // A Type 2 move after drawing is relative to the previous endpoint.
        // SVG's close command resets the current point, so insert the close after parsing.
        if (nextMove)
        {
            _ = path.Append("m30,-40");
        }

        _ = path.Append("l84,-20 30,-60z");
        var geometry = PathGeometry.CreateFromGeometry(Geometry.Parse(path.ToString()));
        geometry.Figures[0].IsClosed = true;
        return geometry;
    }

    /// <summary>Compares the outline and metrics for a standalone face and a face in a collection.</summary>
    /// <param name="program">The complete Type 2 program in hexadecimal.</param>
    /// <param name="expected">The expected outline, or null if the charstring is discarded.</param>
    /// <param name="advance">The selected width if the charstring is valid.</param>
    /// <param name="scenario">The description shown when an assertion fails.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFaces(string program, Geometry? expected, int advance, string scenario)
    {
        const ushort neighbor = 2;
        const double em = UnitsPerEm;
        const int baseline = 800;
        const int fallbackAdvance = 600;
        const int fallbackLeft = 120;
        const int neighborLeft = 50;
        const int neighborSize = 100;
        const double neighborAdvance = 0.5;
        var neighborBounds = new Rect(neighborLeft, -neighborSize, neighborSize, neighborSize);
        var font = CreateCff(Convert.FromHexString(program), GlyphTypefaceCffContractTests.Widths());
        var standalone = GlyphTypefaceCffContractTests.CreateFace(font);
        var collection = GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1");
        var metricBounds = expected?.Bounds ?? new Rect(fallbackLeft, 0, 0, 0);
        var metricAdvance = expected is null ? fallbackAdvance : advance;
        var normalizedExpected = expected is null ? null : Geometry.Parse(expected.ToString(CultureInfo.InvariantCulture));

        foreach (var face in new[] { standalone, collection })
        {
            var outline = face.GetGlyphOutline(TestGlyph, em, 0);
            using (Assert.Multiple())
            {
                await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(TestGlyph);
                await Assert.That(face.AdvanceHeights[TestGlyph]).IsEqualTo(1D);
                await Assert.That(face.GetGlyphOutline(neighbor, em, 0).Bounds).IsEqualTo(neighborBounds);
                await Assert.That(face.AdvanceWidths[neighbor]).IsEqualTo(neighborAdvance);
                await Assert.That(face.LeftSideBearings[neighbor]).IsEqualTo(neighborLeft / em);
                await Assert.That(outline.IsEmpty()).IsEqualTo(expected is null).Because(scenario);
                await Assert.That(outline.Bounds).IsEqualTo(expected?.Bounds ?? Rect.Empty).Because(scenario);
                await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(metricAdvance / em).Because(scenario);
                await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(metricBounds.Left / em).Because(scenario);
                await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo((metricAdvance - metricBounds.Right) / em).Because(scenario);
                await Assert.That(face.TopSideBearings[TestGlyph]).IsEqualTo((baseline + metricBounds.Top) / em).Because(scenario);
                await Assert.That(face.BottomSideBearings[TestGlyph]).IsEqualTo((em - baseline - metricBounds.Bottom) / em).Because(scenario);
                await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]).IsEqualTo(metricBounds.Bottom / em).Because(scenario);

                if (normalizedExpected is not null && !outline.IsEmpty())
                {
                    var normalized = Geometry.Parse(outline.ToString(CultureInfo.InvariantCulture));
                    await Assert.That(normalized.ToString(CultureInfo.InvariantCulture)).IsEqualTo(normalizedExpected.ToString(CultureInfo.InvariantCulture)).Because(scenario);
                }
            }
        }
    }
}
