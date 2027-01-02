// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the public CFF1 glyph fallback against Windows WPF.</summary>
public sealed class GlyphTypefaceCffMalformedContractTests
{
    /// <summary>A malformed Type 2 program uses table metrics and leaves an independent glyph usable.</summary>
    /// <param name="hex">The malformed Type 2 program.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FF0102")] // Truncated 16.16 operand.
    [Arguments("8B8B158B050E")] // Line with an odd operand count.
    [Arguments("8B8B158B8B05")] // Missing endchar.
    [Arguments("200A0E")] // No local subroutines.
    [Arguments("8B9512")] // Missing endchar after a stem.
    [Arguments("8B951213")] // Truncated hintmask.
    [Arguments("0B")] // Return outside a subroutine.
    [Arguments("0C090E")] // abs without an operand.
    [Arguments("8B0C0A0E")] // add with only one operand.
    [Arguments("8B0C0B0E")] // sub with only one operand.
    [Arguments("0C0E0E")] // neg without an operand.
    [Arguments("0C0C0E")] // div without operands.
    [Arguments("8C0C0C0E")] // div with only one operand.
    [Arguments("0C180E")] // mul without operands.
    [Arguments("8C0C180E")] // mul with only one operand.
    [Arguments("0C1A0E")] // sqrt without an operand.
    [Arguments("0C120E")] // drop without an operand.
    [Arguments("0C1B0E")] // dup without an operand.
    [Arguments("8B0C1C0E")] // exch with only one operand.
    [Arguments("8B0C030E")] // and with only one operand.
    [Arguments("8B0C040E")] // or with only one operand.
    [Arguments("0C050E")] // not without an operand.
    [Arguments("8B0C0F0E")] // eq with only one operand.
    [Arguments("8B8B8B0C160E")] // ifelse with only three operands.
    [Arguments("0C140E")] // put without operands.
    [Arguments("8B0C140E")] // put without an index.
    [Arguments("0C150E")] // get without an index.
    [Arguments("A9B315EFFFFFFFFFFF0C14EF8B050E")] // put at -1 tick, which floors to -1.
    [Arguments("A9B315EFAB0C14EF8B050E")] // put at index 32.
    [Arguments("A9B315FFFFFFFFFF0C150C12EF8B050E")] // get at -1 tick.
    [Arguments("A9B315AB0C150C12EF8B050E")] // get at index 32.
    [Arguments("0C1D0E")] // index without a depth operand.
    [Arguments("8B0C1D0E")] // index without an operand to copy.
    [Arguments("A9B315A9B38D0C1D0C12050E")] // Index depth equals the available count. Dropping a copy would leave a valid line.
    [Arguments("A9B315A9B3FF7FFFFFFF0C1D0C12050E")] // Index depth at the maximum signed 16.16 value.
    [Arguments("0C1E0E")] // roll without arguments.
    [Arguments("8B0C1E0E")] // roll without a shift.
    [Arguments("A9B315A9B3FFFFFFFFFF8B0C1E050E")] // A count of -1 tick floors to -1, even with a zero shift.
    [Arguments("A9B315A9B38E8B0C1E050E")] // Roll count above the available operand count, even with a zero shift.
    [Arguments("A9B315EF8B8BEF05")] // Missing endchar after drawing two lines.
    [Arguments("A9B315EF8B8BEF0500EF8B050E")] // Reserved operator after drawing.
    [Arguments("A9B315EF8B8BEF058B05EF8B050E")] // Odd line operand count after drawing.
    [Arguments("A9B315EF8B8BEF050B0E")] // Return outside a subroutine after drawing.
    [Arguments("A9B315EF8B8BEF058B0A0E")] // Invalid local subroutine after drawing.
    [Arguments("A9B315EF8B8BEF058B8B0E")] // Invalid endchar operands after drawing.
    [Arguments("F824A9B315EF8B8BEF050C090E")] // Explicit width 400 and two lines before abs underflows.
    [Arguments("A9B315EF8B8BEF05FF0102")] // Truncated fixed operand after drawing.
    [Arguments("A9B315EF8B8BEF051C01")] // Truncated short operand after drawing.
    [Arguments("A9B315EF8B8BEF05F7")] // Truncated compact operand after drawing.
    [Arguments("A9B315EF8B8BEF050C")] // Truncated escaped operator after drawing.
    [Arguments("EF8B050E")] // Line without a moveto.
    public async Task MalformedCharStringUsesTableMetricsAndEmptyOutline(string hex)
    {
        var font = CreateCff(Convert.FromHexString(hex));
        await AssertGlyphFallback(GlyphTypefaceCffContractTests.CreateFace(font));
        await AssertGlyphFallback(GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1"));
    }

    /// <summary>Dotsection with pending operands rejects the glyph and discards partial drawing and metrics.</summary>
    /// <param name="program">The glyph charstring containing dotsection or its subroutine call.</param>
    /// <param name="local">The optional local subroutine body.</param>
    /// <param name="global">The optional global subroutine body.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("A90C00A9B315EF8B8BEF050E", null, null)] // One operand before drawing.
    [Arguments("A9B30C00A9B315EF8B8BEF050E", null, null)] // Two operands before drawing.
    [Arguments("F888A9B30C00A9B315EF8B8BEF050E", null, null)] // Three operands before drawing.
    [Arguments("A90C000C12A9B315EF8B8BEF050E", null, null)] // A subsequent drop cannot consume the operand.
    [Arguments("A90C00B315EF8B8BEF050E", null, null)] // Pending rmoveto operand.
    [Arguments("F888A90C00B315EF8B8BEF050E", null, null)] // Pending width and rmoveto operand.
    [Arguments("F8889F0C00B301A9B315EF8B8BEF050E", null, null)] // Pending width and hstem operand.
    [Arguments("A9B315EF0C008B8BEF050E", null, null)] // Pending rlineto operand.
    [Arguments("A9B315EF8B8BEF058B0C000E", null, null)] // Extra operand after drawing.
    [Arguments("A9B315EF200A8B8BEF050E", "0C000B", null)] // Operand inherited from the local caller.
    [Arguments("A9B315EF201D8B8BEF050E", null, "0C000B")] // Operand inherited from the global caller.
    [Arguments("A9B315EF200A8B8BEF050E", "201D0B", "0C000B")] // Operand inherited through nested calls.
    [Arguments("F888A9B315EF8B8BEF058B200A0E", "201D0B", "0C000B")] // Nested call after selecting width 900 and drawing.
    public async Task NonEmptyStackDotSectionUsesGlyphFallback(string program, string? local, string? global)
    {
        var font = CreateCff(
            Convert.FromHexString(program),
            GlyphTypefaceCffContractTests.Widths(),
            local is null ? null : [Convert.FromHexString(local)],
            global is null ? null : [Convert.FromHexString(global)]);

        await AssertGlyphFallback(GlyphTypefaceCffContractTests.CreateFace(font));
        await AssertGlyphFallback(GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1"));
    }

    /// <summary>Checks that fallback discards all partial glyph data while preserving the rest of the face.</summary>
    /// <param name="face">The font face containing the malformed glyph and the control glyph.</param>
    /// <param name="scenario">The malformed program scenario.</param>
    /// <returns>The asynchronous assertions.</returns>
    internal static async Task AssertGlyphFallback(GlyphTypeface face, string scenario = "the glyph program is malformed")
    {
        const ushort faultyGlyph = 1;
        const ushort controlGlyph = 2;
        const double fallbackAdvance = 0.6;
        const double fallbackLeft = 0.12;
        const double fallbackRight = 0.48;
        const double fallbackTop = 0.8;
        const double fallbackBottom = 0.2;
        const double controlBearing = 0.05;
        const int controlLeft = 50;
        const int controlTop = -100;
        const int controlSize = 100;

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(faultyGlyph);
        await Assert.That(face.AdvanceWidths[faultyGlyph]).IsEqualTo(fallbackAdvance);
        await Assert.That(face.LeftSideBearings[faultyGlyph]).IsEqualTo(fallbackLeft);
        await Assert.That(face.RightSideBearings[faultyGlyph]).IsEqualTo(fallbackRight);
        await Assert.That(face.AdvanceHeights[faultyGlyph]).IsEqualTo(1D);
        await Assert.That(face.TopSideBearings[faultyGlyph]).IsEqualTo(fallbackTop);
        await Assert.That(face.BottomSideBearings[faultyGlyph]).IsEqualTo(fallbackBottom);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[faultyGlyph]).IsEqualTo(0D);

        var outline = face.GetGlyphOutline(faultyGlyph, UnitsPerEm, 0);
        await Assert.That(outline.IsEmpty()).IsTrue().Because(scenario);
        await Assert.That(outline.Bounds.IsEmpty).IsTrue();

        await Assert.That(face.LeftSideBearings[controlGlyph]).IsEqualTo(controlBearing);
        await Assert.That(face.GetGlyphOutline(controlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(controlLeft, controlTop, controlSize, controlSize));
    }
}
