// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks a conservative identity-component subset before production integration.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Compares bounded mathematical assembly with native nested polygon/curve components.</summary>
    /// <param name="units">The independent font design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task IdentityCompositeAssemblyMatchesNative(int units)
    {
        foreach (var fixture in IdentityCompositeCases())
        {
            var font = new FixtureFont(CreateComposite(fixture with { Units = units, Identity = Guid.NewGuid().ToString("N") }));
            var graph = OpenTypeGlyphGraph.Read(font.Bytes, 0x03, new(0x10, 0x1000, 0x1000, 0, 0x10));
            var outline = OpenTypeGlyphOutline.Create(graph, new(0x10000, 0x1000, 0x10000, 0x1000, 0x10));
            var origin = fixture.Glyphs[0x03].Bounds.MinimumX - 0x19;
            foreach (var size in RenderingSizes(units))
            {
                var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
                var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, size, new(0x10, 0x1000, 0x1000, 0, 0x10), new(0x10000, 0x1000, 0x10000, 0x1000, 0x10)));
                await Assert.That(native.Figures.Count).IsEqualTo(outline.Contours.Count);
                await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count);
                for (var index = 0; index < outline.Contours.Count; index++)
                {
                    await AssertPredictedFigure(native.Figures[index], PredictAssembledContour(outline.Contours[index], origin, (float)size / units));
                    var expected = new List<CurveCommand> { new(false, default, default, native.Figures[index].StartPoint) };
                    expected.AddRange(NativeCommands(native.Figures[index]));
                    await AssertPredictedFigure(managed.Figures[index], expected);
                }
            }
        }
    }

    /// <summary>Checks that a present zero-contour component clears both outlines in every position.</summary>
    /// <param name="position">The empty component position.</param>
    /// <param name="renderingEmSize">The em size, including a finite size that would overflow a sibling's coordinates.</param>
    /// <param name="attachmentFlags">The byte or word point-attachment flags, or null for XY placement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, (double)UnitsPerEm, null)]
    [Arguments(1, (double)UnitsPerEm, null)]
    [Arguments(2, (double)UnitsPerEm, null)]
    [Arguments(2, (double)float.MaxValue, null)]
    [Arguments(0, (double)UnitsPerEm, (ushort)0)]
    [Arguments(1, (double)UnitsPerEm, (ushort)1)]
    [Arguments(2, (double)UnitsPerEm, (ushort)0)]
    public async Task PresentZeroContourComponentClearsComposite(int position, double renderingEmSize, ushort? attachmentFlags)
    {
        var fixture = EmptyIdentityCase(position, attachmentFlags) with { Identity = Guid.NewGuid().ToString("N"), EmptyGlyphHasHeader = true };
        var font = new FixtureFont(CreateComposite(fixture));
        var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, renderingEmSize, 0));
        var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, renderingEmSize, new(0x10, 0x1000, 0x1000, 0, 0x10)));
        await Assert.That(native.Figures.Count).IsEqualTo(0);
        await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count);
        await Assert.That(managed.Bounds.IsEmpty).IsEqualTo(native.Bounds.IsEmpty);
    }

    /// <summary>Compares native and managed clearing when a present zero-contour component shares a metric composite.</summary>
    /// <param name="reverse">Whether the zero-contour component precedes the polygon.</param>
    /// <param name="metricFlags">The component slots that inherit metrics.</param>
    /// <param name="instructions">Whether the zero-contour glyph carries a benign instruction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 1, false)]
    [Arguments(false, 2, true)]
    [Arguments(true, 3, false)]
    public async Task PresentZeroContourMetricCompositeMatchesNative(bool reverse, int metricFlags, bool instructions)
    {
        const int root = 3;
        var fixture = MetricZeroDirectFixture(reverse, metricFlags, instructions);
        var font = new FixtureFont(CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") }));
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x03, 0x03, 0x02, 1, 1);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x06, 0x02, 0x02, 0x02, 1);

        foreach (var size in new[] { (double)UnitsPerEm, float.MaxValue })
        {
            var native = await Assert.That(font.Face.GetGlyphOutline(root, size, double.NaN)).IsTypeOf<PathGeometry>();
            var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, root, size, raw, expanded));
            await Assert.That(native!.Figures.Count).IsEqualTo(0);
            await Assert.That(native.Bounds.IsEmpty).IsTrue();
            await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count);
            await Assert.That(managed.Bounds.IsEmpty).IsEqualTo(native.Bounds.IsEmpty);
        }
    }

    /// <summary>Pins native clearing and managed rejection when the declared profile omits an absent singleton.</summary>
    /// <param name="position">The absent component position.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task UnderdeclaredAbsentComponentClearsNativeCompositeAndIsRejectedByManagedAdapter(int position)
    {
        var fixture = EmptyIdentityCase(position) with { Identity = Guid.NewGuid().ToString("N") };
        var font = new FixtureFont(CreateComposite(fixture));
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, 0));
        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, UnitsPerEm, new(0x10, 0x1000, 0x1000, 0, 0x10))).Throws<NotSupportedException>();
    }

    /// <summary>Compares both implementations with an equivalent native outline authored with XY offsets.</summary>
    /// <param name="rootFlags">The root declarations selecting metrics.</param>
    /// <param name="innerSelectsMetrics">Whether the middle glyph selects its attached child.</param>
    /// <param name="deepSelectsAttached">Whether the deepest glyph selects its attached curve.</param>
    /// <param name="rotateSibling">Whether the final unflagged curve is rotated before attachment.</param>
    /// <param name="wordIndices">Whether the real point indices use words.</param>
    /// <param name="origin">The expected unplaced origin in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, true, true, false, false, -289)]
    [Arguments(1, false, true, false, true, -198)]
    [Arguments(1, true, false, true, false, -76)]
    [Arguments(1, true, true, true, true, 8)]
    [Arguments(2, true, false, false, false, 8)]
    [Arguments(3, true, false, false, true, 8)]
    public async Task NestedMetricAttachmentsMatchNativeXyPlacement(int rootFlags, bool innerSelectsMetrics, bool deepSelectsAttached, bool rotateSibling, bool wordIndices, int origin)
    {
        var (attached, control) = MetricAttachmentFixtures(rootFlags, innerSelectsMetrics, deepSelectsAttached, rotateSibling, wordIndices, origin);
        var font = new FixtureFont(CreateComposite(attached with { Identity = Guid.NewGuid().ToString("N") }));
        var equivalent = new FixtureFont(CreateComposite(control with { Identity = Guid.NewGuid().ToString("N") }));
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x10, 0x100, 0x10, 0, 0x10);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x100, 0x100, 0x100, 0x10, 0x10);

        foreach (var size in RenderingSizes(UnitsPerEm))
        {
            var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
            var expected = PathGeometry.CreateFromGeometry(equivalent.Face.GetGlyphOutline(0x03, size, double.NaN));
            var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, size, raw, expanded));
            var expectedPath = expected.ToString(CultureInfo.InvariantCulture);
            await Assert.That(native.Figures.Count).IsEqualTo(MetricAttachmentFigureCount);
            await Assert.That(native.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expectedPath);
            await Assert.That(managed.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expectedPath);
        }
    }

    /// <summary>Pins native rendering at the expanded metric point limit and clearing one point beyond it.</summary>
    /// <param name="overLimit">Whether to exceed the point limit by one.</param>
    /// <param name="attach">Whether to attach the second polygon to the first and select its metrics.</param>
    /// <param name="figureCount">The expected number of figures.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 2)]
    [Arguments(true, false, 0)]
    [Arguments(false, true, 2)]
    [Arguments(true, true, 0)]
    public async Task NestedMetricSourceNativeExpandedPointLimit(bool overLimit, bool attach, int figureCount)
    {
        var fixture = MetricPointLimitFixture(overLimit, attach) with { Identity = Guid.NewGuid().ToString("N") };
        var font = new FixtureFont(CreateComposite(fixture));
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, 0));

        await Assert.That(path.Figures.Count).IsEqualTo(figureCount);
    }

    /// <summary>Converts already assembled exact design-space commands using the separately verified cubic formula.</summary>
    /// <param name="contour">The bounded mathematical contour.</param>
    /// <param name="origin">The declared root minimum minus its independent bearing.</param>
    /// <param name="scale">The native float em scale.</param>
    /// <returns>The predicted native begin/segment commands.</returns>
    private static List<CurveCommand> PredictAssembledContour(OpenTypeGlyphOutline.Contour contour, int origin, float scale)
    {
        var previous = new FloatPoint((float)contour.Start.X, (float)-contour.Start.Y);
        var commands = new List<CurveCommand> { new(false, default, default, Widen(ScalePoint(previous, origin, scale))) };
        foreach (var segment in contour.Segments)
        {
            var endpoint = new FloatPoint((float)segment.End.X, (float)-segment.End.Y);
            FloatPoint? control = segment.Kind == OpenTypeGlyphOutline.SegmentKind.Quadratic
                ? new((float)segment.Control.X, (float)-segment.Control.Y)
                : null;
            AddPredicted(commands, previous, control, endpoint, origin, scale);
            previous = endpoint;
        }

        return commands;
    }

    /// <summary>Declares reproducible integer placement, nesting and ordinary attachment arrangements.</summary>
    /// <returns>The complete independent font controls.</returns>
    private static List<CompositeFixture> IdentityCompositeCases()
    {
        var cases = new List<CompositeFixture>();
        uint seed = 0x31415926;
        for (var index = 0; index < 0x40; index++)
        {
            var horizontal = NextCoordinate(ref seed) / 0x04;
            var vertical = NextCoordinate(ref seed) / 0x04;
            var flags = (ushort)0x03;
            if ((index & 1) == 0)
            {
                horizontal %= 0x80;
                vertical %= 0x80;
                flags = 0x02;
            }

            if ((index & 0x04) != 0)
            {
                flags |= 0x04;
            }

            flags |= (index % 0x03) switch { 1 => (ushort)0x0800, 0x02 => (ushort)0x1000, _ => (ushort)0 };
            short[] matrix = (index & 0x03) switch
            {
                0 => [],
                1 => [0x4000],
                0x02 => [0x4000, 0x4000],
                _ => [0x4000, 0, 0, 0x4000],
            };

            var leaf = (ushort)(1 + (index & 1));
            cases.Add(IdentityRoot(new(flags, leaf, horizontal, vertical, matrix), Translate(LeafPoints(leaf), horizontal, vertical)));
        }

        AddNestedIdentityCases(cases, ref seed);
        AddOrdinaryAttachmentCases(cases);
        AddNestedAttachmentCases(cases);
        return cases;
    }

    /// <summary>Adds two-level components with independent opposite inner translations.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    /// <param name="seed">The deterministic placement sequence.</param>
    private static void AddNestedIdentityCases(List<CompositeFixture> cases, ref uint seed)
    {
        for (var index = 0; index < 0x10; index++)
        {
            var innerHorizontal = NextCoordinate(ref seed) / 0x10;
            var innerVertical = NextCoordinate(ref seed) / 0x10;
            var outerHorizontal = NextCoordinate(ref seed) / 0x04;
            var outerVertical = NextCoordinate(ref seed) / 0x04;
            var first = Translate(LeafPoints(1), innerHorizontal, innerVertical);
            var second = Translate(LeafPoints(0x02), -innerHorizontal, -innerVertical);
            FontPoint[] combined = [.. first, .. second];
            CompositeGlyph inner = new(PointBounds(combined), [new(0x03, 1, innerHorizontal, innerVertical, []), new(0x03, 0x02, -innerHorizontal, -innerVertical, [])]);
            cases.Add(IdentityRoot(new(0x03, 0x04, outerHorizontal, outerVertical, []), Translate(combined, outerHorizontal, outerVertical), inner));
        }
    }

    /// <summary>Adds every first-component ordinary parent/child index pair for polygons and curves.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddOrdinaryAttachmentCases(List<CompositeFixture> cases)
    {
        var parentPoints = Translate(LeafPoints(1), -0x1000, 0);
        for (ushort leaf = 1; leaf <= 0x02; leaf++)
        {
            var childPoints = LeafPoints(leaf);
            for (var parent = 0; parent < parentPoints.Length; parent++)
            {
                for (var child = 0; child < childPoints.Length; child++)
                {
                    var horizontal = parentPoints[parent].X - childPoints[child].X;
                    var vertical = parentPoints[parent].Y - childPoints[child].Y;
                    var flags = (ushort)((parent + child) & 1);
                    cases.Add(IdentityRoot(new(flags, leaf, parent, child, []), Translate(childPoints, horizontal, vertical)));
                }
            }
        }
    }

    /// <summary>Checks child point numbering across nested polygon and curve contours.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddNestedAttachmentCases(List<CompositeFixture> cases)
    {
        var first = Translate(LeafPoints(1), 0x64, 0xC8);
        var second = Translate(LeafPoints(0x02), -0x64, -0xC8);
        FontPoint[] points = [.. first, .. second];
        CompositeGlyph inner = new(PointBounds(points), [new(0x03, 1, 0x64, 0xC8, []), new(0x03, 0x02, -0x64, -0xC8, [])]);
        var anchor = Translate(LeafPoints(1), -0x1000, 0);
        for (var child = 0; child < points.Length; child++)
        {
            var horizontal = anchor[1].X - points[child].X;
            var vertical = anchor[1].Y - points[child].Y;
            cases.Add(IdentityRoot(new(1, 0x04, 1, child, []), Translate(points, horizontal, vertical), inner));
        }
    }

    /// <summary>Places an empty component among two visible contours.</summary>
    /// <param name="position">The empty component position.</param>
    /// <param name="attachmentFlags">The byte or word point-attachment flags, or null for XY placement.</param>
    /// <returns>The independently bounded empty-component fixture.</returns>
    private static CompositeFixture EmptyIdentityCase(int position, ushort? attachmentFlags = null)
    {
        var anchor = Translate(LeafPoints(1), -0x1000, 0);
        var child = LeafPoints(0x02);
        const int parentPoint = 1;
        const int childPoint = 0x02;
        var target = attachmentFlags.HasValue
            ? Translate(child, anchor[parentPoint].X - child[childPoint].X, anchor[parentPoint].Y - child[childPoint].Y)
            : Translate(child, 0x32, 0x64);
        FontPoint[] combined = [.. anchor, .. target];
        CompositeComponent empty = new(0x03, 0x05, 0x100, 0x200, []);
        CompositeComponent first = new(0x03, 1, -0x1000, 0, []);
        CompositeComponent second = attachmentFlags is { } flags ? new(flags, 0x02, parentPoint, childPoint, []) : new(0x03, 0x02, 0x32, 0x64, []);
        CompositeComponent[] components = position switch
        {
            0 => [empty, first, second],
            1 => [first, empty, second],
            _ => [first, second, empty],
        };
        CompositeGlyph root = new(PointBounds(combined), components);
        return new(new Dictionary<int, CompositeGlyph> { [0x03] = root });
    }

    /// <summary>Places an anchor and one independently controlled target with exact header bounds.</summary>
    /// <param name="target">The controlled placement record.</param>
    /// <param name="placed">The target's independently computed raw points.</param>
    /// <param name="inner">The optional nested two-contour glyph.</param>
    /// <returns>The complete fixture controls.</returns>
    private static CompositeFixture IdentityRoot(CompositeComponent target, FontPoint[] placed, CompositeGlyph? inner = null)
    {
        var anchor = Translate(LeafPoints(1), -0x1000, 0);
        FontPoint[] combined = [.. anchor, .. placed];
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(PointBounds(combined), [new(0x03, 1, -0x1000, 0, []), target]),
        };
        if (inner is not null)
        {
            glyphs[0x04] = inner;
        }

        return new(glyphs);
    }

    /// <summary>Declares polygon and quadratic leaves independently of production glyph models.</summary>
    /// <param name="glyph">The fixture leaf identifier.</param>
    /// <returns>The raw self-authored leaf points.</returns>
    private static FontPoint[] LeafPoints(int glyph) => glyph == 1
        ? [new(0x32, 0, true), new(0x1C2, 0, true), new(0x32, 0x258, true)]
        : [new(0x32, 0, true), new(0xFB, 0x1F5, false), new(0x1C3, 0, true)];

    /// <summary>Computes exact expected integer translations for fixture metadata.</summary>
    /// <param name="points">The independent source points.</param>
    /// <param name="horizontal">The horizontal translation.</param>
    /// <param name="vertical">The vertical translation.</param>
    /// <returns>The independently placed raw points.</returns>
    private static FontPoint[] Translate(FontPoint[] points, int horizontal, int vertical)
    {
        var output = new FontPoint[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            output[index] = new(points[index].X + horizontal, points[index].Y + vertical, points[index].OnCurve);
        }

        return output;
    }

    /// <summary>Computes exact valid header bounds from independent fixture control points.</summary>
    /// <param name="points">Every raw point in the declared glyph.</param>
    /// <returns>The exact signed-word header bounds.</returns>
    private static CompositeBounds PointBounds(FontPoint[] points)
    {
        var minimumHorizontal = points[0].X;
        var minimumVertical = points[0].Y;
        var maximumHorizontal = minimumHorizontal;
        var maximumVertical = minimumVertical;
        foreach (var point in points)
        {
            minimumHorizontal = Math.Min(minimumHorizontal, point.X);
            minimumVertical = Math.Min(minimumVertical, point.Y);
            maximumHorizontal = Math.Max(maximumHorizontal, point.X);
            maximumVertical = Math.Max(maximumVertical, point.Y);
        }

        return new(checked((short)minimumHorizontal), checked((short)minimumVertical), checked((short)maximumHorizontal), checked((short)maximumVertical));
    }
}
