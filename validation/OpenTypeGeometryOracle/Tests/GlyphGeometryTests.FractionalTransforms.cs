// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the bounded subset of fractional component transforms on both geometry implementations.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Accepts odd raw F2DOT14 coefficients when all four products are exact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppliesOddFractionalCoefficientsToDivisiblePoints()
    {
        const int denominator = 0x4000;
        FontPoint[] points = [new(0, 0, true), new(-denominator, 0, true), new(0, -denominator, true), new(denominator, 0, true), new(denominator, denominator, true)];
        CompositeGlyph root = new(new(-0x0E, 0x0D, -0x07, 0x18), [new(0x1006, 1, -0x0B, 0x13, [1, -1, 0x03, -0x05])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points, Bearings: new Dictionary<int, short> { [0x03] = -0x0E }));
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(-0x0B, -0x13));
        var endpoints = LinePoints(path.Figures[0]);
        await Assert.That(endpoints.Count).IsEqualTo(0x04);
        await Assert.That(endpoints[0]).IsEqualTo(new(-0x0C, -0x14));
        await Assert.That(endpoints[1]).IsEqualTo(new(-0x0E, -0x18));
        await Assert.That(endpoints[0x02]).IsEqualTo(new(-0x0A, -0x12));
        await Assert.That(endpoints[0x03]).IsEqualTo(new(-0x07, -0x0D));
    }

    /// <summary>Accepts a nonintegral product in each matrix slot for an omitted singleton contour.</summary>
    /// <param name="slot">The matrix slot receiving a fractional coefficient.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task OmitsSingletonWithFractionalProducts(int slot)
    {
        FontPoint[] points = [new(0, 0, true), new(0x04, 0, true), new(0, 0x04, true), new(1, 1, false)];
        short[] matrix = [0x4000, 0, 0, 0x4000];
        matrix[slot] = 0x2000;
        CompositeGlyph root = new(new(0, 0, slot == 0 ? (short)0x02 : (short)0x04, slot == 0x03 ? (short)0x02 : (short)0x04), [new(0x03, 1, 0, 0, matrix)]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points) { LeafEnds = [0x02, 0x03] });
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var mathematical = OpenTypeGlyphOutline.Create(graph, Expansion).Contours[1].Start;
        var bounded = OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion).Contours[1].Start;
        const double fractionalUnit = 0.5;
        var coordinate = slot is 0 or 0x02 ? mathematical.X : mathematical.Y;
        await Assert.That(coordinate).IsEqualTo(slot is 0 or 0x03 ? fractionalUnit : 1 + fractionalUnit);
        await Assert.That(bounded).IsEqualTo(mathematical);
        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures.Count).IsEqualTo(1);
    }

    /// <summary>Rounds the products independently for geometry while preserving both mathematical modes.</summary>
    /// <param name="cancel">Whether the fractional products sum to zero.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RoundsProductsBeforeSumming(bool cancel)
    {
        var bytes = CreateComposite(FractionalSumFixture(cancel));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var expected = cancel ? 0 : 1;
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start.X).IsEqualTo(expected);
        await Assert.That(OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion).Contours[0].Start.X).IsEqualTo(expected);
        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(cancel ? new(0, -1) : new(1 + (1D / 0x40), -0x7F));
    }

    /// <summary>Rounds signed half steps independently at each edge, then publishes the quantized bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundsSignedHalfStepsAtEachComponentEdge()
    {
        const double step = 1D / 0x40;
        const double doubleStep = step + step;
        Rect bounds = new(-step, -step, step + doubleStep, step + doubleStep);
        var bytes = CreateComposite(FractionalNestedTieFixture());
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.Bounds).IsEqualTo(bounds);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(-step, -step));
        var endpoints = LinePoints(path.Figures[0]);
        await Assert.That(endpoints.Count).IsEqualTo(0x02);
        await Assert.That(endpoints[0]).IsEqualTo(new(doubleStep, -step));
        await Assert.That(endpoints[1]).IsEqualTo(new(-step, doubleStep));

        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var mathematical = OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start;
        var bounded = OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion).Contours[0].Start;
        await Assert.That(mathematical).IsEqualTo(new(-1D / 0x100, 1D / 0x100));
        await Assert.That(bounded).IsEqualTo(mathematical);
    }

    /// <summary>Clears the outline when a present zero-contour component accompanies fractional products.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroContourClearsFractionalOutline()
    {
        FontPoint[] points = [new(1, 0, true), new(0x04, 0, true), new(0, 0x04, true)];
        CompositeGlyph root = new(new(0, 0, 0x02, 0x02), [new(0x03, 0x05, 0, 0, [0x2000]), new(0x03, 1, 0, 0, [0x2000])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points) { EmptyGlyphHasHeader = true });
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks exact fractional products and sums before unscaled offsets restore the final range.</summary>
    /// <param name="sumOverflow">Whether the signed-word overflow first occurs in the sum.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsExactFractionalOverflowBeforeTranslation(bool sumOverflow)
    {
        const int point = 0x4000;
        FontPoint[] points = sumOverflow
            ? [new(point, point, true), new(point - 0x02, point, true), new(point, point - 0x02, true)]
            : [new(0x5DC0, 0, true), new(0x5DBE, 0, true), new(0x5DC0, 0x02, true)];
        short[] matrix = sumOverflow ? [0x6000, 0, 0x2000, 0x2000] : [0x6000, 0, 0, 0x2000];
        var offset = sumOverflow ? -1 : -0x0CA1;
        CompositeBounds bounds = sumOverflow ? new(0x7FFC, 0x1FFF, short.MaxValue, 0x2000) : new(0x7FFC, 0, short.MaxValue, 1);
        CompositeGlyph root = new(bounds, [new(0x1003, 1, offset, 0, matrix)]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points, Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX }));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start.X).IsEqualTo(short.MaxValue);
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Checks the product range after quantization and before component translation.</summary>
    /// <param name="coordinate">The leaf x coordinate producing the boundary product.</param>
    /// <param name="coefficient">The raw F2DOT14 x scale.</param>
    /// <param name="roundsInRange">Whether the raw product outside the range rounds to the endpoint.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(31_714, 0x4220, true)]
    [Arguments(32_513, 0x4080, false)]
    [Arguments(-32_408, 0x40B6, true)]
    [Arguments(-31_760, 0x4208, false)]
    public async Task ChecksQuantizedProductAtSignedWordBoundary(int coordinate, int coefficient, bool roundsInRange)
    {
        var offset = coordinate < 0 ? 1 : -1;
        var endpoint = coordinate < 0 ? short.MinValue : short.MaxValue;
        var bytes = CreateComposite(FractionalBoundaryFixture(coordinate, (short)coefficient));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).ThrowsExactly<NotSupportedException>();

        if (!roundsInRange)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
            return;
        }

        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(endpoint + offset, 0));
    }

    /// <summary>Checks the sum of in-range products before applying an offset that would restore the range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsQuantizedSumOutsideSignedWordRangeBeforeTranslation()
    {
        const int denominator = 0x4000;
        const int boundPadding = 3;
        const short top = 2;
        FontPoint[] points = [new(denominator, 1, true), new(denominator - 1, 1, true), new(denominator, top, true)];
        CompositeBounds bounds = new(short.MaxValue - boundPadding, 1, short.MaxValue, top);
        CompositeGlyph root = new(bounds, [new(0x1003, 1, -1, 0, [short.MaxValue, 0, 0x80, 0x4000])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start.X).IsEqualTo(short.MaxValue - 1 + (1D / 0x80));
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Accepts the greatest integral product of a fractional coefficient and rejects root-origin overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChecksOriginCorrectionAtMaximumFractionalProduct()
    {
        FontPoint[] points = [new(0x4000, 0, true), new(0, 0, true), new(0x4000, 0x02, true)];
        CompositeGlyph root = new(new(0, 0, short.MaxValue, 1), [new(0x03, 1, 0, 0, [short.MaxValue, 0x2000])]);
        var fixture = new CompositeFixture(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points);
        var exact = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [0x03] = 0 } });
        var overflow = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [0x03] = 1 } });

        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(exact, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(short.MaxValue, 0));
        await Assert.That(() => OpenTypeGlyphGeometry.Read(overflow, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Checks the ordinary attachment offset even when aligned points are in range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsFractionalAttachmentWithOversizedTranslation()
    {
        FontPoint[] points = [new(0x4E20, 0, true), new(0x4E24, 0x04, true), new(0x4E28, 0x08, true)];
        CompositeGlyph root = new(new(0x4E18, 0, 0x4E28, 0x08), [new(0x03, 1, 0, 0, []), new(1, 1, 0, 0, [-0x4000, 0x2000])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours[1].Start.X).IsEqualTo(points[0].X);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Requires native profile bounds for a reachable fractional transform, including at nested depths.</summary>
    /// <param name="word">The tested maximum-profile table word.</param>
    /// <param name="accepted">A declaration that covers the fixture.</param>
    /// <param name="rejected">An underdeclared or out-of-range value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 3, 2)]
    [Arguments(8, 1, 0)]
    [Arguments(10, 6, 5)]
    [Arguments(12, 2, 1)]
    [Arguments(6, 65_526, 65_527)]
    [Arguments(10, 65_526, 65_527)]
    [Arguments(28, 65_531, 65_532)]
    [Arguments(30, 2, 1)]
    public async Task ValidatesProfileForNestedFractionalProducts(int word, int accepted, int rejected)
    {
        var exact = CreateComposite(FractionalProfileFixture(0x2000) with { MaxpOverride = (word, accepted) });
        var invalid = CreateComposite(FractionalProfileFixture(0x2000) with { MaxpOverride = (word, rejected) });
        var integer = CreateComposite(FractionalProfileFixture(0x4000) with { MaxpOverride = (word, rejected) });

        await Assert.That(PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(exact, 0x03, UnitsPerEm, Limits, Expansion)).Figures.Count).IsEqualTo(0x02);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(invalid, 0x03, UnitsPerEm, Limits, Expansion)).ThrowsExactly<NotSupportedException>();
        await Assert.That(PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(integer, 0x03, UnitsPerEm, Limits, Expansion)).Figures.Count).IsEqualTo(0x02);
    }

    /// <summary>Checks the native expanded point boundary before publishing exact fractional geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChecksExpandedPointLimitForFractionalProducts()
    {
        var raw = Limits with { MaximumPoints = 0x8000 };
        var expanded = Expansion with { MaximumStoredPoints = 0x20000, MaximumSegments = 0x8000 };
        var accepted = CreateComposite(FractionalPointLimitFixture(overLimit: false));
        var rejected = CreateComposite(FractionalPointLimitFixture(overLimit: true));

        await Assert.That(PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(accepted, 0x03, UnitsPerEm, raw, expanded)).Figures.Count).IsEqualTo(0x02);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, raw, expanded)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Applies the fractional depth ceiling even if the deepest edge is the only fractional transform.</summary>
    /// <param name="fractionalAtRoot">Whether the fractional transform is at the first edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChecksDepthLimitForFractionalProducts(bool fractionalAtRoot)
    {
        const int lastSupportedDepth = 0x14;
        const int nextDepth = lastSupportedDepth + 1;
        var raw = Limits with { MaximumDepth = nextDepth, MaximumGlyphs = 0x20, MaximumComponents = 0x20 };
        var expanded = Expansion with { MaximumDepth = nextDepth };
        var accepted = CreateFractionalDepthFont(lastSupportedDepth, fractionalAtRoot);
        var rejected = CreateFractionalDepthFont(nextDepth, fractionalAtRoot);
        var integer = CreateFractionalDepthFont(nextDepth, fractionalAtRoot, useFractionalScale: false);

        await Assert.That(PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(accepted, 0x03, UnitsPerEm, raw, expanded)).Figures.Count).IsEqualTo(1);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, raw, expanded)).ThrowsExactly<NotSupportedException>();
        await Assert.That(PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(integer, 0x03, UnitsPerEm, raw, expanded)).Figures.Count).IsEqualTo(1);
    }

    /// <summary>Builds a root that reuses one fractional or integral nested component.</summary>
    /// <param name="scale">The uniform inner component coefficient.</param>
    /// <returns>The independently bounded font fixture.</returns>
    private static CompositeFixture FractionalProfileFixture(short scale)
    {
        const short fullExtent = 0x40;
        var extent = scale == 0x2000 ? (short)(fullExtent / 0x02) : fullExtent;
        FontPoint[] points = [new(0, 0, true), new(fullExtent, 0, true), new(0, fullExtent, true)];
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(new(0, 0, (short)(extent + fullExtent), extent), [new(0x03, 0x04, 0, 0, []), new(0x03, 0x04, fullExtent, 0, [])]),
            [0x04] = new(new(0, 0, extent, extent), [new(0x03, 1, 0, 0, [scale])]),
        };
        return new(glyphs, LeafPoints: points);
    }
}
