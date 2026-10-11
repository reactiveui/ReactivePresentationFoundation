// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the geometry, bounds, pressure scaling and tip transform of strokes, which follow the WPF ink engine.</summary>
public sealed class InkEngineGeometryTests
{
    /// <summary>The factor that turns a size into the distance from the centre to an edge.</summary>
    private const double Half = 0.5;

    /// <summary>The width of the tip the checks use.</summary>
    private const double TipWidth = 4;

    /// <summary>The height of the tip the checks use.</summary>
    private const double TipHeight = 2;

    /// <summary>The distance between the two points of the stroke the checks draw.</summary>
    private const double Distance = 10;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.0001;

    /// <summary>The pressure scale of a pressure of zero.</summary>
    private const double LowestPressureScale = 0.25;

    /// <summary>The pressure scale of a pressure of one.</summary>
    private const double HighestPressureScale = 1.75;

    /// <summary>The size of the square tip that is turned by the tip transform.</summary>
    private const double SquareSize = 2;

    /// <summary>The angle in degrees the tip transform turns the tip by.</summary>
    private const double TurnAngle = 45;

    /// <summary>The factor that turns the size of a square into the distance from its centre to a corner.</summary>
    private const double HalfDiagonalOfUnitSquare = 1.4142135623730951;

    /// <summary>The width the size change check gives the tip.</summary>
    private const double WidenedTipWidth = 8;

    /// <summary>The number of points after which the pressures of the fitted stroke repeat.</summary>
    private const int PressureCycle = 2;

    /// <summary>The pressure of every other point of the fitted stroke.</summary>
    private const float LowPressure = 0.25F;

    /// <summary>The pressure of the points between those of the lower pressure.</summary>
    private const float HighPressure = 0.75F;

    /// <summary>The number of points of the stroke that is fitted to a curve.</summary>
    private const int CurvePointCount = 5;

    /// <summary>The height of every other point of the stroke that is fitted to a curve.</summary>
    private const double CurveRise = 12;

    /// <summary>A rectangular tip covers a rectangle around each point and the segment between them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleTipBoundsCoverTheTipAtBothEnds()
    {
        var stroke = CreateLine(StylusTip.Rectangle);
        var bounds = stroke.GetBounds();
        await Assert.That(bounds.Left).IsEqualTo(-TipWidth * Half).Within(Tolerance);
        await Assert.That(bounds.Top).IsEqualTo(-TipHeight * Half).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(Distance + TipWidth).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(TipHeight).Within(Tolerance);
        var geometry = stroke.GetGeometry().Bounds;
        await Assert.That(geometry.Width).IsEqualTo(Distance + TipWidth).Within(Tolerance);
        await Assert.That(geometry.Height).IsEqualTo(TipHeight).Within(Tolerance);
    }

    /// <summary>An elliptical tip is as wide and as high as its size says, not as wide as its larger side in both directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseTipBoundsFollowWidthAndHeight()
    {
        var bounds = CreateLine(StylusTip.Ellipse).GetBounds();
        await Assert.That(bounds.Width).IsEqualTo(Distance + TipWidth).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(TipHeight).Within(Tolerance);
    }

    /// <summary>The pressure of a stylus point scales the tip from a quarter to one and three quarters of its size, unless the attributes ignore pressure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressureScalesTheTipOfEachNode()
    {
        var low = CreatePoint(0, 0).GetBounds();
        await Assert.That(low.Width).IsEqualTo(TipWidth * LowestPressureScale).Within(Tolerance);
        await Assert.That(low.Height).IsEqualTo(TipHeight * LowestPressureScale).Within(Tolerance);

        var high = CreatePoint(1, 0).GetBounds();
        await Assert.That(high.Width).IsEqualTo(TipWidth * HighestPressureScale).Within(Tolerance);

        var ignored = CreatePoint(0, 0, ignorePressure: true).GetBounds();
        await Assert.That(ignored.Width).IsEqualTo(TipWidth).Within(Tolerance);
    }

    /// <summary>The stylus tip transform turns the tip, so a square that is turned by 45 degrees reaches its diagonal on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusTipTransformReachesTheBounds()
    {
        var attributes = new DrawingAttributes
        {
            StylusTip = StylusTip.Rectangle,
            Width = SquareSize,
            Height = SquareSize,
            IgnorePressure = true,
            StylusTipTransform = Matrix.Identity,
        };
        var turn = Matrix.Identity;
        turn.Rotate(TurnAngle);
        attributes.StylusTipTransform = turn;
        var stroke = new Stroke(new StylusPointCollection([new Point(0, 0)]), attributes);

        var bounds = stroke.GetBounds();
        await Assert.That(bounds.Width).IsEqualTo(SquareSize * HalfDiagonalOfUnitSquare).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(SquareSize * HalfDiagonalOfUnitSquare).Within(Tolerance);
        await Assert.That(stroke.GetGeometry().Bounds.Width).IsEqualTo(SquareSize * HalfDiagonalOfUnitSquare).Within(Tolerance);
    }

    /// <summary>Fitting a stroke to a curve keeps its end points and adds points between them, which carry an interpolated pressure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FitToCurveAddsPointsBetweenTheEnds()
    {
        var points = new StylusPointCollection();
        for (var i = 0; i < CurvePointCount; i++)
        {
            points.Add(new StylusPoint(i * Distance, i % PressureCycle == 0 ? 0 : CurveRise, i % PressureCycle == 0 ? LowPressure : HighPressure));
        }

        var stroke = new Stroke(points, new DrawingAttributes { FitToCurve = true });
        var fitted = stroke.GetBezierStylusPoints();
        await Assert.That(fitted.Count).IsGreaterThan(points.Count);
        await Assert.That(fitted[0].X).IsEqualTo(0).Within(Tolerance);
        await Assert.That(fitted[^1].X).IsEqualTo((CurvePointCount - 1) * Distance).Within(Tolerance);
        await Assert.That(fitted[0].PressureFactor).IsEqualTo(points[0].PressureFactor).Within((float)Tolerance);

        var polyline = new Stroke(points.Clone(), new DrawingAttributes { FitToCurve = false });
        await Assert.That(polyline.GetBezierStylusPoints().Count).IsGreaterThan(0);
        var fittedBounds = stroke.GetBounds();
        var polylineBounds = polyline.GetBounds();
        await Assert.That(fittedBounds.Height).IsLessThan(polylineBounds.Height + Tolerance);
    }

    /// <summary>A highlighter draws with the opacity of a highlighter, and its geometry matches the geometry of the same stroke without the flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighlighterGeometryMatchesThePlainStroke()
    {
        var plain = CreateLine(StylusTip.Rectangle);
        var highlighter = CreateLine(StylusTip.Rectangle);
        highlighter.DrawingAttributes.IsHighlighter = true;
        await Assert.That(highlighter.GetGeometry().Bounds.Width).IsEqualTo(plain.GetGeometry().Bounds.Width).Within(Tolerance);
        await Assert.That(highlighter.GetBounds().Width).IsEqualTo(plain.GetBounds().Width).Within(Tolerance);
    }

    /// <summary>Changing the size of the attributes rebuilds the geometry and bounds that were cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheSizeInvalidatesTheCachedGeometry()
    {
        var stroke = CreateLine(StylusTip.Rectangle);
        var before = stroke.GetBounds().Width;
        _ = stroke.GetGeometry();
        stroke.DrawingAttributes.Width = WidenedTipWidth;
        await Assert.That(stroke.GetBounds().Width).IsEqualTo(before + TipWidth).Within(Tolerance);
        await Assert.That(stroke.GetGeometry().Bounds.Width).IsEqualTo(before + TipWidth).Within(Tolerance);
    }

    /// <summary>Creates a stroke with two points that lie a distance apart on the horizontal axis.</summary>
    /// <param name="tip">The shape of the tip.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLine(StylusTip tip)
    {
        var attributes = new DrawingAttributes { StylusTip = tip, Width = TipWidth, Height = TipHeight, IgnorePressure = true };
        return new(new StylusPointCollection([new Point(0, 0), new Point(Distance, 0)]), attributes);
    }

    /// <summary>Creates a stroke with one point that has a pressure.</summary>
    /// <param name="pressure">The pressure of the point.</param>
    /// <param name="y">The vertical position of the point.</param>
    /// <param name="ignorePressure">Whether the attributes ignore the pressure.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreatePoint(float pressure, double y, bool ignorePressure = false)
    {
        var attributes = new DrawingAttributes { StylusTip = StylusTip.Rectangle, Width = TipWidth, Height = TipHeight, IgnorePressure = ignorePressure };
        return new(new StylusPointCollection([new StylusPoint(0, y, pressure)]), attributes);
    }
}
