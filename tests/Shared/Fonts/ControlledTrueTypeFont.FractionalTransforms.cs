// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds controls that distinguish exact component products from native quantization.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a matrix with nonintegral products whose sum is mathematically integral.</summary>
    /// <param name="cancel">Whether the products cancel to zero.</param>
    /// <returns>The complete font fixture controls.</returns>
    internal static CompositeFixture FractionalSumFixture(bool cancel)
    {
        FontPoint[] points = cancel
            ? [new(1, 1, true), new(0x03, 0x03, true), new(0x05, 0x05, true)]
            : [new(1, 0x7F, true), new(0x03, 0xFD, true), new(0x05, 0x17B, true)];
        short[] matrix = [0x80, 0, cancel ? (short)-0x80 : (short)0x80, 0x4000];
        CompositeBounds bounds = cancel ? new(0, 1, 0, 0x05) : new(1, 0x7F, 0x03, 0x17B);
        var glyphs = new Dictionary<int, CompositeGlyph> { [0x03] = new(bounds, [new(0x03, 1, 0, 0, matrix)]) };
        return new(glyphs, LeafPoints: points, Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX });
    }

    /// <summary>Builds a triangle whose signed coordinates land on half steps at both component edges.</summary>
    /// <returns>The two-edge composite fixture.</returns>
    internal static CompositeFixture FractionalNestedTieFixture()
    {
        FontPoint[] points = [new(-1, 1, true), new(0x05, 1, true), new(-1, -0x05, true)];
        CompositeBounds bounds = new(-1, -1, 1, 1);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(bounds, [new(0x03, 0x04, 0, 0, [0x2000])]),
            [0x04] = new(bounds, [new(0x03, 1, 0, 0, [0x80])]),
        };
        return new(glyphs, LeafPoints: points, Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX });
    }

    /// <summary>Builds a signed-word boundary product followed by an inward translation.</summary>
    /// <param name="coordinate">The leaf x coordinate producing the boundary product.</param>
    /// <param name="coefficient">The raw F2DOT14 x scale.</param>
    /// <returns>The complete font fixture controls.</returns>
    internal static CompositeFixture FractionalBoundaryFixture(int coordinate, short coefficient)
    {
        const int boundPadding = 3;
        var offset = coordinate < 0 ? 1 : -1;
        FontPoint[] points = [new(coordinate, 0, true), new(coordinate + offset, 0, true), new(coordinate, 1, true)];
        CompositeBounds bounds = coordinate < 0 ? new(short.MinValue, 0, short.MinValue + boundPadding, 1) : new(short.MaxValue - boundPadding, 0, short.MaxValue, 1);
        CompositeGlyph root = new(bounds, [new(0x1003, 1, offset, 0, [coefficient, 0x4000])]);
        return new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points, Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX });
    }

    /// <summary>Builds a fractional composite at or one point beyond the native expanded point limit.</summary>
    /// <param name="overLimit">Whether to replace one point per repeated leaf with a three-point curve.</param>
    /// <returns>The complete font fixture controls.</returns>
    internal static CompositeFixture FractionalPointLimitFixture(bool overLimit)
    {
        const int lastSupportedPointCount = 32_758;
        var pointCount = (lastSupportedPointCount / 0x02) - (overLimit ? 1 : 0);
        FontPoint[] triangle = [new(0x40, 0, true), new(0x80, 0, true), new(0x40, 0x80, true)];
        var points = new FontPoint[pointCount];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = triangle[index % triangle.Length];
        }

        CompositeComponent half = new(0x03, 1, 0, 0, [0x2000]);
        CompositeBounds bounds = overLimit ? new(0x20, 0, 0x1C3, 0x1F5) : new(0x20, 0, 0x40, 0x40);
        CompositeComponent[] components = overLimit ? [half, half, new(0x03, 0x02, 0, 0, [])] : [half, half];
        return new(new Dictionary<int, CompositeGlyph> { [0x03] = new(bounds, components) }, LeafPoints: points);
    }

    /// <summary>Creates a valid chain with one fractional matrix, placed at the first or last edge.</summary>
    /// <param name="depth">The number of composite edges.</param>
    /// <param name="fractionalAtRoot">Whether the first edge owns the half scale.</param>
    /// <param name="useFractionalScale">Whether the selected edge uses the half scale.</param>
    /// <returns>The checksum-adjusted font bytes.</returns>
    internal static byte[] CreateFractionalDepthFont(int depth, bool fractionalAtRoot, bool useFractionalScale = true)
    {
        const int root = 0x03;
        FontPoint[] points = [new(0x40, 0, true), new(0x80, 0, true), new(0x40, 0x80, true)];
        var baseline = CreateComposite(new(new Dictionary<int, CompositeGlyph>(), Identity: Guid.NewGuid().ToString("N"), LeafPoints: points));
        var tables = CopyFixtureTables(baseline);
        var glyphs = CopyFixtureGlyphs(tables);
        Array.Resize(ref glyphs, GlyphCount + depth - 1);
        CompositeBounds full = new(0x40, 0, 0x80, 0x80);
        CompositeBounds half = new(0x20, 0, 0x40, 0x40);
        for (var edge = 0; edge < depth; edge++)
        {
            var index = edge == 0 ? root : GlyphCount + edge - 1;
            var child = edge == depth - 1 ? 1 : GlyphCount + edge;
            var fractional = useFractionalScale && edge == (fractionalAtRoot ? 0 : depth - 1);
            var bounds = useFractionalScale && (!fractionalAtRoot || edge == 0) ? half : full;
            glyphs[index] = EncodeComposite(new(bounds, [new(0x03, checked((ushort)child), 0, 0, fractional ? [0x2000] : [])]));
        }

        var (glyf, loca) = GlyphTables(glyphs);
        tables[0x676C7966] = glyf;
        tables[0x6C6F6361] = loca;
        U16(tables[0x6D617870], 0x04, glyphs.Length);
        U16(tables[0x6D617870], 0x1E, depth);
        ExtendFractionalDepthMetrics(tables, glyphs.Length);
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Appends one complete horizontal metric for each added glyph.</summary>
    /// <param name="tables">The writable font tables.</param>
    /// <param name="glyphCount">The extended glyph count.</param>
    private static void ExtendFractionalDepthMetrics(Dictionary<uint, byte[]> tables, int glyphCount)
    {
        var metrics = new byte[glyphCount * DoubleWordSize];
        tables[0x686D7478].CopyTo(metrics, 0);
        for (var index = GlyphCount; index < glyphCount; index++)
        {
            U16(metrics, index * DoubleWordSize, UnitsPerEm);
        }

        tables[0x686D7478] = metrics;
        U16(tables[0x68686561], 0x22, glyphCount);
    }
}
