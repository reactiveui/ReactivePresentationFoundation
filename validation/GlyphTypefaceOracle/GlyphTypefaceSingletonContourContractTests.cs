// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the public outline for composite contours that contain one raw point.</summary>
public sealed class GlyphTypefaceSingletonContourContractTests
{
    /// <summary>The glyph requested through the public API.</summary>
    private const ushort RootGlyph = 3;

    /// <summary>Omits the singleton figure and preserves the placement and order of both visible siblings.</summary>
    /// <param name="position">The component order of the singleton among the visible glyphs.</param>
    /// <param name="onCurve">Whether the singleton's raw point is on the curve.</param>
    /// <param name="size">The rendering size, including one at which the omitted point's y would overflow.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, true, 1000D)]
    [Arguments(1, false, 17.25D)]
    [Arguments(2, true, 1000D)]
    [Arguments(1, false, (double)float.MaxValue)]
    public async Task GetGlyphOutlineOmitsSingletonBetweenVisibleComponents(int position, bool onCurve, double size)
    {
        List<CompositeComponent> components = [new(0x03, 0x02, 0x64, 0x0A, []), new(0x03, 0x02, 0xFA, 0x64, [])];
        components.Insert(position, new(0x03, 1, 0, 0, []));
        var glyphs = new Dictionary<int, CompositeGlyph> { [RootGlyph] = new(new(-0x96, 0x0A, 0x2BD, 0x7D0), [.. components]) };
        var path = await GetOutline(new(glyphs, LeafPoints: [new(-0x96, 0x7D0, onCurve)]), size);

        var scale = (float)size / UnitsPerEm;
        await Assert.That(path.Figures.Count).IsEqualTo(0x02);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x145 * scale, -0x0A * scale));
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(0x1DB * scale, -0x64 * scale));
        foreach (var figure in path.Figures)
        {
            await Assert.That(figure.IsClosed).IsTrue();
            await Assert.That(figure.IsFilled).IsTrue();
            await Assert.That(figure.Segments.Count).IsEqualTo(1);
            await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        }
    }

    /// <summary>Aligns a nested singleton to a visible raw point and reuses it as the anchor of a later sibling.</summary>
    /// <param name="onCurve">Whether the nested singleton's raw point is on the curve.</param>
    /// <param name="wordIndices">Whether attachment point indices are encoded as words.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task GetGlyphOutlineUsesNestedSingletonAsChildAndParentAttachmentPoint(bool onCurve, bool wordIndices)
    {
        var indexFlags = wordIndices ? (ushort)1 : (ushort)0;
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [RootGlyph] = new(
            new(0x15E, 0x64, 0x3B8, 0x44E),
            [
                new(0x03, 0x02, 0x12C, 0x64, []),
                new(indexFlags, 0x04, 1, 0, [0, 0x4000, -0x4000, 0]),
                new(indexFlags, 0x02, 0x03, 0, []),
            ]),
            [0x04] = new(new(-0x96, -0x32, -0x96, -0x32), [new(0x03, 1, 0, 0, [])]),
        };
        var path = await GetOutline(new(glyphs, LeafPoints: [new(-0x96, -0x32, onCurve)]), UnitsPerEm);

        await Assert.That(path.Figures.Count).IsEqualTo(0x02);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x19, -0x64));
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(0xE2, -0x259));
    }

    /// <summary>Returns an empty outline for a singleton-only composite or a present zero-contour component.</summary>
    /// <param name="clearVisibleSibling">Whether a zero-contour component clears a visible sibling attached to the singleton.</param>
    /// <param name="onCurve">Whether the singleton's raw point is on the curve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(true, false)]
    public async Task GetGlyphOutlineReturnsEmptyForSingletonOnlyOrZeroContourSibling(bool clearVisibleSibling, bool onCurve)
    {
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        CompositeComponent[] components = clearVisibleSibling ? [nested, new(0, 0x02, 0, 1, [])] : [nested];
        CompositeComponent mark = new(0x03, 1, 0, 0, []);
        CompositeComponent[] innerComponents = clearVisibleSibling ? [mark, new(0x03, 0x05, 0, 0, [])] : [mark];
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [RootGlyph] = new(new(-0x15F, 0x5DB, 0x32, 0x7D0), components),
            [0x04] = new(new(-0x96, 0x7D0, -0x96, 0x7D0), innerComponents),
        };
        var fixture = new CompositeFixture(glyphs, LeafPoints: [new(-0x96, 0x7D0, onCurve)]) { EmptyGlyphHasHeader = clearVisibleSibling };
        var path = await GetOutline(fixture, UnitsPerEm);

        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Reads the concrete, mutable public path without converting it through a geometry adapter.</summary>
    /// <param name="fixture">The independent font controls.</param>
    /// <param name="size">The rendering size.</param>
    /// <returns>The checked public path.</returns>
    private static async Task<PathGeometry> GetOutline(CompositeFixture fixture, double size)
    {
        var bytes = CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") });
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var geometry = face.GetGlyphOutline(RootGlyph, size, double.NaN);
        await Assert.That(geometry).IsTypeOf<PathGeometry>();
        var path = (PathGeometry)geometry;
        await Assert.That(path.IsFrozen).IsFalse();
        return path;
    }
}
