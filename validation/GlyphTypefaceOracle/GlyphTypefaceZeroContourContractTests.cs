// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks public outlines for XY-positioned composites containing a present zero-contour glyph.</summary>
public sealed class GlyphTypefaceZeroContourContractTests
{
    /// <summary>The composite requested through the public API.</summary>
    private const ushort RootGlyph = 3;

    /// <summary>The optional inner composite.</summary>
    private const ushort InnerGlyph = 4;

    /// <summary>The fixture's zero-contour glyph.</summary>
    private const ushort ZeroContourGlyph = 5;

    /// <summary>The component uses signed word-sized XY offsets.</summary>
    private const ushort WordOffsets = 3;

    /// <summary>The horizontal translation of the quadratic contour in the root.</summary>
    private const int CurveOffset = 2000;

    /// <summary>The zero-contour glyph uses signed byte-sized XY offsets.</summary>
    private static readonly CompositeComponent ZeroContourComponent = new(2, ZeroContourGlyph, -20, 30, []);

    /// <summary>The fixture component containing the visible quadratic contour.</summary>
    private static readonly CompositeComponent CurveComponent = new(WordOffsets, 2, 0, 0, []);

    /// <summary>The control bounds of the unshifted quadratic contour.</summary>
    private static readonly CompositeBounds CurveBounds = new(50, 0, 451, 501);

    /// <summary>The bounds of a polygon and a translated quadratic contour.</summary>
    private static readonly CompositeBounds VisibleBounds = new(50, 0, 2451, 600);

    /// <summary>Clears both visible siblings regardless of where the zero-contour glyph occurs.</summary>
    /// <param name="position">The position of the zero-contour component.</param>
    /// <param name="hasInstructions">Whether the zero-contour glyph carries a benign SVTCA instruction.</param>
    /// <param name="renderingEmSize">The em size, including a finite size that would overflow the translated sibling's coordinates.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, (double)UnitsPerEm)]
    [Arguments(1, false, (double)UnitsPerEm)]
    [Arguments(2, false, (double)UnitsPerEm)]
    [Arguments(1, true, (double)UnitsPerEm)]
    [Arguments(2, false, (double)float.MaxValue)]
    public async Task GetGlyphOutlineClearsCompositeWithPresentZeroContourComponent(int position, bool hasInstructions, double renderingEmSize)
    {
        List<CompositeComponent> components = [new(WordOffsets, 1, 0, 0, []), CurveComponent with { FirstArgument = CurveOffset }];
        components.Insert(position, ZeroContourComponent);
        var glyphs = new Dictionary<int, CompositeGlyph> { [RootGlyph] = new(VisibleBounds, [.. components]) };
        await AssertEmptyOutline(glyphs, renderingEmSize, hasInstructions ? [0x00] : null);
    }

    /// <summary>Clears the root outline when a nested XY-positioned composite contains the zero-contour glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineClearsCompositeWithNestedPresentZeroContourComponent()
    {
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [RootGlyph] = new(VisibleBounds, [new(WordOffsets, 1, 0, 0, []), new(WordOffsets, InnerGlyph, CurveOffset, 0, [])]),
            [InnerGlyph] = new(CurveBounds, [CurveComponent, ZeroContourComponent]),
        };
        await AssertEmptyOutline(glyphs, UnitsPerEm);
    }

    /// <summary>Checks the concrete path returned for the independently generated composite font.</summary>
    /// <param name="glyphs">The composite glyph declarations.</param>
    /// <param name="renderingEmSize">The requested rendering size.</param>
    /// <param name="instructions">The optional zero-contour glyph instructions.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertEmptyOutline(Dictionary<int, CompositeGlyph> glyphs, double renderingEmSize, byte[]? instructions = null)
    {
        var fixture = new CompositeFixture(glyphs, Identity: Guid.NewGuid().ToString("N"))
        {
            EmptyGlyphHasHeader = true,
            EmptyGlyphInstructions = instructions,
        };
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(CreateComposite(fixture)).Uri);
        var geometry = face.GetGlyphOutline(RootGlyph, renderingEmSize, 0);
        await Assert.That(geometry).IsTypeOf<PathGeometry>();
        var path = (PathGeometry)geometry;
        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }
}
