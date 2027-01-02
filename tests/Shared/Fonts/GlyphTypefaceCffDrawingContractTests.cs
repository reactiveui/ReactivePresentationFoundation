// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the Type 2 line, line-curve, axis curve, and flex drawing contract.</summary>
public sealed class GlyphTypefaceCffDrawingContractTests
{
    /// <summary>The glyph containing the test charstring.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The independent glyph containing a valid rectangle.</summary>
    private const ushort ControlGlyph = 2;

    /// <summary>The width delta of 60, added to the nominal width of 400.</summary>
    private const string Width = "C7";

    /// <summary>A move to the origin.</summary>
    private const string Origin = "8B8B15";

    /// <summary>A relative move by (30, 40).</summary>
    private const string Move = "A9B315";

    /// <summary>Two relative lines by (100, 0) and (0, 100).</summary>
    private const string Lines = "EF8B8BEF05";

    /// <summary>Two relative lines by (84, 20) and (30, 60).</summary>
    private const string Tail = "DF9FA9C705";

    /// <summary>The endchar opcode.</summary>
    private const string End = "0E";

    /// <summary>The default advance normalized to one em.</summary>
    private const double DefaultAdvance = 0.5;

    /// <summary>The explicit advance normalized to one em.</summary>
    private const double ExplicitAdvance = 0.46;

    /// <summary>The empty outline and table metrics after discarding a glyph.</summary>
    private static readonly Snapshot _fallback = new(string.Empty, Rect.Empty, 0.6, 0.12, 0.48, 0.8, 0.2, 0, 1);

    /// <summary>Supplies the drawing operators in contexts with and without a resolved width.</summary>
    /// <returns>The scenario, opcode, charstring prefix, equivalent control prefix, and expected advance.</returns>
    public static IEnumerable<Func<(string Scenario, string Opcode, string Prefix, string? Control, double Advance)>> DrawingContexts()
    {
        (string Scenario, string Prefix, string? Control, double Advance)[] contexts =
        [
            ("no width selection", string.Empty, null, 0),
            ("hstem with default width", "8B9501", Origin, DefaultAdvance),
            ("hstem with explicit width", $"{Width}8B9501", Width + Origin, ExplicitAdvance),
            ("vstem with default width", "8B9503", Origin, DefaultAdvance),
            ("vstem with explicit width", $"{Width}8B9503", Width + Origin, ExplicitAdvance),
            ("hstemhm", "8B9512", Origin, DefaultAdvance),
            ("vstemhm", $"{Width}8B9517", Width + Origin, ExplicitAdvance),
            ("empty hintmask", "13", null, 0),
            ("width-only hintmask", $"{Width}13", null, 0),
            ("empty cntrmask", "14", null, 0),
            ("width-only cntrmask", $"{Width}14", null, 0),
            ("hintmask with a pending stem", "8B951380", Origin, DefaultAdvance),
            ("cntrmask with a pending stem and width", $"{Width}8B951480", Width + Origin, ExplicitAdvance),
            ("hintmask after hstem", "8B95011380", Origin, DefaultAdvance),
            ("cntrmask after vstem", "8B95031480", Origin, DefaultAdvance),
            ("empty hstem", "01", null, 0),
            ("width-only vstem", $"{Width}03", null, 0),
            ("after a move", Move, Move, DefaultAdvance),
            ("after lines", Move + Lines, Move + Lines, DefaultAdvance),
            ("after lines and explicit width", Width + Move + Lines, Width + Move + Lines, ExplicitAdvance),
            ("empty hintmask after lines", $"{Move}{Lines}13", Move + Lines, DefaultAdvance),
            ("empty cntrmask after lines", $"{Move}{Lines}14", Move + Lines, DefaultAdvance),
        ];
        string[] operators = ["05", "06", "07", "19", "1A", "1B", "0C22", "0C23", "0C24", "0C25"];
        foreach (var (scenario, prefix, control, advance) in contexts)
        {
            foreach (var opcode in operators)
            {
                yield return () => (scenario, opcode, prefix, control, advance);
            }
        }
    }

    /// <summary>Checks which drawing operators start at the origin and which discard a malformed glyph.</summary>
    /// <param name="scenario">The Type 2 drawing context.</param>
    /// <param name="opcode">The drawing operator in hexadecimal.</param>
    /// <param name="prefix">The charstring prefix in hexadecimal.</param>
    /// <param name="control">The equivalent explicitly moved prefix, if the width is resolved.</param>
    /// <param name="advance">The selected width normalized to one em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DrawingContexts))]
    public async Task DrawingRequiresResolvedWidthAndValidArity(string scenario, string opcode, string prefix, string? control, double advance)
    {
        const int encodedTen = 149;
        const int lastSmallCount = 17;
        const int stackLimit = 48;
        foreach (var count in (int[])[.. Enumerable.Range(0, lastSmallCount + 1), stackLimit - 1, stackLimit])
        {
            var operands = new byte[count];
            for (var index = 0; index < operands.Length; index++)
            {
                operands[index] = (byte)(encodedTen + index);
            }

            var instruction = Convert.ToHexString(operands) + opcode;
            var validControl = ValidCount(opcode, count) ? control : null;
            foreach (var suffix in new[] { End, Tail + Move + Lines + End })
            {
                await AssertFaces(prefix, validControl, instruction + suffix, advance, $"{scenario}, opcode {opcode}, {count} operands, suffix {suffix}");
            }
        }
    }

    /// <summary>Checks explicit coordinates and continuation after each drawing operator.</summary>
    /// <param name="instruction">The operands and drawing opcode in hexadecimal.</param>
    /// <param name="path">The expected geometry before the final two lines.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("9596979805", "L10,-11 22,-24")] // rlineto
    [Arguments("95969706", "L10,0 10,-11 22,-11")] // hlineto
    [Arguments("95969707", "L0,-10 11,-10 11,-22")] // vlineto
    [Arguments("95969798999A9B9C9D9E19", "L10,-11 22,-24C36,-39 52,-56 70,-75")] // rlinecurve
    [Arguments("95969798999A9B9C9D1A", "C10,-11 22,-24 22,-38 22,-53 38,-70 38,-88")] // vvcurveto
    [Arguments("95969798999A9B9C9D1B", "C11,-10 23,-23 37,-23 52,-23 68,-40 86,-40")] // hhcurveto
    [Arguments("95969798999A9B0C22", "C10,0 21,-12 34,-12 48,-12 63,0 79,0")] // hflex
    [Arguments("95969798999A9B9C9D9E9FA0A10C23", "C10,-11 22,-24 36,-39 52,-56 70,-75 90,-96")] // flex
    [Arguments("95969798999A9B9C9D0C24", "C10,-11 22,-24 36,-24 51,-24 67,-41 85,0")] // hflex1
    [Arguments("95969798999A9B9C9D9E9F0C25", "C10,-11 22,-24 36,-39 52,-56 70,-75 0,-95")] // flex1, vertical
    [Arguments("969598979A999C9B9E9D9F0C25", "C11,-10 24,-22 39,-36 56,-52 75,-70 95,0")] // flex1, horizontal
    [Arguments("9595979799999B9B9D9D9F0C25", "C10,-10 22,-22 36,-36 52,-52 70,-70 0,-90")] // flex1, tie
    public async Task DrawingUsesType2DeltasAndLeavesCurrentPoint(string instruction, string path)
    {
        const string defaultWidthStem = "8B9501";
        const string returnFromSubroutine = "0B";
        byte[] stemSubroutine = Convert.FromHexString(defaultWidthStem + returnFromSubroutine);
        (string Prefix, byte[][]? Local, byte[][]? Global)[] contexts =
        [
            (defaultWidthStem, null, null),
            ("200A", [stemSubroutine], null),
            ("201D", null, [stemSubroutine]),
        ];
        var expected = Geometry.Parse($"F1M0,0{path}l84,-20 30,-60z");
        foreach (var (prefix, local, global) in contexts)
        {
            foreach (var collection in new[] { false, true })
            {
                var actual = Snapshot.From(Open(prefix + instruction + Tail + End, collection, local, global));
                await Assert.That(actual.Path).IsEqualTo(Normalize(expected)).Because($"prefix {prefix}, TTC {collection}");
                await Assert.That(actual.Bounds).IsEqualTo(expected.Bounds);
                await Assert.That(actual.Advance).IsEqualTo(DefaultAdvance);
            }
        }
    }

    /// <summary>Compares normalized glyph data and checks an independent glyph in both container formats.</summary>
    /// <param name="prefix">The charstring prefix for the test case.</param>
    /// <param name="control">The equivalent control prefix when the test case can draw.</param>
    /// <param name="drawing">The charstring suffix containing the operator under test.</param>
    /// <param name="advance">The expected advance for a valid glyph.</param>
    /// <param name="scenario">The assertion context.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFaces(string prefix, string? control, string drawing, double advance, string scenario)
    {
        const int controlLeft = 50;
        const int controlSize = 100;
        var controlBounds = new Rect(controlLeft, -controlSize, controlSize, controlSize);
        foreach (var collection in new[] { false, true })
        {
            var face = Open(prefix + drawing, collection);
            var expected = control is null ? _fallback : Snapshot.From(Open(control + drawing, collection));
            await Assert.That(Snapshot.From(face)).IsEqualTo(expected).Because($"{scenario}, TTC {collection}");
            await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
            await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(TestGlyph);
            await Assert.That(face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(controlBounds);
            await Assert.That(face.AdvanceWidths[ControlGlyph]).IsEqualTo(DefaultAdvance);
            if (control is not null)
            {
                await Assert.That(expected.Advance).IsEqualTo(advance);
            }
        }
    }

    /// <summary>Checks whether the number of operands can form the operator's required segments.</summary>
    /// <param name="opcode">The drawing operator in hexadecimal.</param>
    /// <param name="count">The number of operands.</param>
    /// <returns>Whether the operator accepts the count.</returns>
    private static bool ValidCount(string opcode, int count)
    {
        const int coordinatesPerPoint = 2;
        const int minimumLineCurveOperands = 8;
        const int axisCurveOperands = 4;
        const int hflexOperands = 7;
        const int flexOperands = 13;
        const int hflex1Operands = 9;
        const int flex1Operands = 11;
        return opcode switch
        {
            "05" => count >= coordinatesPerPoint && count % coordinatesPerPoint == 0,
            "06" or "07" => count >= 1,
            "19" => count >= minimumLineCurveOperands && count % coordinatesPerPoint == 0,
            "1A" or "1B" => count >= axisCurveOperands && count % axisCurveOperands <= 1,
            "0C22" => count == hflexOperands,
            "0C23" => count == flexOperands,
            "0C24" => count == hflex1Operands,
            "0C25" => count == flex1Operands,
            _ => throw new ArgumentOutOfRangeException(nameof(opcode)),
        };
    }

    /// <summary>Creates an independent CFF font or collection from the given charstring.</summary>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <param name="collection">Whether to wrap the font in a TTC.</param>
    /// <param name="local">Optional local subroutine bytecode.</param>
    /// <param name="global">Optional global subroutine bytecode.</param>
    /// <returns>The initialized glyph typeface.</returns>
    private static GlyphTypeface Open(string program, bool collection, byte[][]? local = null, byte[][]? global = null)
    {
        var font = CreateCff(Convert.FromHexString(program), GlyphTypefaceCffContractTests.Widths(), local, global);
        return collection
            ? GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1")
            : GlyphTypefaceCffContractTests.CreateFace(font);
    }

    /// <summary>Normalizes grouping of adjacent line and cubic segments for path comparison.</summary>
    /// <param name="geometry">The glyph outline.</param>
    /// <returns>The normalized path.</returns>
    private static string Normalize(Geometry geometry) => geometry.IsEmpty()
        ? string.Empty
        : Geometry.Parse(geometry.ToString(CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture);

    /// <summary>The observed outline and glyph metrics.</summary>
    /// <param name="Path">The normalized path.</param>
    /// <param name="Bounds">The outline bounds.</param>
    /// <param name="Advance">The horizontal advance.</param>
    /// <param name="Left">The left bearing.</param>
    /// <param name="Right">The right bearing.</param>
    /// <param name="Top">The top bearing.</param>
    /// <param name="Bottom">The bottom bearing.</param>
    /// <param name="BaselineBottom">The distance from the baseline to the bottom of the glyph.</param>
    /// <param name="Height">The vertical advance.</param>
    private sealed record Snapshot(string Path, Rect Bounds, double Advance, double Left, double Right, double Top, double Bottom, double BaselineBottom, double Height)
    {
        /// <summary>Captures the test glyph's public outline and metrics.</summary>
        /// <param name="face">The initialized glyph typeface.</param>
        /// <returns>The observed glyph data.</returns>
        public static Snapshot From(GlyphTypeface face)
        {
            var outline = face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0);
            return new(
                Normalize(outline),
                outline.Bounds,
                face.AdvanceWidths[TestGlyph],
                face.LeftSideBearings[TestGlyph],
                face.RightSideBearings[TestGlyph],
                face.TopSideBearings[TestGlyph],
                face.BottomSideBearings[TestGlyph],
                face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph],
                face.AdvanceHeights[TestGlyph]);
        }
    }
}
