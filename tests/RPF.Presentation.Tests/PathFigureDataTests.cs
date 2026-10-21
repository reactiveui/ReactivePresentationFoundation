// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies managed path figure ownership and segment constructor values.</summary>
public sealed class PathFigureDataTests
{
    /// <summary>The 2 sample value used by geometry assertions.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 3 sample value used by geometry assertions.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 7 sample value used by geometry assertions.</summary>
    private const int SampleInt7 = 7;

    /// <summary>The 8 sample value used by geometry assertions.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 5 sample value used by geometry assertions.</summary>
    private const int SampleInt5 = 5;

    /// <summary>Cloning a figure duplicates its nested segments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureCloneOwnsIndependentSegments()
    {
        var sourceSegment = new LineSegment(new(SampleInt2, SampleInt3), true);
        var source = new PathFigure(new(1, 1), [sourceSegment], false);
        var clone = source.Clone();
        var clonedSegment = (LineSegment)clone.Segments[0];
        clonedSegment.Point = new(SampleInt7, SampleInt8);

        await Assert.That(source.StartPoint).IsEqualTo(new(1, 1));
        await Assert.That(source.Segments[0]).IsSameReferenceAs(sourceSegment);
        await Assert.That(sourceSegment.Point).IsEqualTo(new(SampleInt2, SampleInt3));
        await Assert.That(clonedSegment.Point).IsEqualTo(new(SampleInt7, SampleInt8));
        await Assert.That(source.IsFilled).IsTrue();
        await Assert.That(source.IsClosed).IsFalse();
    }

    /// <summary>The figure collection clones its owned figure graph and freezes it recursively.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureCollectionClonesAndFreezesOwnedGraph()
    {
        var figure = new PathFigure(new(0, 0), [new PolyLineSegment([new(1, SampleInt2)], true)], true);
        var figures = new PathFigureCollection { figure };
        var clone = figures.Clone();
        var clonedFigure = clone[0];
        figures.Freeze();

        await Assert.That(clonedFigure).IsNotSameReferenceAs(figure);
        await Assert.That(clonedFigure.Segments[0]).IsNotSameReferenceAs(figure.Segments[0]);
        await Assert.That(figures.IsFrozen).IsTrue();
        await Assert.That(figure.IsFrozen).IsTrue();
        await Assert.That(figure.Segments.IsFrozen).IsTrue();
    }

    /// <summary>Segments retain the smooth-join flag in their dependency property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SegmentConstructorsRetainSmoothJoinValue()
    {
        var segment = new LineSegment(new(1, SampleInt2), false) { IsSmoothJoin = true };
        await Assert.That(segment.IsSmoothJoin).IsTrue();
    }

    /// <summary>The path parser handles relative, smooth, arc, close, and fill commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryParserBuildsFiguresAndSegments()
    {
        var geometry = PathGeometry.CreateFromGeometry(Geometry.Parse("F1 M1,2 l3,4 h2 v-1 c1,0 2,0 3,1 s2,1 3,0 q1,2 2,0 t2,0 a2,3 45 0 1 4,5 z"));
        var figure = geometry.Figures[0];

        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(figure.StartPoint).IsEqualTo(new(1, SampleInt2));
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(SampleInt8);
        await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>();
        await Assert.That(figure.Segments[SampleInt3]).IsTypeOf<BezierSegment>();
        await Assert.That(figure.Segments[SampleInt5]).IsTypeOf<QuadraticBezierSegment>();
        await Assert.That(figure.Segments[SampleInt7]).IsTypeOf<ArcSegment>();
    }
}
