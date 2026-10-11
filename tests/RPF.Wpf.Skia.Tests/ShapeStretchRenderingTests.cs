// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Path = System.Windows.Shapes.Path;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that shape layout matrices reach portable raster output.</summary>
public sealed class ShapeStretchRenderingTests
{
    /// <summary>The raster width.</summary>
    private const int Width = 40;

    /// <summary>The raster height.</summary>
    private const int Height = 30;

    /// <summary>The source geometry width.</summary>
    private const double SourceWidth = 20;

    /// <summary>The source geometry height.</summary>
    private const double SourceHeight = 10;

    /// <summary>The outline thickness reserved by shape layout.</summary>
    private const double Thickness = 4;

    /// <summary>The center raster column.</summary>
    private const int CenterX = Width / 2;

    /// <summary>The center raster scanline.</summary>
    private const int CenterY = Height / 2;

    /// <summary>The pixel inside the full reserved outline but outside the old half-outline.</summary>
    private const int StrokeSample = 3;

    /// <summary>Offset source geometry fills the allocated box while the stroke keeps its thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FillMapsNegativeSourceCoordinatesToRaster()
    {
        var path = new Path
        {
            Data = new RectangleGeometry(new(-SourceWidth, -SourceHeight, SourceWidth, SourceHeight)),
            Stretch = Stretch.Fill,
            Fill = Brushes.Red,
            Stroke = Brushes.Blue,
            StrokeThickness = Thickness,
        };
        path.Measure(new(Width, Height));
        path.Arrange(new(0, 0, Width, Height));
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(path, canvas);
        await Assert.That(bitmap.GetPixel(CenterX, CenterY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(1, CenterY)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Specialized shapes reserve the complete outline inside their allocated box.</summary>
    /// <param name="ellipse">Whether the element is an ellipse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LayoutShapeKeepsOutlineInsideSlot(bool ellipse)
    {
        System.Windows.Shapes.Shape shape = ellipse ? new System.Windows.Shapes.Ellipse() : new System.Windows.Shapes.Rectangle();
        shape.Stroke = Brushes.Blue;
        shape.StrokeThickness = Thickness;
        shape.Fill = Brushes.Red;
        shape.Measure(new(Width, Height));
        shape.Arrange(new(0, 0, Width, Height));
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(shape, canvas);
        await Assert.That(bitmap.GetPixel(StrokeSample, CenterY)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(CenterX, CenterY)).IsEqualTo(SKColors.Red);
    }
}
