// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks fractional Type 2 subroutine calls in standalone and collection faces.</summary>
public sealed class GlyphTypefaceCffSubroutineContractTests
{
    /// <summary>The glyph containing the subroutine call.</summary>
    private const ushort Glyph = 1;

    /// <summary>One signed 16.16 unit.</summary>
    private const double Tick = 1D / 65_536;

    /// <summary>The local subroutine call operator.</summary>
    private const byte CallLocal = 10;

    /// <summary>The global subroutine call operator.</summary>
    private const byte CallGlobal = 29;

    /// <summary>The subroutine return operator.</summary>
    private const byte Return = 11;

    /// <summary>The first subroutine's horizontal line length.</summary>
    private const int FirstLineLength = 10;

    /// <summary>Distinct widths identify the tested subroutine entries.</summary>
    private const int LineLengthStep = 10;

    /// <summary>The smallest fixture INDEX containing the entries selected around zero.</summary>
    private const int SmallIndexCount = 109;

    /// <summary>Uses the signed integer part rounded down, then applies the bias for the INDEX count.</summary>
    /// <param name="count">The number of entries in the subroutine INDEX.</param>
    /// <param name="operand">The signed 16.16 call operand.</param>
    /// <param name="lineLength">The horizontal length drawn by the selected subroutine.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SmallIndexCount, -107, 10)]
    [Arguments(SmallIndexCount, -107 + Tick, 10)]
    [Arguments(SmallIndexCount, -106.5, 10)]
    [Arguments(SmallIndexCount, -106 - Tick, 10)]
    [Arguments(SmallIndexCount, -106, 20)]
    [Arguments(SmallIndexCount, -105.5, 20)]
    [Arguments(SmallIndexCount, -0.5, 30)]
    [Arguments(SmallIndexCount, -Tick, 30)]
    [Arguments(SmallIndexCount, 0, 40)]
    [Arguments(SmallIndexCount, 0.5, 40)]
    [Arguments(SmallIndexCount, 1 - Tick, 40)]
    [Arguments(SmallIndexCount, 1, 50)]
    [Arguments(SmallIndexCount, 1.5, 50)]
    [Arguments(1239, -106.5, 10)]
    [Arguments(1239, -105.5, 20)]
    [Arguments(1240, -1131 + Tick, 10)]
    [Arguments(1240, -1130.5, 10)]
    [Arguments(1240, -1130, 20)]
    [Arguments(1240, -1129.5, 20)]
    public async Task FractionalCallSelectsFlooredBiasedIndex(int count, double operand, int lineLength)
    {
        var subroutines = CreateSubroutines(count);
        var local = CreateCff(CreateProgram([.. CffFixed(operand), CallLocal]), localSubroutines: subroutines);
        var global = CreateCff(CreateProgram([.. CffFixed(operand), CallGlobal]), globalSubroutines: subroutines);

        await AssertDrawnOutline(local, lineLength);
        await AssertDrawnOutline(global, lineLength);
    }

    /// <summary>An index outside the biased range uses horizontal table metrics and leaves other glyphs usable.</summary>
    /// <param name="count">The number of entries in the subroutine INDEX.</param>
    /// <param name="operand">The signed 16.16 call operand.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SmallIndexCount, -107 - Tick)]
    [Arguments(SmallIndexCount, -107.5)]
    [Arguments(SmallIndexCount, -32_768)]
    [Arguments(SmallIndexCount, 2)]
    [Arguments(SmallIndexCount, 2.5)]
    [Arguments(SmallIndexCount, 32_768 - Tick)]
    [Arguments(1239, -107 - Tick)]
    [Arguments(1240, -1131 - Tick)]
    public async Task OutOfRangeCallUsesTableMetricsAndEmptyOutline(int count, double operand)
    {
        var subroutines = CreateSubroutines(count);
        var local = CreateCff(CreateProgram([.. CffFixed(operand), CallLocal]), localSubroutines: subroutines);
        var global = CreateCff(CreateProgram([.. CffFixed(operand), CallGlobal]), globalSubroutines: subroutines);

        await AssertFallback(local);
        await AssertFallback(global);
    }

    /// <summary>Applies the same conversion to a call inside the other kind of subroutine.</summary>
    /// <param name="outerGlobal">Whether the glyph first calls the global INDEX.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedFractionalCallSelectsFlooredBiasedIndex(bool outerGlobal)
    {
        const byte firstSubroutine = 32; // Compact integer encoding of -107.
        const double fractionalFirstSubroutine = -106.5;
        var inner = CreateSubroutines(SmallIndexCount);
        byte[][] outer = [[.. CffFixed(fractionalFirstSubroutine), outerGlobal ? CallLocal : CallGlobal, Return]];
        var font = CreateCff(
            CreateProgram([firstSubroutine, outerGlobal ? CallGlobal : CallLocal]),
            localSubroutines: outerGlobal ? inner : outer,
            globalSubroutines: outerGlobal ? outer : inner);

        await AssertDrawnOutline(font, FirstLineLength);
    }

    /// <summary>Builds an INDEX with distinct lengths at the tested entries.</summary>
    /// <param name="count">The number of entries in the INDEX.</param>
    /// <returns>The subroutine programs.</returns>
    private static byte[][] CreateSubroutines(int count)
    {
        byte[] returnOnly = [Return];
        var subroutines = new byte[count][];
        Array.Fill(subroutines, returnOnly);
        ReadOnlySpan<int> testedEntries = [0, 1, 106, 107, 108];
        var lineLength = FirstLineLength;
        foreach (var index in testedEntries)
        {
            subroutines[index] = [.. HorizontalLine(lineLength), Return];
            lineLength += LineLengthStep;
        }

        return subroutines;
    }

    /// <summary>Encodes a relative horizontal line using compact Type 2 integers.</summary>
    /// <param name="length">The line length.</param>
    /// <returns>The encoded line operation.</returns>
    private static byte[] HorizontalLine(int length)
    {
        const byte encodedZero = 139;
        const byte relativeLine = 5;
        return [(byte)(encodedZero + length), encodedZero, relativeLine];
    }

    /// <summary>Sets width 500, moves to (30, 40), executes the drawing operation, and draws a vertical line.</summary>
    /// <param name="operation">The subroutine call or inline line drawing.</param>
    /// <returns>The complete Type 2 glyph program.</returns>
    private static byte[] CreateProgram(byte[] operation)
    {
        const string widthAndMove = "F888A9B315";
        const string verticalLineAndEnd = "8BEF050E";
        return [.. Convert.FromHexString(widthAndMove), .. operation, .. Convert.FromHexString(verticalLineAndEnd)];
    }

    /// <summary>Opens the glyph programs from an OTF and from the second face of a mixed TTC.</summary>
    /// <param name="font">The standalone font bytes.</param>
    /// <returns>The initialized faces.</returns>
    private static GlyphTypeface[] CreateFaces(byte[] font) =>
        [GlyphTypefaceCffContractTests.CreateFace(font), GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1")];

    /// <summary>Checks the horizontal-table fallback and the independent control glyph.</summary>
    /// <param name="font">The standalone font containing the invalid call.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFallback(byte[] font)
    {
        const ushort controlGlyph = 2;
        const double fallbackAdvance = 0.6;
        const double fallbackLeft = 0.12;
        const double fallbackRight = 0.48;
        const int controlLeft = 50;
        const int controlSize = 100;
        foreach (var face in CreateFaces(font))
        {
            var outline = face.GetGlyphOutline(Glyph, UnitsPerEm, 0);
            await Assert.That(outline.IsEmpty()).IsTrue();
            await Assert.That(outline.Bounds).IsEqualTo(Rect.Empty);
            await Assert.That(face.AdvanceWidths[Glyph]).IsEqualTo(fallbackAdvance);
            await Assert.That(face.LeftSideBearings[Glyph]).IsEqualTo(fallbackLeft);
            await Assert.That(face.RightSideBearings[Glyph]).IsEqualTo(fallbackRight);
            await Assert.That(face.GetGlyphOutline(controlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(controlLeft, -controlSize, controlSize, controlSize));
        }
    }

    /// <summary>Compares the complete outline to an inline program and checks glyph-derived metrics.</summary>
    /// <param name="font">The standalone font containing the subroutine call.</param>
    /// <param name="lineLength">The expected horizontal length.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDrawnOutline(byte[] font, int lineLength)
    {
        const int advance = 500;
        const int left = 30;
        const double em = UnitsPerEm;
        var expected = GlyphTypefaceCffContractTests.CreateFace(CreateCff(CreateProgram(HorizontalLine(lineLength))));
        var baseline = expected.GetGlyphOutline(Glyph, em, 0);
        await Assert.That(baseline.IsEmpty()).IsFalse();

        foreach (var face in CreateFaces(font))
        {
            await Assert.That(face.GetGlyphOutline(Glyph, em, 0).ToString(CultureInfo.InvariantCulture))
                .IsEqualTo(baseline.ToString(CultureInfo.InvariantCulture));
            await Assert.That(face.AdvanceWidths[Glyph]).IsEqualTo(advance / em);
            await Assert.That(face.LeftSideBearings[Glyph]).IsEqualTo(left / em);
            await Assert.That(face.RightSideBearings[Glyph]).IsEqualTo((advance - left - lineLength) / em);
        }
    }
}
