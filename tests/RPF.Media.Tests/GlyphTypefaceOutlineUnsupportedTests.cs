// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks glyph outlines at the edges of the supported composite forms and rendering sizes.</summary>
public sealed class GlyphTypefaceOutlineUnsupportedTests
{
    /// <summary>Scaled offsets with nonidentity composite transforms pass through the component matrix and draw the component.</summary>
    /// <param name="glyphIndex">The composite glyph index.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task ScaledOffsetsOnNonidentityCompositesDrawTheComponent(ushort glyphIndex)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var outline = face.GetGlyphOutline(glyphIndex, ControlledTrueTypeFont.UnitsPerEm, 0);
        await Assert.That(outline.IsEmpty()).IsFalse();
        await Assert.That(outline.Bounds.Width).IsGreaterThan(0);
        await Assert.That(outline.Bounds.Height).IsGreaterThan(0);
    }

    /// <summary>
    /// A positive size that overflows the single-precision scale passes the native argument check, which only rejects a size that is not greater than
    /// zero, and the outline keeps the float results: an infinite coordinate where the design coordinate is not zero and NaN where it is zero (zero
    /// times infinity), as measured for CFF1 outlines.
    /// </summary>
    /// <param name="size">The rendering size.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task OverflowingRenderingSizesKeepFloatResults(double size)
    {
        const int highDesignUnits = 13_108;
        foreach (var unitsPerEm in new[] { ControlledTrueTypeFont.UnitsPerEm, highDesignUnits })
        {
            var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create(unitsPerEm)).Uri);
            var outline = PathGeometry.CreateFromGeometry(face.GetGlyphOutline(1, size, 0));
            await Assert.That(outline.Figures.Count).IsEqualTo(1);
            var start = outline.Figures[0].StartPoint;
            await Assert.That(double.IsPositiveInfinity(start.X)).IsTrue();
            await Assert.That(double.IsNaN(start.Y)).IsTrue();
        }
    }

    /// <summary>A positive size whose scale underflows keeps the contours of the glyph at the origin.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task UnderflowingRenderingSizeKeepsZeroCoordinates()
    {
        const int highDesignUnits = 13_108;
        foreach (var unitsPerEm in new[] { ControlledTrueTypeFont.UnitsPerEm, highDesignUnits })
        {
            var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create(unitsPerEm)).Uri);
            var outline = PathGeometry.CreateFromGeometry(face.GetGlyphOutline(1, float.Epsilon, 0));
            await Assert.That(outline.Figures.Count).IsEqualTo(1);
            await Assert.That(outline.Figures[0].StartPoint.X).IsEqualTo(0);
            await Assert.That(outline.Figures[0].StartPoint.Y).IsEqualTo(0);
        }
    }

    /// <summary>The size just below the normal single-precision scale gives a nonzero outline through the native fixed-point scale steps.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RenderingSizeImmediatelyBelowNormalScaleKeepsItsContours()
    {
        const int minimumScaleExponent = -126;
        var size = float.BitDecrement(MathF.ScaleB(ControlledTrueTypeFont.UnitsPerEm, minimumScaleExponent));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var outline = PathGeometry.CreateFromGeometry(face.GetGlyphOutline(1, size, 0));
        await Assert.That(outline.Figures.Count).IsEqualTo(1);
        await Assert.That(outline.Figures[0].StartPoint.X).IsGreaterThan(0);
    }
}
