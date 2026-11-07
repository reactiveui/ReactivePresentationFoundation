// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the documented boundary of bounded glyph outline support.</summary>
public sealed class GlyphTypefaceOutlineUnsupportedTests
{
    /// <summary>Unsupported composite transforms and inherited metrics fail explicitly.</summary>
    /// <param name="glyphIndex">The composite glyph index.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(6)]
    public async Task UnsupportedCompositesReportTheirBoundary(ushort glyphIndex)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        await Assert.That(() => face.GetGlyphOutline(glyphIndex, 1, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Positive sizes outside the verified finite normal-scale range fail explicitly.</summary>
    /// <param name="size">The unsupported rendering size.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(float.Epsilon)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task UnsupportedPositiveRenderingSizesReportTheirBoundary(double size)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        await Assert.That(() => face.GetGlyphOutline(1, size, 0)).ThrowsExactly<NotSupportedException>();
    }
}
