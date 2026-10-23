// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Verifies path data, natural sizing from geometry bounds and rendering of the supplied geometry.</summary>
public sealed class PathTests
{
    /// <summary>The centre x of the probe ellipse.</summary>
    private const double EllipseCentreX = 40;

    /// <summary>The centre y of the probe ellipse.</summary>
    private const double EllipseCentreY = 20;

    /// <summary>The horizontal radius of the probe ellipse.</summary>
    private const double EllipseRadiusX = 40;

    /// <summary>The vertical radius of the probe ellipse.</summary>
    private const double EllipseRadiusY = 20;

    /// <summary>The explicit width used with rectangle data.</summary>
    private const double ExplicitWidth = 60;

    /// <summary>The rectangle data width.</summary>
    private const double RectangleWidth = 100;

    /// <summary>The rectangle data height.</summary>
    private const double RectangleHeight = 50;

    /// <summary>The factor that converts a radius to a diameter.</summary>
    private const double RadiusToDiameter = 2;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The small space that constrains the ellipse data.</summary>
    private const double ConstrainedSize = 30;

    /// <summary>The stroke thickness used by the no-data probe.</summary>
    private const double StrokeThickness = 4;

    /// <summary>Paths are sealed shapes with no data by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsSealedShapeWithoutDataByDefault()
    {
        await Assert.That(typeof(Path).IsSealed).IsTrue();
        await Assert.That(new Path() is Shape).IsTrue();
        await Assert.That(new Path().Data).IsNull();
    }

    /// <summary>A path without data measures as zero, even with a stroke.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoDataMeasuresAsZero()
    {
        var path = new Path { Stroke = Brushes.Black, StrokeThickness = StrokeThickness };
        path.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(path.DesiredSize).IsEqualTo(new(0, 0));
    }

    /// <summary>The natural size of a path is the far corner of its geometry bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NaturalSizeComesFromGeometryBounds()
    {
        var path = new Path { Data = new EllipseGeometry(new(EllipseCentreX, EllipseCentreY), EllipseRadiusX, EllipseRadiusY) };
        path.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(path.DesiredSize).IsEqualTo(new(EllipseRadiusX * RadiusToDiameter, EllipseRadiusY * RadiusToDiameter));
    }

    /// <summary>An explicit width replaces the geometry width while the unset height keeps the geometry height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitWidthReplacesGeometryWidth()
    {
        var path = new Path { Data = new RectangleGeometry(new(0, 0, RectangleWidth, RectangleHeight)), Width = ExplicitWidth };
        path.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(path.DesiredSize).IsEqualTo(new(ExplicitWidth, RectangleHeight));
    }

    /// <summary>The desired size is clamped to the available space.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DesiredSizeIsClampedToAvailableSpace()
    {
        var path = new Path { Data = new EllipseGeometry(new(EllipseCentreX, EllipseCentreY), EllipseRadiusX, EllipseRadiusY) };
        path.Measure(new(ConstrainedSize, ConstrainedSize));
        await Assert.That(path.DesiredSize).IsEqualTo(new(ConstrainedSize, ConstrainedSize));
    }

    /// <summary>Rendering preserves the supplied path data and its geometry content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RendersSuppliedGeometry()
    {
        var data = new RectangleGeometry(new(0, 0, RectangleWidth, RectangleHeight));
        var brush = Brushes.Red;
        var path = new Path { Data = data, Fill = brush };
        path.Measure(new(AvailableSize, AvailableSize));
        path.Arrange(new(0, 0, AvailableSize, AvailableSize));

        using var drawing = new DrawingRecorder();
        path.RenderDrawing(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        var command = (GeometryDrawCommand)drawing.Commands[0];
        await Assert.That(command.Brush).IsSameReferenceAs(brush);
        await Assert.That(path.Data).IsSameReferenceAs(data);
        await Assert.That(command.Geometry.Bounds).IsEqualTo(data.Bounds);
        await Assert.That(command.Geometry.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(data.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
