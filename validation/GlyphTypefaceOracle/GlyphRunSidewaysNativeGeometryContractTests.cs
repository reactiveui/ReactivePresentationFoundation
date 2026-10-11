// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks sideways glyph-run paths against controlled native WPF observations.</summary>
public sealed class GlyphRunSidewaysNativeGeometryContractTests
{
    /// <summary>The tolerance for float-rounded native coordinates.</summary>
    private const double Tolerance = 0.00002;

    /// <summary>A blank glyph advances the curved glyph, and vertical metrics change the sideways origins.</summary>
    /// <param name="verticalMetrics">Whether the face has explicit vertical metrics.</param>
    /// <param name="polygonX">The observed polygon start X.</param>
    /// <param name="curveX">The observed curve start X.</param>
    /// <param name="curveControlX">The observed cubic control X.</param>
    /// <param name="curveLeft">The observed curve bounds X.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 40.25, 53.5, 50.15999984741211, 50.994998931884766)]
    [Arguments(true, 39D, -277.17999267578125, -280.5199890136719, -279.68499755859375)]
    public async Task SidewaysPathsUseVerticalMetricsOffsetsAndRunAdvances(bool verticalMetrics, double polygonX, double curveX, double curveControlX, double curveLeft)
    {
        const double firstAdvance = 9;
        const double blankAdvance = 7;
        const double lastAdvance = 2;
        const double originX = 31;
        const double originY = -17;
        const double size = 10;
        const double offsetX = 1.25;
        const double offsetY = 2.5;
        const double lastOffsetX = -1.5;
        const double lastOffsetY = -0.75;
        const ushort blank = 5;
        const ushort curveGlyph = 2;
        const int expectedChildren = 2;
        var bytes = verticalMetrics
            ? ControlledTrueTypeFont.CreateVerticalMetrics()
            : ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N"), null, null));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = face;
        run.FontRenderingEmSize = size;
        run.GlyphIndices = [1, blank, curveGlyph];
        run.AdvanceWidths = [firstAdvance, blankAdvance, lastAdvance];
        run.GlyphOffsets = [new(offsetX, offsetY), default, new(lastOffsetX, lastOffsetY)];
        run.BaselineOrigin = new(originX, originY);
        run.IsSideways = true;
        init.EndInit();

        var group = await Assert.That(run.BuildGeometry()).IsTypeOf<GeometryGroup>();
        await Assert.That(group!.Children.Count).IsEqualTo(expectedChildren);
        var polygon = await Assert.That(group.Children[0]).IsTypeOf<PathGeometry>();
        await AssertPolygon(polygon!, polygonX);
        var curve = await Assert.That(group.Children[1]).IsTypeOf<PathGeometry>();
        await AssertCurve(curve!, curveX, curveControlX, curveLeft);
    }

    /// <summary>Checks the rotated triangle path and bounds.</summary>
    /// <param name="polygon">The polygon path.</param>
    /// <param name="polygonX">Its expected start X.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPolygon(PathGeometry polygon, double polygonX)
    {
        const int polygonPoints = 3;
        const double top = -21.700000762939453;
        const double bottom = -17.700000762939453;
        const double width = 6;
        const double height = 4;
        await Assert.That(polygon!.Figures.Count).IsEqualTo(1);
        var figure = polygon.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await AssertPoint(figure.StartPoint, polygonX, top);
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        var lines = await Assert.That(figure.Segments[0]).IsTypeOf<PolyLineSegment>();
        await Assert.That(lines!.Points.Count).IsEqualTo(polygonPoints);
        await AssertPoint(lines.Points[0], polygonX, bottom);
        await AssertPoint(lines.Points[1], polygonX - width, bottom);
        await AssertPoint(lines.Points[2], polygonX, top);
        await AssertBounds(polygon.Bounds, polygonX - width, top, width, height);
    }

    /// <summary>Checks the rotated cubic path and its actual curve bounds.</summary>
    /// <param name="curve">The curved glyph path.</param>
    /// <param name="curveX">The expected start X.</param>
    /// <param name="curveControlX">The expected control X.</param>
    /// <param name="curveLeft">The expected bounds X.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertCurve(PathGeometry curve, double curveX, double curveControlX, double curveLeft)
    {
        const int expectedSegments = 2;
        const double top = -17.760000228881836;
        const double bottom = -13.75;
        const double firstControlY = -15.09000015258789;
        const double secondControlY = -16.426666259765625;
        const double height = 4.010000228881836;
        await Assert.That(curve!.Figures.Count).IsEqualTo(1);
        var curvedFigure = curve.Figures[0];
        await Assert.That(curvedFigure.IsClosed).IsTrue();
        await AssertPoint(curvedFigure.StartPoint, curveX, top);
        await Assert.That(curvedFigure.Segments.Count).IsEqualTo(expectedSegments);
        var line = await Assert.That(curvedFigure.Segments[0]).IsTypeOf<LineSegment>();
        await AssertPoint(line!.Point, curveX, bottom);
        var bezier = await Assert.That(curvedFigure.Segments[1]).IsTypeOf<BezierSegment>();
        await AssertPoint(bezier!.Point1, curveControlX, firstControlY);
        await AssertPoint(bezier.Point2, curveControlX, secondControlY);
        await AssertPoint(bezier.Point3, curveX, top);
        await AssertBounds(curve.Bounds, curveLeft, top, curveX - curveLeft, height);
    }

    /// <summary>Compares the coordinates of a float-rounded native point.</summary>
    /// <param name="actual">The observed point.</param>
    /// <param name="x">The expected horizontal coordinate.</param>
    /// <param name="y">The expected vertical coordinate.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPoint(Point actual, double x, double y)
    {
        await Assert.That(Math.Abs(actual.X - x)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Y - y)).IsLessThan(Tolerance);
    }

    /// <summary>Compares a native geometry's float-rounded bounds.</summary>
    /// <param name="actual">The observed bounds.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect actual, double x, double y, double width, double height)
    {
        await AssertPoint(actual.TopLeft, x, y);
        await Assert.That(Math.Abs(actual.Width - width)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Height - height)).IsLessThan(Tolerance);
    }
}
