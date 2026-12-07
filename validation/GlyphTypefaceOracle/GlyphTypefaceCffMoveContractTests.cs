// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks Type 2 move operands, width selection, and malformed glyph fallback.</summary>
public sealed class GlyphTypefaceCffMoveContractTests
{
    /// <summary>Moves to (30, 40) without supplying a width.</summary>
    private const string Move = "A9B315";

    /// <summary>Draws lines from (30, 40) through (130, 40) to (130, 140).</summary>
    private const string Draw = "EF8B8BEF05";

    /// <summary>Draws relative lines by (84, 20) and (30, 60), then ends the glyph.</summary>
    private const string Finish = "DF9FA9C7050E";

    /// <summary>Encodes a width delta of 60 design units.</summary>
    private const string ExplicitWidth = "C7";

    /// <summary>Selects a width of 460 and declares a horizontal stem before the first move.</summary>
    private const string WidthByStem = $"{ExplicitWidth}8B9501";

    /// <summary>Selects a width of 460, moves, and draws an initial contour.</summary>
    private const string WidthByMoveAndDraw = ExplicitWidth + Move + Draw;

    /// <summary>The encoded move instructions and their expected relative coordinates.</summary>
    private static readonly (string Name, string Opcode, string Coordinates, int X, int Y)[] MoveOperators =
    [
        ("hmoveto", "16", "9F", 20, 0),
        ("vmoveto", "04", "A9", 0, 30),
        ("rmoveto", "15", "9FA9", 20, 30),
    ];

    /// <summary>Provides move programs with or without one leading width operand in each context.</summary>
    /// <returns>The case description, glyph program, contour start, and selected width.</returns>
    public static IEnumerable<Func<(string Scenario, string Program, int X, int Y, bool AfterDrawing, int Advance)>> ValidMoves()
    {
        const string widthDelta = "95";
        const int defaultAdvance = 500;
        const int firstMoveAdvance = 410;
        const int priorExplicitAdvance = 460;
        const int priorMoveX = 30;
        const int priorMoveY = 40;
        const int priorContourEndX = 130;
        const int priorContourEndY = 140;
        (string Context, string Prefix, int X, int Y, bool AfterDrawing, int ExactAdvance, int ExtraAdvance)[] contexts =
        [
            ("as the first width-setting operator", string.Empty, 0, 0, false, defaultAdvance, firstMoveAdvance),
            ("after a stem selects an explicit width", WidthByStem, 0, 0, false, priorExplicitAdvance, priorExplicitAdvance),
            ("after a move selects the default width", Move, priorMoveX, priorMoveY, false, defaultAdvance, defaultAdvance),
            ("after an explicit width and a drawn contour", WidthByMoveAndDraw, priorContourEndX, priorContourEndY, true, priorExplicitAdvance, priorExplicitAdvance),
        ];

        foreach (var (name, opcode, coordinates, dx, dy) in MoveOperators)
        {
            foreach (var (context, prefix, x, y, afterDrawing, exactAdvance, extraAdvance) in contexts)
            {
                yield return () => ($"{name} {context}", prefix + coordinates + opcode + Finish, x + dx, y + dy, afterDrawing, exactAdvance);
                yield return () => ($"{name} with a leading operand {context}", prefix + widthDelta + coordinates + opcode + Finish, x + dx, y + dy, afterDrawing, extraAdvance);
            }
        }
    }

    /// <summary>Provides representative malformed counts, including the Type 2 stack boundary.</summary>
    /// <returns>The case description and malformed program.</returns>
    public static IEnumerable<Func<(string Scenario, string Program)>> InvalidMoves()
    {
        const int stackLimit = 48;
        const int hexDigitsPerByte = 2;
        const int smallStackEnd = 8;
        (string Context, string Prefix)[] contexts =
        [
            ("as the first width-setting operator", string.Empty),
            ("after a stem", WidthByStem),
            ("after a move", Move),
            ("after drawing", WidthByMoveAndDraw),
        ];

        foreach (var (name, opcode, coordinates, _, _) in MoveOperators)
        {
            var arity = coordinates.Length / hexDigitsPerByte;
            var maximumValidCount = arity + 1;
            var underflowCounts = Enumerable.Range(0, arity);
            var overflowCounts = Enumerable.Range(maximumValidCount + 1, smallStackEnd - maximumValidCount);
            int[] counts = [.. underflowCounts, .. overflowCounts, stackLimit - 1, stackLimit];
            foreach (var (context, prefix) in contexts)
            {
                foreach (var count in counts)
                {
                    var operands = string.Concat(Enumerable.Repeat("95", count));
                    yield return () => ($"{name} with {count} operands {context}", prefix + operands + opcode + Finish);
                }
            }
        }
    }

    /// <summary>A leading operand selects a width only while the glyph width is unresolved.</summary>
    /// <param name="scenario">The move and width context.</param>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <param name="x">The contour start's X coordinate in design units.</param>
    /// <param name="y">The contour start's Y coordinate in design units.</param>
    /// <param name="afterDrawing">Whether the move follows a drawn contour.</param>
    /// <param name="advance">The expected width in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ValidMoves))]
    public async Task MoveUsesTrailingCoordinatesAndPreservesSelectedWidth(string scenario, string program, int x, int y, bool afterDrawing, int advance)
    {
        const ushort glyph = 1;
        const double em = UnitsPerEm;
        const int lineOneX = 84;
        const int lineOneY = 20;
        const int totalX = 114;
        const int totalY = 80;
        const int baseline = 800;
        var firstFigure = afterDrawing ? "M30,-40L130,-40 130,-140z " : string.Empty;
        var expected = Geometry.Parse(string.Create(CultureInfo.InvariantCulture, $"F1{firstFigure}M{x},{-y}L{x + lineOneX},{-y - lineOneY} {x + totalX},{-y - totalY}z"));
        var bounds = expected.Bounds;
        foreach (var face in CreateFaces(program))
        {
            var outline = face.GetGlyphOutline(glyph, em, 0);

            // Parsing both paths gives the same serialization for a polyline and its individual line segments.
            var normalized = Geometry.Parse(outline.ToString(CultureInfo.InvariantCulture));
            using (Assert.Multiple())
            {
                await Assert.That(outline.IsEmpty()).IsFalse().Because(scenario);
                await Assert.That(outline.Bounds).IsEqualTo(bounds).Because(scenario);
                await Assert.That(normalized.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture)).Because(scenario);
                await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / em);
                await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
                await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(bounds.Left / em);
                await Assert.That(face.RightSideBearings[glyph]).IsEqualTo((advance - bounds.Right) / em);
                await Assert.That(face.TopSideBearings[glyph]).IsEqualTo((baseline + bounds.Top) / em);
                await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((em - baseline - bounds.Bottom) / em);
                await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(bounds.Bottom / em);
            }
        }
    }

    /// <summary>Invalid move counts discard every contour in the affected glyph and preserve other glyphs.</summary>
    /// <param name="scenario">The move, operand count, and width context.</param>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(InvalidMoves))]
    public async Task MoveWithInvalidOperandCountUsesTableMetricsAndEmptyOutline(string scenario, string program)
    {
        const ushort glyph = 1;
        const ushort controlGlyph = 2;
        const int controlLeft = 50;
        const int controlSize = 100;
        const double fallbackAdvance = 0.6;
        const double fallbackLeft = 0.12;
        const double fallbackRight = 0.48;
        const double fallbackTop = 0.8;
        const double fallbackBottom = 0.2;
        const double controlAdvance = 0.5;
        var controlBounds = new Rect(controlLeft, -controlSize, controlSize, controlSize);
        foreach (var face in CreateFaces(program))
        {
            var outline = face.GetGlyphOutline(glyph, UnitsPerEm, 0);
            using (Assert.Multiple())
            {
                await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(glyph);
                await Assert.That(outline.IsEmpty()).IsTrue().Because(scenario);
                await Assert.That(outline.Bounds).IsEqualTo(Rect.Empty);
                await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(fallbackAdvance);
                await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
                await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(fallbackLeft);
                await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(fallbackRight);
                await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(fallbackTop);
                await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(fallbackBottom);
                await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(0D);
                await Assert.That(face.GetGlyphOutline(controlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(controlBounds);
                await Assert.That(face.AdvanceWidths[controlGlyph]).IsEqualTo(controlAdvance);
                await Assert.That(face.LeftSideBearings[controlGlyph]).IsEqualTo((double)controlLeft / UnitsPerEm);
            }
        }
    }

    /// <summary>Creates the standalone and second collection faces for the same charstring.</summary>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <returns>The initialized faces.</returns>
    private static GlyphTypeface[] CreateFaces(string program)
    {
        var font = CreateCff(Convert.FromHexString(program), GlyphTypefaceCffContractTests.Widths());
        return [GlyphTypefaceCffContractTests.CreateFace(font), GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1")];
    }
}
