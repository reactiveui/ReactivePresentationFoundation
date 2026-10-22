// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies ellipse sizing, stroke-only measurement, arrangement and inscribed geometry.</summary>
public sealed class EllipseTests
{
    /// <summary>The explicit width of the probe ellipse.</summary>
    private const double Width = 80;

    /// <summary>The explicit height of the probe ellipse.</summary>
    private const double Height = 40;

    /// <summary>The divisor that converts a diameter to a radius.</summary>
    private const double RadiusDivisor = 2;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The small space that constrains an explicit ellipse.</summary>
    private const double ConstrainedSize = 30;

    /// <summary>The arranged height for the stretch probe.</summary>
    private const double ArrangedHeight = 100;

    /// <summary>The stroke thickness used by stroke-only probes.</summary>
    private const double StrokeOnlyThickness = 4;

    /// <summary>Ellipses are sealed shapes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsSealedShape()
    {
        await Assert.That(typeof(Ellipse).IsSealed).IsTrue();
        await Assert.That(new Ellipse() is Shape).IsTrue();
    }

    /// <summary>Explicit width and height are the desired size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSizeIsDesiredSize()
    {
        var ellipse = new Ellipse { Width = Width, Height = Height };
        ellipse.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(ellipse.DesiredSize).IsEqualTo(new(Width, Height));
    }

    /// <summary>Explicit size is constrained by the available space.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSizeIsClampedToAvailableSpace()
    {
        var ellipse = new Ellipse { Width = Width, Height = Height };
        ellipse.Measure(new(ConstrainedSize, ConstrainedSize));
        await Assert.That(ellipse.DesiredSize).IsEqualTo(new(ConstrainedSize, ConstrainedSize));
    }

    /// <summary>An ellipse without explicit size and without stroke measures as zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithoutSizeOrStrokeMeasuresAsZero()
    {
        var ellipse = new Ellipse();
        ellipse.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(ellipse.DesiredSize).IsEqualTo(new(0, 0));
    }

    /// <summary>An ellipse without explicit size but with a stroke measures as the stroke thickness.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StrokeWithoutExplicitSizeMeasuresAsStrokeThickness()
    {
        var ellipse = new Ellipse { Stroke = Brushes.Black, StrokeThickness = StrokeOnlyThickness };
        ellipse.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(ellipse.DesiredSize).IsEqualTo(new(StrokeOnlyThickness, StrokeOnlyThickness));
    }

    /// <summary>An ellipse without explicit size fills the arranged slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsetSizeFillsArrangedSlot()
    {
        var ellipse = new Ellipse { Fill = Brushes.Red, Stretch = Stretch.Fill };
        ellipse.Measure(new(AvailableSize, ArrangedHeight));
        ellipse.Arrange(new(0, 0, AvailableSize, ArrangedHeight));
        await Assert.That(ellipse.RenderSize).IsEqualTo(new(AvailableSize, ArrangedHeight));
    }

    /// <summary>The rendered geometry is an ellipse centred in the arranged bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RendersEllipseInscribedInArrangedBounds()
    {
        var brush = Brushes.Red;
        var ellipse = new Ellipse { Width = Width, Height = Height, Fill = brush };
        ellipse.Measure(new(AvailableSize, AvailableSize));
        ellipse.Arrange(new(0, 0, AvailableSize, AvailableSize));

        using var drawing = new DrawingRecorder();
        ellipse.RenderDrawing(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        var command = await RequireType<GeometryDrawCommand>(drawing.Commands[0]);
        await Assert.That(command.Brush).IsSameReferenceAs(brush);
        var geometry = await RequireType<EllipseGeometry>(command.Geometry);
        await Assert.That(geometry.Center).IsEqualTo(new(Width / RadiusDivisor, Height / RadiusDivisor));
        await Assert.That(geometry.RadiusX).IsEqualTo(Width / RadiusDivisor);
        await Assert.That(geometry.RadiusY).IsEqualTo(Height / RadiusDivisor);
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
