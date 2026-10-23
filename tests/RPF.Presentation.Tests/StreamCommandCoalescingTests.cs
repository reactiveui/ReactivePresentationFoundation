// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF stream command batching and retained segment shapes.</summary>
public sealed class StreamCommandCoalescingTests
{
    /// <summary>The 2 sample value.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 3 sample value.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 4 sample value.</summary>
    private const int SampleInt4 = 4;

    /// <summary>The 5 sample value.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 6 sample value.</summary>
    private const int SampleInt6 = 6;

    /// <summary>The 7 sample value.</summary>
    private const int SampleInt7 = 7;

    /// <summary>The 8 sample value.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 9 sample value.</summary>
    private const int SampleInt9 = 9;

    /// <summary>The 10 sample value.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 11 sample value.</summary>
    private const int SampleInt11 = 11;

    /// <summary>The 12 sample value.</summary>
    private const int SampleInt12 = 12;

    /// <summary>The 13 sample value.</summary>
    private const int SampleInt13 = 13;

    /// <summary>The 14 sample value.</summary>
    private const int SampleInt14 = 14;

    /// <summary>The 15 sample value.</summary>
    private const int SampleInt15 = 15;

    /// <summary>The 99 sample value.</summary>
    private const int SampleInt99 = 99;

    /// <summary>The 98 sample value.</summary>
    private const int SampleInt98 = 98;

    /// <summary>The 97 sample value.</summary>
    private const int SampleInt97 = 97;

    /// <summary>The 96 sample value.</summary>
    private const int SampleInt96 = 96;

    /// <summary>Adjacent scalar and poly lines share one batch until an arc terminates it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedLinesAndArcMaterializeAtBoundaries()
    {
        StreamGeometry stream = new();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.LineTo(new(1, 1), true, false);
            context.PolyLineTo([new(SampleInt2, SampleInt2), new(SampleInt3, SampleInt3)], true, false);
            context.ArcTo(new(SampleInt4, SampleInt4), new(1, 1), 0, false, SweepDirection.Clockwise, true, true);
            context.LineTo(new(SampleInt5, SampleInt5), true, false);
        }

        PathFigure figure = PathGeometry.CreateFromGeometry(stream).Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(SampleInt3);
        await Assert.That(figure.Segments[0]).IsTypeOf<PolyLineSegment>();
        await Assert.That(((PolyLineSegment)figure.Segments[0]).Points.Count).IsEqualTo(SampleInt3);
        await Assert.That(figure.Segments[1]).IsTypeOf<ArcSegment>();
        await Assert.That(figure.Segments[1].IsSmoothJoin).IsTrue();
        await Assert.That(figure.Segments[SampleInt2]).IsTypeOf<LineSegment>();
    }

    /// <summary>Curve batches choose scalar for one complete group and poly for multiple groups.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurveGroupsUseScalarOrPolyShapes()
    {
        StreamGeometry stream = new();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.BezierTo(new(1, 1), new(SampleInt2, SampleInt2), new(SampleInt3, SampleInt3), true, false);
            context.PolyBezierTo([new(SampleInt4, SampleInt4), new(SampleInt5, SampleInt5), new(SampleInt6, SampleInt6)], true, false);
            context.QuadraticBezierTo(new(SampleInt7, SampleInt7), new(SampleInt8, SampleInt8), true, false);
            context.PolyQuadraticBezierTo([new(SampleInt9, SampleInt9), new(SampleInt10, SampleInt10)], true, false);
            context.BezierTo(new(SampleInt11, SampleInt11), new(SampleInt12, SampleInt12), new(SampleInt13, SampleInt13), true, false);
            context.PolyQuadraticBezierTo([new(SampleInt14, SampleInt14), new(SampleInt15, SampleInt15)], true, false);
        }

        PathFigure figure = PathGeometry.CreateFromGeometry(stream).Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(SampleInt4);
        await Assert.That(figure.Segments[0]).IsTypeOf<PolyBezierSegment>();
        await Assert.That(((PolyBezierSegment)figure.Segments[0]).Points.Count).IsEqualTo(SampleInt6);
        await Assert.That(figure.Segments[1]).IsTypeOf<PolyQuadraticBezierSegment>();
        await Assert.That(((PolyQuadraticBezierSegment)figure.Segments[1]).Points.Count).IsEqualTo(SampleInt4);
        await Assert.That(figure.Segments[SampleInt2]).IsTypeOf<BezierSegment>();
        await Assert.That(figure.Segments[SampleInt3]).IsTypeOf<QuadraticBezierSegment>();
    }

    /// <summary>Changes to either segment flag and new figures flush the current batch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlagsAndFiguresSplitBatches()
    {
        StreamGeometry stream = new();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.LineTo(new(1, 1), true, false);
            context.LineTo(new(SampleInt2, SampleInt2), false, false);
            context.LineTo(new(SampleInt3, SampleInt3), false, true);
            context.BeginFigure(new(SampleInt4, SampleInt4), false, true);
            context.LineTo(new(SampleInt5, SampleInt5), false, true);
        }

        PathGeometry path = PathGeometry.CreateFromGeometry(stream);
        await Assert.That(path.Figures.Count).IsEqualTo(SampleInt2);
        await Assert.That(path.Figures[0].Segments.Count).IsEqualTo(SampleInt3);
        await Assert.That(path.Figures[0].Segments[1].IsStroked).IsFalse();
        await Assert.That(path.Figures[0].Segments[SampleInt2].IsSmoothJoin).IsTrue();
        await Assert.That(path.Figures[1].Segments[0]).IsTypeOf<LineSegment>();
    }

    /// <summary>Null, empty, and incomplete poly commands leave existing batches intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyAndTruncatedPolyCommandsDoNotSplitBatches()
    {
        StreamGeometry stream = new();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.BezierTo(new(1, 1), new(SampleInt2, SampleInt2), new(SampleInt3, SampleInt3), true, false);
            context.PolyBezierTo(null!, false, true);
            context.PolyBezierTo([new(SampleInt99, SampleInt99), new(SampleInt98, SampleInt98)], false, true);
            context.PolyBezierTo([new(SampleInt4, SampleInt4), new(SampleInt5, SampleInt5), new(SampleInt6, SampleInt6), new(SampleInt97, SampleInt97)], true, false);
            context.PolyQuadraticBezierTo([], false, true);
            context.PolyQuadraticBezierTo([new(SampleInt96, SampleInt96)], false, true);
        }

        PathFigure figure = PathGeometry.CreateFromGeometry(stream).Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        await Assert.That(figure.Segments[0]).IsTypeOf<PolyBezierSegment>();
        await Assert.That(((PolyBezierSegment)figure.Segments[0]).Points.Count).IsEqualTo(SampleInt6);
        await Assert.That(((PolyBezierSegment)figure.Segments[0]).Points[SampleInt5]).IsEqualTo(new(SampleInt6, SampleInt6));
    }
}
