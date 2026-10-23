// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks PathFigure formatting against the pinned WPF path serializer behavior.</summary>
public sealed class PathFigureFormattingParityTests
{
    /// <summary>Closed figures use WPF's lowercase close command and null segment collections format empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedAndNullSegmentFiguresMatchWpfMarkup()
    {
        var closed = new PathFigure(new(1, 0), [], true);
        var missingSegments = new PathFigure { Segments = null!, IsClosed = true };

        await Assert.That(closed.ToString(CultureInfo.InvariantCulture)).IsEqualTo("M1,0z");
        await Assert.That(missingSegments.ToString(CultureInfo.InvariantCulture)).IsEqualTo("M0,0z");
    }

    /// <summary>Polyline emptiness differs from the empty poly-Bezier and poly-quadratic commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PolySegmentEmptyAndNullPointCollectionsMatchWpfMarkup()
    {
        var figure = new PathFigure(
        new(0, 0),
        [
            new PolyLineSegment([], true),
            new PolyBezierSegment([], true),
            new PolyQuadraticBezierSegment([], true),
        ],
        false);
        var nullPolyCollections = new PathFigure(
        new(0, 0),
        [
            new PolyLineSegment { Points = null! },
            new PolyBezierSegment { Points = null! },
            new PolyQuadraticBezierSegment { Points = null! },
        ],
        false);

        await Assert.That(figure.ToString(CultureInfo.InvariantCulture)).IsEqualTo("M0,0CQ");
        await Assert.That(nullPolyCollections.ToString(CultureInfo.InvariantCulture)).IsEqualTo("M0,0");
    }

    /// <summary>All concrete segment families keep WPF command order and coordinate separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SegmentCommandsUseWpfOrderAndCultureSeparators()
    {
        var figure = new PathFigure(
        new(1, 0),
        [
            new LineSegment(new(0, 1), true),
            new BezierSegment(new(0, 1), new(1, 0), new(1, 1), true),
            new QuadraticBezierSegment(new(0, 1), new(1, 0), true),
            new ArcSegment(new(0, 1), new(1, 1), 0, false, SweepDirection.Clockwise, true),
            new PolyLineSegment([new(0, 1), new(1, 0)], true),
            new PolyBezierSegment([new(0, 1), new(1, 0), new(1, 1)], true),
            new PolyQuadraticBezierSegment([new(0, 1), new(1, 0)], true),
        ],
        false);

        await Assert.That(figure.ToString(CultureInfo.InvariantCulture)).IsEqualTo("M1,0L0,1C0,1 1,0 1,1Q0,1 1,0A1,1 0 0 1 0,1L0,1 1,0C0,1 1,0 1,1Q0,1 1,0");
        await Assert.That(figure.ToString(CultureInfo.GetCultureInfo("fr-FR")).StartsWith("M1;0L0;1", StringComparison.Ordinal)).IsTrue();
    }
}
