// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Checks geometry mapping and unscaled ink measurement.</summary>
public sealed class ShapeStretchParityTests
{
    /// <summary>The source geometry width.</summary>
    private const double GeometryWidth = 20;

    /// <summary>The source geometry height.</summary>
    private const double GeometryHeight = 10;

    /// <summary>The source horizontal offset.</summary>
    private const double OriginX = 10;

    /// <summary>The source vertical offset.</summary>
    private const double OriginY = 20;

    /// <summary>The stroke reserved around the stretched geometry.</summary>
    private const double Thickness = 4;

    /// <summary>The centered stroke radius.</summary>
    private const double Margin = Thickness / 2;

    /// <summary>The available layout width.</summary>
    private const double Width = 104;

    /// <summary>The available layout height.</summary>
    private const double Height = 54;

    /// <summary>The uniform scale fitting the narrower axis.</summary>
    private const double FitScale = (Width - Thickness) / GeometryWidth;

    /// <summary>The uniform scale covering the taller square axis.</summary>
    private const double CoverScale = (Width - Thickness) / GeometryHeight;

    /// <summary>Fill reserves stroke around offset geometry instead of scaling its stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FillMapsOffsetBoundsAndReservesStroke()
    {
        var path = Create(Stretch.Fill);
        Layout(path, new(Width, Height));
        await Assert.That(path.RenderedGeometry.Bounds).IsEqualTo(new(Margin, Margin, Width - Thickness, Height - Thickness));
        await Assert.That(path.GeometryTransform.Value.M11).IsEqualTo(FitScale);
        await Assert.That(path.GeometryTransform.Value.M22).IsEqualTo(FitScale);
        await Assert.That(path.StrokeThickness).IsEqualTo(Thickness);
    }

    /// <summary>Uniform and UniformToFill choose the appropriate shared scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformModesRespectAspectRatio()
    {
        var fit = Create(Stretch.Uniform);
        var cover = Create(Stretch.UniformToFill);
        Layout(fit, new(Width, Width));
        Layout(cover, new(Width, Width));
        await Assert.That(fit.GeometryTransform.Value.M11).IsEqualTo(FitScale);
        await Assert.That(fit.GeometryTransform.Value.M22).IsEqualTo(FitScale);
        await Assert.That(cover.GeometryTransform.Value.M11).IsEqualTo(CoverScale);
        await Assert.That(cover.GeometryTransform.Value.M22).IsEqualTo(CoverScale);
    }

    /// <summary>None preserves negative coordinates and measures only positive-axis ink extents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonePreservesNaturalCoordinates()
    {
        var bounds = new Rect(-OriginX, -GeometryHeight, GeometryWidth, GeometryWidth);
        var path = new Path { Data = new RectangleGeometry(bounds) };
        Layout(path, new(Width, Height));
        await Assert.That(path.DesiredSize).IsEqualTo(new(GeometryWidth - OriginX, GeometryWidth - GeometryHeight));
        await Assert.That(path.RenderedGeometry.Bounds).IsEqualTo(bounds);
        await Assert.That(path.GeometryTransform.Value.IsIdentity).IsTrue();
    }

    /// <summary>A zero-width line keeps its thickness while its nonzero axis stretches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThinGeometryStretchesWithoutDividingByZero()
    {
        var line = new Line
        {
            X1 = OriginX,
            X2 = OriginX,
            Y1 = OriginY,
            Y2 = OriginY + GeometryWidth,
            Stroke = Brushes.Black,
            StrokeThickness = Thickness,
            Stretch = Stretch.Uniform,
        };
        Layout(line, new(Width, Height));
        await Assert.That(line.RenderedGeometry.Bounds).IsEqualTo(new(Margin, Margin, 0, Height - Thickness));
        await Assert.That(line.GeometryTransform.Value.M11).IsEqualTo(1);
    }

    /// <summary>Source transforms precede stretching and rendered copies do not alias the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceTransformComposesBeforeStretch()
    {
        var source = new RectangleGeometry(new(0, 0, GeometryWidth, GeometryHeight)) { Transform = new TranslateTransform(OriginX, OriginY) };
        var path = new Path { Data = source, Stretch = Stretch.Fill, Stroke = Brushes.Black, StrokeThickness = Thickness };
        Layout(path, new(Width, Height));
        var rendered = path.RenderedGeometry;
        await Assert.That(rendered.Bounds).IsEqualTo(new(Margin, Margin, Width - Thickness, Height - Thickness));
        rendered.Transform = null;
        await Assert.That(source.Bounds).IsEqualTo(new(OriginX, OriginY, GeometryWidth, GeometryHeight));
    }

    /// <summary>Shape metadata retains canonical localization, stretch defaults and radius converters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShapeMetadataMatchesCanonicalDefaults()
    {
        await Assert.That(new Rectangle().Stretch).IsEqualTo(Stretch.Fill);
        await Assert.That(new Ellipse().Stretch).IsEqualTo(Stretch.Fill);
        var converter = typeof(Rectangle).GetProperty(nameof(Rectangle.RadiusX))!.GetCustomAttribute<TypeConverterAttribute>();
        await Assert.That(converter!.ConverterTypeName).IsEqualTo(typeof(LengthConverter).AssemblyQualifiedName);
        await Assert.That(typeof(Shape).GetCustomAttribute<LocalizabilityAttribute>()).IsNotNull();
    }

    /// <summary>Creates a shape with nonzero source origin and an outline.</summary>
    /// <param name="stretch">The requested mapping mode.</param>
    /// <returns>The configured path.</returns>
    private static Path Create(Stretch stretch) => new()
    {
        Data = new RectangleGeometry(new(OriginX, OriginY, GeometryWidth, GeometryHeight)),
        Stretch = stretch,
        Stroke = Brushes.Black,
        StrokeThickness = Thickness,
    };

    /// <summary>Measures and arranges a shape in the same content slot.</summary>
    /// <param name="shape">The layout element.</param>
    /// <param name="size">The available size.</param>
    private static void Layout(Shape shape, Size size)
    {
        shape.Measure(size);
        shape.Arrange(new(0, 0, size.Width, size.Height));
    }
}
