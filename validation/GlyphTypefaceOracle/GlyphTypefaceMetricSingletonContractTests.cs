// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks public composite outlines and raw metrics when a singleton is reachable through a metric composite.</summary>
public sealed class GlyphTypefaceMetricSingletonContractTests
{
    /// <summary>The root glyph exposed through the public API.</summary>
    private const ushort RootGlyph = 3;

    /// <summary>The independent minimum stored in the root header.</summary>
    private const short RootMinimum = -300;

    /// <summary>The independent maximum stored in the root header.</summary>
    private const short RootMaximum = 2_048;

    /// <summary>The glyph with one contour point.</summary>
    private const ushort SingletonGlyph = 1;

    /// <summary>The ordinary visible quadratic glyph.</summary>
    private const ushort CurveGlyph = 2;

    /// <summary>The composite above the deepest glyph.</summary>
    private const ushort InnerGlyph = 4;

    /// <summary>The present zero-contour glyph.</summary>
    private const ushort ZeroGlyph = 5;

    /// <summary>The deepest composite glyph.</summary>
    private const ushort DeepGlyph = 6;

    /// <summary>The component flag for signed word coordinate offsets.</summary>
    private const ushort WordOffsets = 3;

    /// <summary>The design x coordinate of the curve's first point.</summary>
    private const int CurveStartX = 50;

    /// <summary>The design x coordinate of the curve's last point.</summary>
    private const int CurveEndX = 451;

    /// <summary>The independent minimum stored in the inner header.</summary>
    private const short InnerMinimum = -175;

    /// <summary>The independent bearing stored for the root in the hmtx tail.</summary>
    private const short RootBearing = 39;

    /// <summary>The advance shared by all glyphs in the hmtx tail.</summary>
    private const ushort RootAdvance = 777;

    /// <summary>The component flag selecting raw metrics.</summary>
    private const ushort UseMyMetrics = 0x0200;

    /// <summary>Omits a singleton regardless of whether it supplies the unplaced origin.</summary>
    /// <param name="reverse">Whether the singleton follows the curve.</param>
    /// <param name="onCurve">Whether the singleton point is on the curve.</param>
    /// <param name="metricFlags">The component slots selecting metrics.</param>
    /// <param name="origin">The independently calculated origin in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true, 1, -268)]
    [Arguments(false, false, 2, 8)]
    [Arguments(false, false, 3, 8)]
    [Arguments(true, true, 1, 8)]
    [Arguments(true, false, 2, -268)]
    [Arguments(true, true, 3, -268)]
    public async Task GetGlyphOutlineUsesLastSelectedSourceWithSingleton(bool reverse, bool onCurve, int metricFlags, int origin)
    {
        const int markX = -42;
        const int markY = 79;
        const int curveX = 153;
        const int curveY = -79;
        const double fractionalSize = 17.25;
        const double beyondFloatIntegerPrecision = 16_777_217;
        CompositeComponent mark = new(WordOffsets, SingletonGlyph, markX, markY, []);
        CompositeComponent curve = new(WordOffsets, CurveGlyph, curveX, curveY, []);
        var fixture = Fixture(Glyph(RootMinimum, metricFlags, reverse ? [curve, mark] : [mark, curve]), onCurve);
        var face = Open(fixture);

        foreach (var size in new[] { fractionalSize, UnitsPerEm, beyondFloatIntegerPrecision })
        {
            var path = await Assert.That(face.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
            var scale = (float)size / UnitsPerEm;
            await Assert.That(path!.Figures.Count).IsEqualTo(1);
            await AssertCurve(path.Figures[0], (CurveStartX + curveX - origin) * scale, -curveY * scale, (CurveEndX + curveX - origin) * scale);
        }

        await AssertRootMetrics(face);
    }

    /// <summary>Uses the nested singleton first as a child point and then as a parent point for a visible curve.</summary>
    /// <param name="wordIndices">Whether the outer attachment encodes word indices.</param>
    /// <param name="rootFlags">The root slots selecting metrics.</param>
    /// <param name="innerFlags">The inner slots selecting metrics.</param>
    /// <param name="deepFlags">Whether the deepest edge selects the singleton.</param>
    /// <param name="origin">The independently calculated origin in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0, 2, 1, -339)]
    [Arguments(true, 1, 0, 1, -198)]
    [Arguments(false, 1, 2, 0, -169)]
    [Arguments(true, 1, 2, 1, -268)]
    [Arguments(false, 3, 2, 1, 8)]
    public async Task GetGlyphOutlineAttachesThroughNestedSingleton(bool wordIndices, int rootFlags, int innerFlags, int deepFlags, int origin)
    {
        const int rootPlacementX = 155;
        const int rootPlacementY = -60;
        const int innerPlacementX = -20;
        const int innerPlacementY = 91;
        const int deepPlacementX = 17;
        const int deepPlacementY = 30;
        const short deepMinimum = -240;
        const int singletonIndex = 3;
        const int curveControlX = 251;
        const int curveControlY = 501;
        const int visibleFigures = 2;
        var root = Glyph(RootMinimum, rootFlags, [new(WordOffsets, InnerGlyph, rootPlacementX, rootPlacementY, []), new(wordIndices ? (ushort)1 : (ushort)0, CurveGlyph, singletonIndex, 0, [])]);
        var inner = Glyph(InnerMinimum, innerFlags, [new(WordOffsets, CurveGlyph, innerPlacementX, innerPlacementY, []), new(0, DeepGlyph, 1, 0, [])]);
        var deep = Glyph(deepMinimum, deepFlags, [new(WordOffsets, SingletonGlyph, deepPlacementX, deepPlacementY, [])]);
        var face = Open(Fixture(root, onCurve: wordIndices, inner, deep));
        var path = await Assert.That(face.GetGlyphOutline(RootGlyph, UnitsPerEm, double.NaN)).IsTypeOf<PathGeometry>();

        await Assert.That(path!.Figures.Count).IsEqualTo(visibleFigures);
        var offsetX = rootPlacementX + innerPlacementX - origin;
        var offsetY = rootPlacementY + innerPlacementY;
        await AssertCurve(path.Figures[0], CurveStartX + offsetX, -offsetY, CurveEndX + offsetX);
        await AssertCurve(path.Figures[1], curveControlX + offsetX, -(curveControlY + offsetY), curveControlX + offsetX + CurveEndX - CurveStartX);
        await AssertRootMetrics(face);
    }

    /// <summary>Returns an empty path when the selected or unselected zero-contour glyph is present with a singleton.</summary>
    /// <param name="zeroInside">Whether the zero glyph shares the inner composite with the singleton.</param>
    /// <param name="reverse">Whether the zero glyph precedes its sibling.</param>
    /// <param name="onCurve">Whether the singleton point is on the curve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, true)]
    public async Task GetGlyphOutlineClearsMetricSingletonWithPresentZeroContour(bool zeroInside, bool reverse, bool onCurve)
    {
        const int useSecondComponentMetrics = 2;
        const int useBothComponentMetrics = 3;
        CompositeComponent mark = new(WordOffsets, SingletonGlyph, 0x11, 0x1E, []);
        CompositeComponent zero = new(WordOffsets, ZeroGlyph, 0x1D, 0x1F, []);
        CompositeComponent middle = new(WordOffsets, InnerGlyph, -0x4F, -0x16, []);
        CompositeComponent curve = new(1, CurveGlyph, 0, 1, []);
        CompositeComponent[] nestedZero = reverse ? [zero, mark] : [mark, zero];
        CompositeComponent[] rootZero = reverse ? [zero, middle] : [middle, zero];
        var inner = Glyph(InnerMinimum, useSecondComponentMetrics, zeroInside ? nestedZero : [mark, curve]);
        var root = Glyph(RootMinimum, useBothComponentMetrics, zeroInside ? [middle, curve] : rootZero);
        var face = Open(Fixture(root, onCurve, inner) with { EmptyGlyphHasHeader = true });

        foreach (var size in new[] { (double)UnitsPerEm, float.MaxValue })
        {
            var path = await Assert.That(face.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
            await Assert.That(path!.Figures.Count).IsEqualTo(0);
            await Assert.That(path.Bounds.IsEmpty).IsTrue();
        }

        await AssertRootMetrics(face);
    }

    /// <summary>Checks the visible quadratic's closed figure and endpoints.</summary>
    /// <param name="figure">The retained curve figure.</param>
    /// <param name="startX">The expected start x coordinate.</param>
    /// <param name="y">The expected common start and end y coordinate.</param>
    /// <param name="endX">The expected end x coordinate.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertCurve(PathFigure figure, double startX, double y, double endX)
    {
        await Assert.That(figure.StartPoint).IsEqualTo(new(startX, y));
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        var cubic = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        await Assert.That(cubic!.Point3).IsEqualTo(new(endX, y));
    }

    /// <summary>Checks that outline metric inheritance preserves the public raw root metrics.</summary>
    /// <param name="face">The face containing the metric composite.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRootMetrics(GlyphTypeface face)
    {
        await Assert.That(face.AdvanceWidths[RootGlyph]).IsEqualTo((double)RootAdvance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[RootGlyph]).IsEqualTo((double)RootBearing / UnitsPerEm);
        await Assert.That(face.RightSideBearings[RootGlyph]).IsEqualTo((double)(RootAdvance - RootBearing - (RootMaximum - RootMinimum)) / UnitsPerEm);
    }

    /// <summary>Applies the selected metrics to the component slots.</summary>
    /// <param name="minimum">The independently declared glyph minimum.</param>
    /// <param name="metricFlags">The slots selecting metrics.</param>
    /// <param name="components">The ordered components.</param>
    /// <returns>The authored composite glyph.</returns>
    private static CompositeGlyph Glyph(short minimum, int metricFlags, CompositeComponent[] components)
    {
        for (var index = 0; index < components.Length; index++)
        {
            if ((metricFlags & (1 << index)) != 0)
            {
                components[index] = components[index] with { Flags = (ushort)(components[index].Flags | UseMyMetrics) };
            }
        }

        const short lowerY = -500;
        const short upperY = 2_048;
        return new(new(minimum, lowerY, RootMaximum, upperY), components);
    }

    /// <summary>Creates independently distinguishable origins and raw horizontal metrics.</summary>
    /// <param name="root">The public composite.</param>
    /// <param name="onCurve">Whether the singleton point is on the curve.</param>
    /// <param name="inner">The optional inner composite.</param>
    /// <param name="deep">The optional deepest composite.</param>
    /// <returns>The authored font controls.</returns>
    private static CompositeFixture Fixture(CompositeGlyph root, bool onCurve, CompositeGlyph? inner = null, CompositeGlyph? deep = null)
    {
        var glyphs = new Dictionary<int, CompositeGlyph> { [RootGlyph] = root };
        if (inner is not null)
        {
            glyphs[InnerGlyph] = inner;
        }

        if (deep is not null)
        {
            glyphs[DeepGlyph] = deep;
        }

        return new(glyphs, LeafPoints: [new(-0x96, -0x32, onCurve)])
        {
            LeafEnds = [0],
            LeafHeaderMinimumX = -0x97,
            CurveHeaderMinimumX = -0x0C,
            Bearings = new Dictionary<int, short> { [SingletonGlyph] = 0x75, [CurveGlyph] = -0x14, [RootGlyph] = RootBearing, [InnerGlyph] = 0x17, [ZeroGlyph] = 0x49, [DeepGlyph] = -0x47 },
            Advances = new Dictionary<int, ushort> { [0] = RootAdvance },
            LongHorizontalMetricCount = 1,
        };
    }

    /// <summary>Opens an isolated source in the public font cache.</summary>
    /// <param name="fixture">The independent font controls.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface Open(CompositeFixture fixture)
    {
        var identity = Guid.NewGuid().ToString("N");
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "Fixture.ttf");
        File.WriteAllBytes(path, CreateComposite(fixture with { Identity = identity }));
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new(new Uri(path));
    }
}
