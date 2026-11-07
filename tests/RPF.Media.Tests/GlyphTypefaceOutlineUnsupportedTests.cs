// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the documented boundary of bounded glyph outline support.</summary>
public sealed class GlyphTypefaceOutlineUnsupportedTests
{
    /// <summary>Scaled offsets with nonidentity composite transforms fail explicitly.</summary>
    /// <param name="glyphIndex">The composite glyph index.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task ScaledOffsetsOnNonidentityCompositesReportTheirBoundary(ushort glyphIndex)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        await Assert.That(() => face.GetGlyphOutline(glyphIndex, 1, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects fractional affine products even when the coordinate sum is mathematically integral.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task NonintegralCompositeProductsReportTheirBoundary()
    {
        const ushort compositeGlyph = 3;
        var bytes = ControlledTrueTypeFont.CreateComposite(ControlledTrueTypeFont.FractionalSumFixture(cancel: false));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        await Assert.That(() => face.GetGlyphOutline(compositeGlyph, ControlledTrueTypeFont.UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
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

    /// <summary>The public input guard rejects the size just below its verified scale floor.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RenderingSizeImmediatelyBelowNormalScaleReportsItsBoundary()
    {
        const int minimumScaleExponent = -126;
        var size = float.BitDecrement(MathF.ScaleB(ControlledTrueTypeFont.UnitsPerEm, minimumScaleExponent));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        await Assert.That(() => face.GetGlyphOutline(1, size, 0)).ThrowsExactly<NotSupportedException>();
    }
}
