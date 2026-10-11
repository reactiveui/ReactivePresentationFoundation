// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the shape base defaults, measurement and arrangement rules.</summary>
public sealed class ShapeTests
{
    /// <summary>The natural width of the probe geometry.</summary>
    private const double NaturalWidth = 100;

    /// <summary>The natural height of the probe geometry.</summary>
    private const double NaturalHeight = 50;

    /// <summary>The constrained width used in measurement.</summary>
    private const double ConstrainedWidth = 60;

    /// <summary>The stroke thickness used by stroke-only probes.</summary>
    private const double StrokeOnlyThickness = 4;

    /// <summary>Converts centered stroke diameter to the positive-axis extent.</summary>
    private const double CenterDivisor = 2;

    /// <summary>The explicit width used in arrangement.</summary>
    private const double ExplicitWidth = 80;

    /// <summary>The arranged size offered to the probe.</summary>
    private const double ArrangedSize = 200;

    /// <summary>The arranged height offered to the probe.</summary>
    private const double ArrangedHeight = 120;

    /// <summary>The stroke miter limit expected from the WPF default.</summary>
    private const double DefaultMiterLimit = 10;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>Shapes are abstract elements with the WPF dependency property defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AreAbstractWithWpfDefaults()
    {
        await Assert.That(typeof(Shape).IsAbstract).IsTrue();
        var shape = new ProbeShape(new RectangleGeometry(new(0, 0, NaturalWidth, NaturalHeight)));
        await Assert.That(shape is FrameworkElement).IsTrue();
        await Assert.That(shape.StrokeThickness).IsEqualTo(1);
        await Assert.That(shape.Stretch).IsEqualTo(Stretch.None);
        await Assert.That(shape.Fill).IsNull();
        await Assert.That(shape.Stroke).IsNull();
        await Assert.That(shape.StrokeDashCap).IsEqualTo(PenLineCap.Flat);
        await Assert.That(shape.StrokeLineJoin).IsEqualTo(PenLineJoin.Miter);
        await Assert.That(shape.StrokeMiterLimit).IsEqualTo(DefaultMiterLimit);
    }

    /// <summary>The desired size is the natural size reduced to the available space in each dimension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasureClampsNaturalSizeToConstraint()
    {
        var shape = new ProbeShape(new RectangleGeometry(new(0, 0, NaturalWidth, NaturalHeight)));
        shape.Measure(new(ConstrainedWidth, AvailableSize));
        await Assert.That(shape.DesiredSize).IsEqualTo(new(ConstrainedWidth, NaturalHeight));
    }

    /// <summary>A zero-size outline measures the nonnegative right and bottom of its centered ink bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StrokeOnlyZeroGeometryMeasuresItsInkExtents()
    {
        var shape = new ProbeShape(new RectangleGeometry(new(0, 0, 0, 0)))
        {
            Stroke = Brushes.Black,
            StrokeThickness = StrokeOnlyThickness,
        };
        shape.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(shape.DesiredSize).IsEqualTo(new(StrokeOnlyThickness / CenterDivisor, StrokeOnlyThickness / CenterDivisor));
    }

    /// <summary>An explicit width is kept while an unset height takes the arranged height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrangeKeepsExplicitWidthAndFillsUnsetHeight()
    {
        var shape = new ProbeShape(new RectangleGeometry(new(0, 0, NaturalWidth, NaturalHeight))) { Width = ExplicitWidth };
        shape.Measure(new(AvailableSize, AvailableSize));
        shape.Arrange(new(0, 0, ArrangedSize, ArrangedHeight));
        await Assert.That(shape.RenderSize).IsEqualTo(new(ExplicitWidth, ArrangedHeight));
    }

    /// <summary>The rendered geometry is an independent copy of the defining geometry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RenderedGeometryCopiesDefiningGeometry()
    {
        var geometry = new RectangleGeometry(new(0, 0, NaturalWidth, NaturalHeight));
        var shape = new ProbeShape(geometry);
        await Assert.That(shape.RenderedGeometry).IsNotSameReferenceAs(geometry);
        await Assert.That(shape.RenderedGeometry.Bounds).IsEqualTo(geometry.Bounds);
    }

    /// <summary>A minimal shape that exposes a fixed defining geometry.</summary>
    /// <param name="geometry">The geometry the probe defines.</param>
    private sealed class ProbeShape(Geometry geometry) : Shape
    {
        /// <summary>Gets the geometry supplied to the probe.</summary>
        protected override Geometry DefiningGeometry => geometry;
    }
}
