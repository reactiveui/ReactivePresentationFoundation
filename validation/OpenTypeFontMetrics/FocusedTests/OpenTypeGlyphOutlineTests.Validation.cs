// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using static System.Windows.Media.OpenTypeGlyphOutline;

namespace RPF.Presentation.Tests;

/// <summary>Checks expansion amplification, finite arithmetic and immutable output boundaries.</summary>
public sealed partial class OpenTypeGlyphOutlineTests
{
    /// <summary>The depth that overflows finite coordinates while remaining within all count budgets.</summary>
    private const int OverflowDepth = 1100;

    /// <summary>The depth that makes a control midpoint's sum overflow while both controls remain finite.</summary>
    private const int LargeMidpointDepth = 1017;

    /// <summary>The power-of-two scale depth producing the smallest positive double.</summary>
    private const int SubnormalDepth = 1074;

    /// <summary>The exact half-design-unit translation in explicit unhinted mode.</summary>
    private const double HalfDesignUnit = 0.5;

    /// <summary>Checks every independent expansion budget against a doubling DAG.</summary>
    /// <param name="points">The total cached point budget.</param>
    /// <param name="contours">The total cached contour budget.</param>
    /// <param name="segments">The emitted command budget.</param>
    /// <param name="components">The actual component-operation budget.</param>
    /// <param name="depth">The component-edge depth budget.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(44, 15, 16, 6, 3)]
    [Arguments(45, 14, 16, 6, 3)]
    [Arguments(45, 15, 15, 6, 3)]
    [Arguments(45, 15, 16, 5, 3)]
    [Arguments(45, 15, 16, 6, 2)]
    public async Task RejectsInsufficientExpansionBudgets(int points, int contours, int segments, int components, int depth)
    {
        var graph = DoublingGraph(Triangle());
        var limits = new ExpansionLimits(points, contours, segments, components, depth);
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks simple-glyph storage limits before allocating the first assembled buffers.</summary>
    /// <param name="points">The initial point capacity.</param>
    /// <param name="contours">The initial contour capacity.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(2, 1)]
    [Arguments(3, 0)]
    public async Task RejectsInsufficientInitialSimpleStorage(int points, int contours)
    {
        var graph = Graph(0, Triangle());
        var limits = Limits with { MaximumStoredPoints = points, MaximumStoredContours = contours };
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks exact cumulative intermediate costs despite a small unique raw point count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChargesExpandedIntermediateCopiesAndAcceptsExactBudgets()
    {
        var graph = DoublingGraph(Triangle());
        var exact = new ExpansionLimits(0x2D, 0x0F, 0x10, 0x06, 0x03);
        var outline = OpenTypeGlyphOutline.Create(graph, exact);
        await Assert.That(outline.Contours.Count).IsEqualTo(0x08);
        await Assert.That(graph.Glyphs[0].Points.Count).IsEqualTo(0x03);
        var empty = OpenTypeGlyphOutline.Create(DoublingGraph(string.Empty), new(0, 0, 0, 0x06, 0x03));
        await Assert.That(empty.Contours.Count).IsEqualTo(0);
        var zeroBudget = OpenTypeGlyphOutline.Create(Graph(0, string.Empty), default);
        await Assert.That(zeroBudget.Contours.Count).IsEqualTo(0);
    }

    /// <summary>Checks cached subtree heights when a later parent path is deeper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnforcesDepthWhenReusingCachedCompositeSubtree()
    {
        var graph = Graph(0x04, Triangle(), Composite(Xy(0, 0, 0)), Composite(Xy(1, 0, 0)), Composite(Xy(0x02, 0, 0)), Composite(Xy(0x02, 0, 0), Xy(0x03, 0, 0)));
        var exact = Limits with { MaximumDepth = 0x04 };
        await Assert.That(OpenTypeGlyphOutline.Create(graph, exact).Contours.Count).IsEqualTo(0x02);
        var exceeded = Limits with { MaximumDepth = 0x03 };
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, exceeded)).Throws<InvalidDataException>();
    }

    /// <summary>Checks nonnegative limit validation independently of actual raw glyph data.</summary>
    /// <param name="points">The point budget.</param>
    /// <param name="contours">The contour budget.</param>
    /// <param name="segments">The segment budget.</param>
    /// <param name="components">The component budget.</param>
    /// <param name="depth">The depth budget.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(-1, 0, 0, 0, 0)]
    [Arguments(0, -1, 0, 0, 0)]
    [Arguments(0, 0, -1, 0, 0)]
    [Arguments(0, 0, 0, -1, 0)]
    [Arguments(0, 0, 0, 0, -1)]
    public async Task RejectsInvalidExpansionLimitArguments(int points, int contours, int segments, int components, int depth)
    {
        var graph = Graph(0, string.Empty);
        var limits = new ExpansionLimits(points, contours, segments, components, depth);
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks numeric overflow before any nonfinite command can be published.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsNonfiniteNestedTransformCoordinates()
    {
        var graph = ScaleChain(OverflowDepth, short.MaxValue, TriangleExtent, true);
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks large implied midpoints without overflowing their finite result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComputesFiniteMidpointWhenNaiveCoordinateSumOverflows()
    {
        var contour = OpenTypeGlyphOutline.Create(ScaleChain(LargeMidpointDepth, short.MaxValue, TriangleExtent, false), Limits).Contours[0];
        await Assert.That(double.IsFinite(contour.Start.X)).IsTrue();
        await Assert.That(contour.Start.X).IsGreaterThan(double.MaxValue * HalfDesignUnit);
        await Assert.That(contour.Segments[0].End).IsEqualTo(contour.Start);
    }

    /// <summary>Checks tiny midpoint values without premature operand-halving underflow.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PreservesSubnormalImpliedMidpoint()
    {
        var contour = OpenTypeGlyphOutline.Create(ScaleChain(SubnormalDepth, 0x2000, 1, false), Limits).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(double.Epsilon, double.Epsilon));
    }

    /// <summary>Checks that pixel-grid rounding flags do not round explicit unhinted design-space positions.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RetainsFractionalDesignOffsetsWithPixelRoundingFlag()
    {
        var contour = Outline(1, Triangle(), Composite(Xy(0, 1, 1, 0x080F, new(0x2000, 0, 0, 0x2000)))).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(HalfDesignUnit, HalfDesignUnit));
    }

    /// <summary>Checks source-backed contour access and immutable output collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExposesIndependentImmutableSourceBackedContours()
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(false, Triangle(), Composite(Xy(0, 0, 0)), string.Empty, string.Empty);
        foreach (var pair in OpenTypeFontMetricsTests.CreateTables("bmp"))
        {
            _ = tables.TryAdd(pair.Key, pair.Value);
        }

        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var source = new OpenTypeFontData(new("file:///snapshot.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        var outline = source.ReadGlyphOutline(1, RawLimits, Limits);
        Array.Clear(bytes);
        await Assert.That(outline.Contours[0].Segments[0].End).IsEqualTo(new(TriangleExtent, 0));
        await Assert.That(() => ((IList<Contour>)outline.Contours).Clear()).Throws<NotSupportedException>();
        await Assert.That(() => ((IList<OutlineSegment>)outline.Contours[0].Segments).Clear()).Throws<NotSupportedException>();
        await Assert.That(static () => OpenTypeGlyphOutline.Create(null!, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Builds an acyclic doubling graph whose flattened copies grow independently of unique raw points.</summary>
    /// <param name="leaf">The independently specified leaf glyph.</param>
    /// <returns>The four-node graph with six component operations.</returns>
    private static OpenTypeGlyphGraph DoublingGraph(string leaf) =>
        Graph(0x03, leaf, Composite(Xy(0, 0, 0), Xy(0, 0, 0)), Composite(Xy(1, 0, 0), Xy(1, 0, 0)), Composite(Xy(0x02, 0, 0), Xy(0x02, 0, 0)));

    /// <summary>Builds a deep scale chain while leaving all expected numeric assertions independent.</summary>
    /// <param name="depth">The component-edge chain length.</param>
    /// <param name="scale">The raw uniform fixed-point scale.</param>
    /// <param name="coordinate">The leaf design-space coordinate.</param>
    /// <param name="onCurve">Whether the leaf point is on-curve.</param>
    /// <returns>The validated raw graph.</returns>
    private static OpenTypeGlyphGraph ScaleChain(int depth, short scale, int coordinate, bool onCurve)
    {
        var glyphs = new List<string> { Simple([P(coordinate, coordinate, onCurve)]) };
        for (var i = 0; i < depth; i++)
        {
            glyphs.Add(Composite(Xy((ushort)i, 0, 0, 0x000B, new(scale, 0, 0, scale))));
        }

        return Graph(depth, glyphs.ToArray());
    }
}
