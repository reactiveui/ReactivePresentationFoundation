// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks Type 2 hintmask and cntrmask parsing and fallback in standalone and collection faces.</summary>
public sealed class GlyphTypefaceCffMaskContractTests
{
    /// <summary>Moves to (30, 40).</summary>
    private const string Move = "A9B315";

    /// <summary>Draws two lines spanning 100 design units on each axis.</summary>
    private const string Draw = "EF8B8BEF05";

    /// <summary>Draws a further 100-unit horizontal line and ends the glyph.</summary>
    private const string Continue = "EF8B050E";

    /// <summary>Ends the glyph.</summary>
    private const string EndChar = "0E";

    /// <summary>A pair of stem operands, delta 0 and width 10.</summary>
    private const string Stem = "8B95";

    /// <summary>Declares horizontal stems from the pending operands.</summary>
    private const string HorizontalStem = "01";

    /// <summary>Declares horizontal stems for use with a mask.</summary>
    private const string HorizontalStemHm = "12";

    /// <summary>Declares vertical stems from the pending operands.</summary>
    private const string VerticalStem = "03";

    /// <summary>Declares vertical stems for use with a mask.</summary>
    private const string VerticalStemHm = "17";

    /// <summary>Supplies an explicit width delta of 60 design units.</summary>
    private const string Width = "C7";

    /// <summary>Supplies eight pairs of stem operands for a one-byte mask.</summary>
    private const string EightStems = Stem + Stem + Stem + Stem + Stem + Stem + Stem + Stem;

    /// <summary>Supplies nine pairs of stem operands for a two-byte mask.</summary>
    private const string NineStems = EightStems + Stem;

    /// <summary>The width of the two lines drawn before the optional continuation.</summary>
    private const int InitialOutlineWidth = 100;

    /// <summary>The width of the outline after its final horizontal line.</summary>
    private const int ExtendedOutlineWidth = 200;

    /// <summary>Provides the names and opcodes of both Type 2 mask operators.</summary>
    private static readonly (string Name, string Opcode)[] MaskOperators = [("hintmask", "13"), ("cntrmask", "14")];

    /// <summary>Provides mask programs whose drawing and metrics can be decoded.</summary>
    /// <returns>The scenario, program, drawn width, and charstring advance in design units.</returns>
    public static IEnumerable<Func<(string Scenario, string Program, int OutlineWidth, int Advance)>> ValidMasks()
    {
        const int outlineWidth = InitialOutlineWidth;
        const int extendedWidth = ExtendedOutlineWidth;
        const int explicitAdvance = 60;
        foreach (var (name, mask) in MaskOperators)
        {
            // A consumed 0E would end the glyph if it were interpreted as an opcode.
            yield return () => ($"{name} with no stems", $"{mask}{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with no stems after drawing", $"{Move}{Draw}{mask}{Continue}", extendedWidth, 0);
            yield return () => ($"{name} with only an unused bit set", $"{Stem}{HorizontalStem}{mask}01{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with every unused bit set", $"{Stem}{HorizontalStem}{mask}FF{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with one implicit stem", $"{Stem}{mask}FF{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with nine implicit stems", $"{NineStems}{mask}0E0E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with eight explicit stems", $"{EightStems}{HorizontalStemHm}{mask}0E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with nine explicit stems", $"{NineStems}{HorizontalStemHm}{mask}0E0E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} after drawing with a prior stem", $"{Stem}{HorizontalStem}{Move}{Draw}{mask}01{Continue}", extendedWidth, 0);
            yield return () => ($"{name} after a move with a prior stem", $"{Stem}{HorizontalStem}{Move}{mask}01{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with an implicit stem after drawing", $"{Move}{Draw}{Stem}{mask}0E{Continue}", extendedWidth, 0);
            yield return () => ($"{name} with an implicit stem after a move", $"{Move}{Stem}{mask}0E{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with an explicit stem after drawing", $"{Move}{Draw}{Stem}{HorizontalStem}{mask}0E{Continue}", extendedWidth, 0);
            yield return () => ($"{name} with nine explicit stems after drawing", $"{Move}{Draw}{NineStems}{HorizontalStem}{mask}0E0E{Continue}", extendedWidth, 0);
            yield return () => ($"{name} with an explicit vertical stem after drawing", $"{Move}{Draw}{Stem}{VerticalStem}{mask}0E{Continue}", extendedWidth, 0);
            yield return () => ($"{name} with an explicit stem after a zero-stem mask", $"{mask}{Stem}{HorizontalStem}{mask}0E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with eight more explicit stems after a one-stem mask",
                $"{Stem}{HorizontalStem}{mask}01{EightStems}{HorizontalStem}{mask}010E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with eight more implicit stems after a one-stem mask",
                $"{Stem}{HorizontalStem}{mask}01{EightStems}{mask}010E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with eight more vertical stems after a one-stem mask",
                $"{Stem}{HorizontalStem}{mask}01{EightStems}{VerticalStemHm}{mask}010E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} with an implicit stem after a zero-stem mask", $"{mask}{Stem}{mask}0E{Move}{Draw}{EndChar}", outlineWidth, 0);
            yield return () => ($"{name} leaving width for the move", $"{mask}{Width}{Move}{Draw}{EndChar}", outlineWidth, explicitAdvance);
            yield return () => ($"{name} after a width and an explicit stem", $"{Width}{Stem}{HorizontalStem}{mask}01{Move}{Draw}{EndChar}", outlineWidth, explicitAdvance);
            yield return () => ($"{name} after a width and an implicit stem", $"{Width}{Stem}{mask}01{Move}{Draw}{EndChar}", outlineWidth, explicitAdvance);
        }
    }

    /// <summary>Provides malformed mask and stem programs.</summary>
    /// <returns>The scenario and the complete glyph program.</returns>
    public static IEnumerable<Func<(string Scenario, string Program)>> InvalidMasks()
    {
        foreach (var (name, mask) in MaskOperators)
        {
            yield return () => ($"{name} with only one of two required bytes", $"{NineStems}{HorizontalStemHm}{mask}0E");
            yield return () => ($"{name} truncated after selecting a width and drawing", $"{Width}{Move}{Draw}{NineStems}{HorizontalStem}{mask}0E");
            yield return () => ($"{name} with only a width operand", $"{Width}{mask}{Move}{Draw}{EndChar}");
            yield return () => ($"{name} with an odd implicit operand after selecting the default width",
                $"{Stem}{HorizontalStem}{Width}{mask}01{Move}{Draw}{EndChar}");
            yield return () => ($"{name} with an odd explicit operand after selecting the default width",
                $"{Stem}{HorizontalStem}{Width}{HorizontalStem}{mask}01{Move}{Draw}{EndChar}");
            yield return () => ($"{name} after an empty stem declaration", $"{HorizontalStem}{mask}{Move}{Draw}{EndChar}");
            yield return () => ($"{name} after a width-only stem declaration", $"{Width}{HorizontalStem}{mask}{Move}{Draw}{EndChar}");
        }
    }

    /// <summary>Consumes the expected mask bytes while preserving drawing and charstring metrics.</summary>
    /// <param name="scenario">The mask program scenario.</param>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <param name="outlineWidth">The width of the final outline in design units.</param>
    /// <param name="advance">The charstring advance in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ValidMasks))]
    public async Task MaskConsumesExactlyTheBytesForDeclaredStems(string scenario, string program, int outlineWidth, int advance)
    {
        const ushort glyph = 1;
        const int left = 30;
        const int top = -140;
        const int height = 100;
        const double em = UnitsPerEm;
        const double topBearing = 0.66;
        const double bottomBearing = 0.24;
        const double baselineToBottom = -0.04;
        var finish = outlineWidth == InitialOutlineWidth ? EndChar : Continue;
        var control = GlyphTypefaceCffContractTests.CreateFace(CreateCff(Convert.FromHexString($"{Move}{Draw}{finish}")));
        var expectedOutline = control.GetGlyphOutline(glyph, em, 0).ToString(CultureInfo.InvariantCulture);
        foreach (var face in CreateFaces(program))
        {
            var outline = face.GetGlyphOutline(glyph, em, 0);
            using (Assert.Multiple())
            {
                await Assert.That(outline.IsEmpty()).IsFalse().Because(scenario);
                await Assert.That(outline.Bounds).IsEqualTo(new(left, top, outlineWidth, height)).Because(scenario);
                await Assert.That(outline.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expectedOutline).Because(scenario);
                await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / em);
                await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(left / em);
                await Assert.That(face.RightSideBearings[glyph]).IsEqualTo((advance - left - outlineWidth) / em);
                await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
                await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(topBearing);
                await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottomBearing);
                await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(baselineToBottom);
            }
        }
    }

    /// <summary>Subroutines use the same cumulative stem count as their caller in either direction.</summary>
    /// <param name="mask">The Type 2 mask opcode in hexadecimal.</param>
    /// <param name="global">Whether to call a global subroutine.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("13", false)]
    [Arguments("13", true)]
    [Arguments("14", false)]
    [Arguments("14", true)]
    public async Task MaskUsesStemCountAcrossSubroutineCalls(string mask, bool global)
    {
        const ushort glyph = 1;
        const string returnOperator = "0B";
        const int left = 30;
        const int top = -140;
        const int height = 100;
        var call = global ? "201D" : "200A";

        // The caller supplies eight explicit stems, then the callee adds the ninth implicitly.
        var maskInCallee = CreateFaces($"{EightStems}{HorizontalStemHm}{Move}{Draw}{call}{Continue}", $"{Stem}{mask}0E0E{returnOperator}", global);

        // The callee supplies eight explicit stems, then the caller adds the ninth explicitly.
        var maskInCaller = CreateFaces($"{Move}{Draw}{call}{Stem}{VerticalStem}{mask}0E0E{Continue}", $"{EightStems}{VerticalStemHm}{returnOperator}", global);

        foreach (var faces in new[] { maskInCallee, maskInCaller })
        {
            foreach (var face in faces)
            {
                await Assert.That(face.GetGlyphOutline(glyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(left, top, ExtendedOutlineWidth, height));
                await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(0D);
            }
        }
    }

    /// <summary>A mask at the end of a subroutine cannot consume bytes from the caller.</summary>
    /// <param name="mask">The Type 2 mask opcode in hexadecimal.</param>
    /// <param name="global">Whether to call a global subroutine.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("13", false)]
    [Arguments("13", true)]
    [Arguments("14", false)]
    [Arguments("14", true)]
    public async Task TruncatedMaskInsideSubroutineUsesGlyphFallback(string mask, bool global)
    {
        var call = global ? "201D" : "200A";
        foreach (var face in CreateFaces($"{NineStems}{HorizontalStemHm}{Move}{Draw}{call}{Continue}", $"{mask}0E", global))
        {
            await GlyphTypefaceCffMalformedContractTests.AssertGlyphFallback(face);
        }
    }

    /// <summary>A mask without stems consumes no bytes and leaves endchar to produce a valid empty glyph.</summary>
    /// <param name="program">A zero-stem mask followed by endchar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("130E")]
    [Arguments("140E")]
    public async Task ZeroStemMaskBeforeEndCharProducesAnEmptyGlyph(string program)
    {
        const ushort glyph = 1;
        const double topBearing = 0.8;
        const double bottomBearing = 0.2;
        foreach (var face in CreateFaces(program))
        {
            var outline = face.GetGlyphOutline(glyph, UnitsPerEm, 0);
            using (Assert.Multiple())
            {
                await Assert.That(outline.IsEmpty()).IsTrue();
                await Assert.That(outline.Bounds).IsEqualTo(Rect.Empty);
                await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(0D);
                await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(0D);
                await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(0D);
                await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
                await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(topBearing);
                await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottomBearing);
                await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(0D);
            }
        }
    }

    /// <summary>Malformed masks discard partial drawing and charstring metrics while leaving the face usable.</summary>
    /// <param name="scenario">The malformed mask scenario.</param>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(InvalidMasks))]
    public async Task InvalidMaskUsesTableMetricsAndEmptyOutline(string scenario, string program)
    {
        foreach (var face in CreateFaces(program))
        {
            await GlyphTypefaceCffMalformedContractTests.AssertGlyphFallback(face, scenario);
        }
    }

    /// <summary>Opens the same glyph program from a standalone font and the second face of a collection.</summary>
    /// <param name="program">The Type 2 charstring in hexadecimal.</param>
    /// <param name="subroutine">The optional subroutine body in hexadecimal.</param>
    /// <param name="global">Whether the subroutine is global.</param>
    /// <returns>The two initialized faces.</returns>
    private static GlyphTypeface[] CreateFaces(string program, string? subroutine = null, bool global = false)
    {
        byte[][]? subroutines = subroutine is null ? null : [Convert.FromHexString(subroutine)];
        var font = CreateCff(
            Convert.FromHexString(program),
            localSubroutines: global ? null : subroutines,
            globalSubroutines: global ? subroutines : null);
        return [GlyphTypefaceCffContractTests.CreateFace(font), GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1")];
    }
}
