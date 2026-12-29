// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Compares normalized cubics with WPF 11 and checks the boundary of direct contour emission.</summary>
public sealed class GlyphContourTests
{
    /// <summary>Fractional em size used in the WPF observations.</summary>
    private const double Size = 12.5;

    /// <summary>Controlled glyph with one off-curve design point.</summary>
    private const ushort Curve = 2;

    /// <summary>Coordinate tolerance for the single-precision WPF geometry.</summary>
    private const double Tolerance = 0.000002;

    /// <summary>Checks the upper split and the rotated curve, including retained drawing geometry.</summary>
    /// <param name="sideways">Whether to rotate the oblique glyph.</param>
    /// <param name="startX">Observed start X.</param>
    /// <param name="startY">Observed start Y.</param>
    /// <param name="controlX">Observed first cubic control X.</param>
    /// <param name="controlY">Observed first cubic control Y.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 4.198534965515137, -3.1312496662139893, 5.033951759338379, -3.1312499046325684)]
    [Arguments(true, 10.6533203125, -1.887500286102295, 5.344140529632568, 1.4500000476837158)]
    public async Task NormalizesFractionalObliqueCurve(bool sideways, double startX, double startY, double controlX, double controlY)
    {
        const int uprightCount = 3;
        const int sidewaysCount = 2;
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create());
        var face = new GlyphTypeface(fixture.Uri, StyleSimulations.ItalicSimulation);
        var run = new GlyphRun(face, 0, sideways, Size, 1, [Curve], default, [Size], null!, null!, null!, null!, null!, null!);
        var group = (GeometryGroup)run.BuildGeometry();
        var path = (PathGeometry)group.Children[0];
        var retained = PathGeometry.CreateFromGeometry(run.GetDrawingGeometry(kept: true));
        foreach (var geometry in new[] { path, retained })
        {
            var figure = geometry.Figures[0];
            await Assert.That(figure.IsClosed).IsTrue();
            await Assert.That((figure.StartPoint - new Point(startX, startY)).Length).IsLessThan(Tolerance);
            await Assert.That(figure.Segments.Count).IsEqualTo(sideways ? sidewaysCount : uprightCount);
            var curve = (BezierSegment)figure.Segments[sideways ? 1 : 0];
            await Assert.That((curve.Point1 - new Point(controlX, controlY)).Length).IsLessThan(Tolerance);
            await Assert.That(figure.Segments[sideways ? 0 : 1]).IsTypeOf<LineSegment>();
            await Assert.That(((BezierSegment)figure.Segments[^1]).Point3).IsEqualTo(figure.StartPoint);
        }
    }

    /// <summary>Reverses a counterclockwise ring and keeps consecutive cubics packed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReversesPackedCubicsWithoutLosingControls()
    {
        const int points = 12;
        const double radius = 3;
        const double handle = 2;
        var path = PathGeometry.CreateFromGeometry(Geometry.Parse("M0,-3 C-2,-3 -3,-2 -3,0 -3,2 -2,3 0,3 2,3 3,2 3,0 3,-2 2,-3 0,-3 Z"));
        var normalized = GlyphContour.Normalize(path);
        await Assert.That(normalized).IsNotNull();
        var figure = normalized!.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        var curves = (PolyBezierSegment)figure.Segments[0];
        await Assert.That(curves.Points.Count).IsEqualTo(points);
        await Assert.That(curves.Points[0]).IsEqualTo(new(handle, -radius));
        await Assert.That(curves.Points[^1]).IsEqualTo(figure.StartPoint);
    }

    /// <summary>Applies child transforms before the group transform and remeasures changed paths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasuresTransformedCurveExtremaAcrossChildren()
    {
        const double childOffset = 4;
        const double scale = 2;
        const double peak = -1.5;
        const double width = 12;
        const double height = 3.5;
        var curve = PathGeometry.CreateFromGeometry(Geometry.Parse("M0,0 C0,-1 2,-1 2,0 Z"));
        curve.Transform = new TranslateTransform(childOffset, 0);
        var group = new GeometryGroup { Transform = new ScaleTransform(scale, scale) };
        group.Children.Add(PathGeometry.CreateFromGeometry(Geometry.Parse("M0,0 L1,0 0,1 Z")));
        group.Children.Add(curve);
        await Assert.That(group.Bounds).IsEqualTo(new(0, peak, width, height));
        curve.Transform = Transform.Identity;
        await Assert.That(group.Bounds).IsEqualTo(new(0, peak, childOffset, height));
    }

    /// <summary>Self-intersection, counters and zero-area contours require winding resolution.</summary>
    /// <param name="data">The path to check.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("M0,0 L6,6 0,6 6,0 Z")]
    [Arguments("M0,0 L6,0 6,6 0,6 Z M1,1 L1,3 3,3 Z")]
    [Arguments("M0,0 L1,1 2,2 Z")]
    [Arguments("M0,0 L5,0 1,1 0,5 Z")]
    [Arguments("M0,0 L5,0 5,5")]
    public async Task ComplexContoursUseGeneralOutline(string data)
    {
        var path = PathGeometry.CreateFromGeometry(Geometry.Parse(data));
        await Assert.That(GlyphContour.Normalize(path)).IsNull();
    }
}
