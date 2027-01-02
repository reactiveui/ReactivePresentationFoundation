// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks Type 2 glyph and subroutine termination in standalone and collection faces.</summary>
public sealed class GlyphTypefaceCffTerminationContractTests
{
    /// <summary>Moves to (30, 40) and draws two lines spanning 100 design units in each direction.</summary>
    private const string OutlinePrefix = "A9B315EF8B8BEF05";

    /// <summary>Draws a further 100-unit horizontal line and ends the glyph.</summary>
    private const string OutlineSuffix = "EF8B050E";

    /// <summary>Calls the first local subroutine using the Type 2 bias of 107.</summary>
    private const string CallLocal = "200A";

    /// <summary>Calls the first global subroutine using the Type 2 bias of 107.</summary>
    private const string CallGlobal = "201D";

    /// <summary>Endchar ends the whole glyph and return ends only the called subroutine.</summary>
    /// <param name="operation">The terminator or call between the initial contour and its extension.</param>
    /// <param name="local">The optional local subroutine program.</param>
    /// <param name="global">The optional global subroutine program.</param>
    /// <param name="width">The width of the final outline in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0E", null, null, 100)] // Root endchar skips the rest of the glyph.
    [Arguments(CallLocal, "0EEF8B050B", null, 100)] // Local endchar skips both suffixes.
    [Arguments(CallGlobal, null, "0EEF8B050B", 100)] // Global endchar skips both suffixes.
    [Arguments(CallLocal, $"{CallGlobal}EF8B050B", "0E", 100)] // Endchar propagates through the local caller.
    [Arguments(CallGlobal, "0E", $"{CallLocal}EF8B050B", 100)] // Endchar propagates through the global caller.
    [Arguments(CallLocal, $"0B{OutlineSuffix}", null, 200)] // Local return skips its suffix and resumes the glyph.
    [Arguments(CallGlobal, null, $"0B{OutlineSuffix}", 200)] // Global return skips its suffix and resumes the glyph.
    [Arguments(CallLocal, $"{CallGlobal}EF8B050B", $"0B{OutlineSuffix}", 300)] // Global return resumes the local caller before the glyph.
    [Arguments(CallGlobal, $"0B{OutlineSuffix}", $"{CallLocal}EF8B050B", 300)] // Local return resumes the global caller before the glyph.
    public async Task TerminatorPreservesOnlyExecutedOutline(string operation, string? local, string? global, int width)
    {
        const ushort glyph = 1;
        const int left = 30;
        const int top = -140;
        const int height = 100;
        const double em = UnitsPerEm;
        var font = CreateFont(operation, local, global);
        foreach (var face in CreateFaces(font))
        {
            var outline = face.GetGlyphOutline(glyph, em, 0);
            await Assert.That(outline.IsEmpty()).IsFalse();
            await Assert.That(outline.Bounds).IsEqualTo(new(left, top, width, height));
            await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(0D);
            await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(left / em);
            await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(-(width + left) / em);
        }
    }

    /// <summary>A misplaced return or a missing subroutine terminator discards the partial outline.</summary>
    /// <param name="operation">The terminator or call between the initial contour and its extension.</param>
    /// <param name="local">The optional local subroutine program.</param>
    /// <param name="global">The optional global subroutine program.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0B", null, null)] // Return at the root.
    [Arguments(CallLocal, "EF8B05", null)] // Local subroutine draws a line and runs out of bytes.
    [Arguments(CallGlobal, null, "EF8B05")] // Global subroutine draws a line and runs out of bytes.
    public async Task InvalidTerminatorUsesTableMetricsAndEmptyOutline(string operation, string? local, string? global)
    {
        const ushort glyph = 1;
        const ushort controlGlyph = 2;
        const double fallbackAdvance = 0.6;
        const double fallbackLeft = 0.12;
        const double fallbackRight = 0.48;
        const int controlLeft = 50;
        const int controlSize = 100;
        var font = CreateFont(operation, local, global);
        foreach (var face in CreateFaces(font))
        {
            var outline = face.GetGlyphOutline(glyph, UnitsPerEm, 0);
            await Assert.That(outline.IsEmpty()).IsTrue();
            await Assert.That(outline.Bounds).IsEqualTo(Rect.Empty);
            await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(fallbackAdvance);
            await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(fallbackLeft);
            await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(fallbackRight);
            await Assert.That(face.GetGlyphOutline(controlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(controlLeft, -controlSize, controlSize, controlSize));
        }
    }

    /// <summary>Creates a controlled CFF font around the specified Type 2 programs.</summary>
    /// <param name="operation">The terminator or call between the initial contour and its extension.</param>
    /// <param name="local">The optional local subroutine program.</param>
    /// <param name="global">The optional global subroutine program.</param>
    /// <returns>The standalone font bytes.</returns>
    private static byte[] CreateFont(string operation, string? local, string? global) => CreateCff(
        Convert.FromHexString(OutlinePrefix + operation + OutlineSuffix),
        localSubroutines: local is null ? null : [Convert.FromHexString(local)],
        globalSubroutines: global is null ? null : [Convert.FromHexString(global)]);

    /// <summary>Opens the same glyph programs from a standalone font and the second face of a collection.</summary>
    /// <param name="font">The standalone font bytes.</param>
    /// <returns>The initialized faces.</returns>
    private static GlyphTypeface[] CreateFaces(byte[] font) =>
        [GlyphTypefaceCffContractTests.CreateFace(font), GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1")];
}
