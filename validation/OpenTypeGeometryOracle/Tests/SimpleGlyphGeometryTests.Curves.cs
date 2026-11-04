// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Pins native-observed cubic coordinates through real geometry conversion.</summary>
public sealed partial class SimpleGlyphGeometryTests
{
    /// <summary>Checks stored cubic coordinates against fixed genuine WPF observations.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <param name="start">The observed starting x.</param>
    /// <param name="first">The observed first control x.</param>
    /// <param name="second">The observed second control x.</param>
    /// <param name="vertical">Both observed control y values.</param>
    /// <param name="end">The observed endpoint x.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1D, 0.05000000074505806, 0.18400000035762787, 0.3176666796207428, -0.33400002121925354, 0.45100003480911255)]
    [Arguments(13D, 0.6500000357627869, 2.3919999599456787, 4.129666328430176, -4.341999530792236, 5.86299991607666)]
    [Arguments(17.25, 0.8624999523162842, 3.173999786376953, 5.47974967956543, -5.761499881744385, 7.779749870300293)]
    [Arguments(1000D, 50D, 184D, 317.66668701171875, -333.999969482421875, 451D)]
    [Arguments(16777217D, 838860.8125, 3087007.75, 5329562.5, -5603590.5, 7566525D)]
    public async Task PreservesNativeObservedCubicPoints(double size, double start, double first, double second, double vertical, double end)
    {
        var geometry = OpenTypeSimpleGlyphGeometry.Read(Create(), 0x02, size, Limits);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(new(start, 0));
        await Assert.That(figure.IsClosed).IsTrue();
        var controls = CubicPoints(figure);
        await Assert.That(controls.Count).IsEqualTo(0x03);
        await Assert.That(controls[0]).IsEqualTo(new(first, vertical));
        await Assert.That(controls[1]).IsEqualTo(new(second, vertical));
        await Assert.That(controls[0x02]).IsEqualTo(new(end, 0));
    }

    /// <summary>Checks native-observed design-midpoint order independently from scaled averaging.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormsImpliedPointBeforeNonbinaryScaling()
    {
        FontPoint[] points = [new(0x32, 0x11, false), new(0xFB, 0x1F5, false), new(0x1C3, 0x39, true)];
        var bytes = Create(curve: new(string.Empty, points, null));
        var geometry = OpenTypeSimpleGlyphGeometry.Read(bytes, 0x02, 1, Limits);
        var figure = PathGeometry.CreateFromGeometry(geometry).Figures[0];
        var controls = CubicPoints(figure);
        const double midpointHorizontal = 0.15050001442432403564453125;
        const double midpointVertical = -0.259000003337860107421875;
        await Assert.That(controls[0x02]).IsEqualTo(new(midpointHorizontal, midpointVertical));
    }

    /// <summary>Checks off-curve singleton omission and a shared origin across multiple curved contours.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UsesGlyphOriginAcrossCurvesAndOmittedSingletons()
    {
        FontPoint[] points =
        [
            new(-0x64, 0, false),
            new(0, 0, true), new(0x64, 0xC8, false), new(0xC8, 0, true),
            new(0x12C, 0, false), new(0x190, 0xC8, false),
        ];
        var bytes = Create(curve: new(string.Empty, points, [0, 0x03, 0x05]));
        var path = PathGeometry.CreateFromGeometry(OpenTypeSimpleGlyphGeometry.Read(bytes, 0x02, UnitsPerEm, Limits));
        await Assert.That(path.Figures.Count).IsEqualTo(0x02);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x96, 0));
        await Assert.That(CubicPoints(path.Figures[0]).Count).IsEqualTo(0x03);
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(0x1F4, -0x64));
        await Assert.That(CubicPoints(path.Figures[1]).Count).IsEqualTo(0x06);
    }

    /// <summary>Reads cubic coordinates without geometric approximation or implementation-specific batching.</summary>
    /// <param name="figure">The committed geometry figure.</param>
    /// <returns>The exact ordered cubic control/endpoint triples.</returns>
    private static List<Point> CubicPoints(PathFigure figure)
    {
        var points = new List<Point>();
        foreach (var segment in figure.Segments)
        {
            if (segment is BezierSegment cubic)
            {
                points.Add(cubic.Point1);
                points.Add(cubic.Point2);
                points.Add(cubic.Point3);
            }
            else if (segment is PolyBezierSegment cubics)
            {
                points.AddRange(cubics.Points);
            }
            else
            {
                throw new InvalidOperationException("The independent curve fixture unexpectedly contains a line.");
            }
        }

        return points;
    }
}
