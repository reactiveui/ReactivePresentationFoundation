// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Checks rectangle and ellipse layout without outline or corner scaling.</summary>
public sealed class LayoutShapeParityTests
{
    /// <summary>The allocated width.</summary>
    private const double Width = 40;

    /// <summary>The allocated height.</summary>
    private const double Height = 30;

    /// <summary>The outline thickness.</summary>
    private const double Thickness = 4;

    /// <summary>The centered outline radius.</summary>
    private const double Margin = Thickness / 2;

    /// <summary>The horizontal content extent.</summary>
    private const double ContentWidth = Width - Thickness;

    /// <summary>The vertical content extent.</summary>
    private const double ContentHeight = Height - Thickness;

    /// <summary>Each specialized shape constructs its bounds directly in layout coordinates.</summary>
    /// <param name="ellipse">Whether the element is an ellipse.</param>
    /// <param name="stretch">The mapping mode.</param>
    /// <param name="width">The expected content width.</param>
    /// <param name="height">The expected content height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, Stretch.Fill, ContentWidth, ContentHeight)]
    [Arguments(true, Stretch.Fill, ContentWidth, ContentHeight)]
    [Arguments(false, Stretch.Uniform, ContentHeight, ContentHeight)]
    [Arguments(true, Stretch.Uniform, ContentHeight, ContentHeight)]
    [Arguments(false, Stretch.UniformToFill, ContentWidth, ContentWidth)]
    [Arguments(true, Stretch.UniformToFill, ContentWidth, ContentWidth)]
    [Arguments(false, Stretch.None, 0D, 0D)]
    [Arguments(true, Stretch.None, 0D, 0D)]
    public async Task BoundsReserveOutlineWithoutGeometryScale(bool ellipse, Stretch stretch, double width, double height)
    {
        var shape = Create(ellipse);
        shape.Stretch = stretch;
        shape.Measure(new(Width, Height));
        shape.Arrange(new(0, 0, Width, Height));
        await Assert.That(shape.RenderedGeometry.Bounds).IsEqualTo(new(Margin, Margin, width, height));
        await Assert.That(shape.GeometryTransform.Value.IsIdentity).IsTrue();
    }

    /// <summary>Natural size is the outline diameter, independent of the last arranged bounds.</summary>
    /// <param name="ellipse">Whether the element is an ellipse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NaturalMeasureUsesOutline(bool ellipse)
    {
        var shape = Create(ellipse);
        shape.Measure(new(Width, Height));
        await Assert.That(shape.DesiredSize).IsEqualTo(new(Thickness, Thickness));
    }

    /// <summary>Cover measurement uses a finite square when one available axis is unbounded.</summary>
    /// <param name="ellipse">Whether the element is an ellipse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoverMeasureResolvesUnboundedAxis(bool ellipse)
    {
        var shape = Create(ellipse);
        shape.Stretch = Stretch.UniformToFill;
        shape.Measure(new(double.PositiveInfinity, Height));
        await Assert.That(shape.DesiredSize).IsEqualTo(new(Height, Height));
    }

    /// <summary>Rounded corners retain their declared radii after stretch arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedCornerRadiiRemainUnscaled()
    {
        var rectangle = new Rectangle { RadiusX = Thickness, RadiusY = Margin, Stretch = Stretch.Fill };
        rectangle.Measure(new(Width, Height));
        rectangle.Arrange(new(0, 0, Width, Height));
        var geometry = (RectangleGeometry)rectangle.RenderedGeometry;
        await Assert.That(geometry.RadiusX).IsEqualTo(Thickness);
        await Assert.That(geometry.RadiusY).IsEqualTo(Margin);
    }

    /// <summary>Creates one specialized layout shape with an outline.</summary>
    /// <param name="ellipse">Whether to create an ellipse.</param>
    /// <returns>The shape resource owner.</returns>
    private static Shape Create(bool ellipse)
    {
        Shape shape = ellipse ? new Ellipse() : new Rectangle();
        shape.Stroke = Brushes.Blue;
        shape.StrokeThickness = Thickness;
        return shape;
    }
}
