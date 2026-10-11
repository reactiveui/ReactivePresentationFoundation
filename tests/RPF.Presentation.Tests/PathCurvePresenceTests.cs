// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks structural curve queries with missing and changing segment collections.</summary>
public sealed class PathCurvePresenceTests
{
    /// <summary>A missing segment collection reports no curves through nested geometry queries.</summary>
    /// <param name="frozen">Whether the queried graph is frozen.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullSegmentsContainNoCurves(bool frozen)
    {
        PathFigure figure = new() { Segments = null! };
        PathGeometry path = new([figure]);
        GeometryGroup group = new() { Children = new() { path } };
        if (frozen)
        {
            group.Freeze();
        }

        await Assert.That(figure.MayHaveCurves()).IsFalse();
        await Assert.That(path.MayHaveCurves()).IsFalse();
        await Assert.That(group.MayHaveCurves()).IsFalse();
        await Assert.That(path.IsEmpty()).IsFalse();
    }

    /// <summary>Queries follow collection replacement and ignore empty polycurves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TracksCollectionReplacementAndEmptyCurves()
    {
        PathFigure figure = new() { Segments = null! };
        PathGeometry path = new([figure]);
        figure.Segments = new() { new LineSegment(), new PolyLineSegment() };
        await Assert.That(path.MayHaveCurves()).IsFalse();
        figure.Segments.Add(new PolyBezierSegment());
        await Assert.That(path.MayHaveCurves()).IsFalse();
        figure.Segments.Add(new ArcSegment());
        await Assert.That(figure.MayHaveCurves()).IsTrue();
        await Assert.That(path.MayHaveCurves()).IsTrue();
        figure.Segments = null!;
        await Assert.That(path.MayHaveCurves()).IsFalse();
    }

    /// <summary>Polycurves require their minimum number of control and endpoint coordinates.</summary>
    /// <param name="cubic">Whether the segment is cubic rather than quadratic.</param>
    /// <param name="count">The number of points in the segment.</param>
    /// <param name="curved">Whether WPF classifies the segment as curved.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, 0, false)]
    [Arguments(true, 1, false)]
    [Arguments(true, 2, false)]
    [Arguments(true, 3, true)]
    [Arguments(true, 4, true)]
    [Arguments(false, 0, false)]
    [Arguments(false, 1, false)]
    [Arguments(false, 2, true)]
    [Arguments(false, 3, true)]
    public async Task PolycurveMinimumPointCounts(bool cubic, int count, bool curved)
    {
        PointCollection points = new();
        for (var index = 0; index < count; index++)
        {
            points.Add(default);
        }

        PathSegment segment = cubic ? new PolyBezierSegment(points, true) : new PolyQuadraticBezierSegment(points, true);
        PathFigure figure = new(default, [segment], false);
        await Assert.That(figure.MayHaveCurves()).IsEqualTo(curved);
        await Assert.That(new PathGeometry([figure]).MayHaveCurves()).IsEqualTo(curved);
    }

    /// <summary>A figure without segments does not hide a subsequent curved figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContinuesPastFigureWithoutSegments()
    {
        PathGeometry path = new([
            new PathFigure { Segments = null! },
            new PathFigure(default, [new ArcSegment()], false),
        ]);
        await Assert.That(path.MayHaveCurves()).IsTrue();
    }
}
