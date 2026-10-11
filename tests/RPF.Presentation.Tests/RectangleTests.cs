// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies rectangle sizing, stroke-only measurement, arrangement and rounded geometry.</summary>
public sealed class RectangleTests
{
    /// <summary>The explicit width of the probe rectangle.</summary>
    private const double Width = 100;

    /// <summary>The explicit height of the probe rectangle.</summary>
    private const double Height = 50;

    /// <summary>The constrained width used in measurement.</summary>
    private const double ConstrainedWidth = 60;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The arranged height for the stretch probe.</summary>
    private const double ArrangedHeight = 100;

    /// <summary>The stroke thickness used by stroke-only probes.</summary>
    private const double StrokeOnlyThickness = 4;

    /// <summary>The corner radius used by the rounded geometry probe.</summary>
    private const double CornerRadius = 10;

    /// <summary>Rectangles are sealed shapes with zero corner radii by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsSealedShapeWithZeroRadiiByDefault()
    {
        var rectangle = new Rectangle();
        await Assert.That(typeof(Rectangle).IsSealed).IsTrue();
        await Assert.That(rectangle is Shape).IsTrue();
        await Assert.That(rectangle.RadiusX).IsEqualTo(0);
        await Assert.That(rectangle.RadiusY).IsEqualTo(0);
    }

    /// <summary>Explicit width and height are the desired size when they fit the constraint.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSizeIsDesiredSize()
    {
        var rectangle = new Rectangle { Width = Width, Height = Height };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(rectangle.DesiredSize).IsEqualTo(new(Width, Height));
    }

    /// <summary>Desired width is reduced to the available width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DesiredWidthIsClampedToAvailableWidth()
    {
        var rectangle = new Rectangle { Width = Width, Height = Height };
        rectangle.Measure(new(ConstrainedWidth, AvailableSize));
        await Assert.That(rectangle.DesiredSize).IsEqualTo(new(ConstrainedWidth, Height));
    }

    /// <summary>An unset height measures as zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsetHeightMeasuresAsZero()
    {
        var rectangle = new Rectangle { Width = Width };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(rectangle.DesiredSize).IsEqualTo(new(Width, 0));
    }

    /// <summary>A rectangle without explicit size but with a stroke measures as the stroke thickness.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StrokeWithoutExplicitSizeMeasuresAsStrokeThickness()
    {
        var rectangle = new Rectangle { Stroke = Brushes.Black, StrokeThickness = StrokeOnlyThickness };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(rectangle.DesiredSize).IsEqualTo(new(StrokeOnlyThickness, StrokeOnlyThickness));
    }

    /// <summary>A fill without a stroke and without explicit size measures as zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FillWithoutExplicitSizeMeasuresAsZero()
    {
        var rectangle = new Rectangle { Fill = Brushes.Red };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(rectangle.DesiredSize).IsEqualTo(new(0, 0));
    }

    /// <summary>A rectangle without explicit size fills the arranged slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsetSizeFillsArrangedSlot()
    {
        var rectangle = new Rectangle { Fill = Brushes.Red, Stretch = Stretch.Fill };
        rectangle.Measure(new(AvailableSize, ArrangedHeight));
        rectangle.Arrange(new(0, 0, AvailableSize, ArrangedHeight));
        await Assert.That(rectangle.RenderSize).IsEqualTo(new(AvailableSize, ArrangedHeight));
    }

    /// <summary>An explicit size is kept after arrange.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSizeIsKeptAfterArrange()
    {
        var rectangle = new Rectangle { Width = Width, Height = Height };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        rectangle.Arrange(new(0, 0, AvailableSize, AvailableSize));
        await Assert.That(rectangle.RenderSize).IsEqualTo(new(Width, Height));
    }

    /// <summary>The rendered geometry is a rectangle over the arranged size, carrying the corner radii.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RendersRoundedRectangleGeometryOverArrangedSize()
    {
        var brush = Brushes.Red;
        var rectangle = new Rectangle { Width = Width, Height = Height, Fill = brush, RadiusX = CornerRadius, RadiusY = CornerRadius };
        rectangle.Measure(new(AvailableSize, AvailableSize));
        rectangle.Arrange(new(0, 0, AvailableSize, AvailableSize));

        using var drawing = new DrawingRecorder();
        rectangle.RenderDrawing(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        var command = await RequireType<GeometryDrawCommand>(drawing.Commands[0]);
        await Assert.That(command.Brush).IsSameReferenceAs(brush);
        await Assert.That(command.Pen).IsNull();
        var geometry = await RequireType<RectangleGeometry>(command.Geometry);
        await Assert.That(geometry.Rect).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(geometry.RadiusX).IsEqualTo(CornerRadius);
        await Assert.That(geometry.RadiusY).IsEqualTo(CornerRadius);
    }

    /// <summary>Casts a drawing or geometry value after asserting its runtime type.</summary>
    /// <typeparam name="T">The expected type.</typeparam>
    /// <param name="value">The value to cast.</param>
    /// <returns>The value cast to the requested type.</returns>
    private static async Task<T> RequireType<T>(object value)
    {
        await Assert.That(value).IsTypeOf<T>();
        return (T)value;
    }
}
