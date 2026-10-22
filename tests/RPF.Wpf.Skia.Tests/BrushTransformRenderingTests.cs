// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that brush transforms alter shader coordinates rather than geometry.</summary>
public sealed class BrushTransformRenderingTests
{
    /// <summary>The raster surface width.</summary>
    private const int Width = 80;

    /// <summary>The raster surface height.</summary>
    private const int Height = 20;

    /// <summary>The nonzero origin used to exercise bounding-box projection.</summary>
    private const int Origin = 10;

    /// <summary>The painted width.</summary>
    private const int PaintedWidth = 60;

    /// <summary>The absolute translation corresponding to a relative quarter-width.</summary>
    private const int QuarterWidth = PaintedWidth / 4;

    /// <summary>The normalized translation.</summary>
    private const double RelativeOffset = 0.25;

    /// <summary>The center of the normalized rectangle.</summary>
    private const double Midpoint = 0.5;

    /// <summary>The center raster scanline.</summary>
    private const int CenterY = Height / 2;

    /// <summary>A normalized translation agrees with its absolute equivalent for offset bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeTranslationMatchesAbsoluteTranslation()
    {
        var relative = CreateBrush();
        relative.RelativeTransform = new TranslateTransform(RelativeOffset, 0);
        var absolute = CreateBrush();
        absolute.Transform = new TranslateTransform(QuarterWidth, 0);
        using var expected = Render(absolute);
        using var actual = Render(relative);
        for (var column = Origin; column < Origin + PaintedWidth; column++)
        {
            await Assert.That(actual.GetPixel(column, CenterY)).IsEqualTo(expected.GetPixel(column, CenterY));
        }
    }

    /// <summary>A relative reflection occurs before an absolute displacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeReflectionPrecedesAbsoluteTranslation()
    {
        var brush = CreateBrush();
        brush.RelativeTransform = new ScaleTransform(-1, 1, Midpoint, Midpoint);
        brush.Transform = new TranslateTransform(QuarterWidth, 0);
        using var actual = Render(brush);
        var left = actual.GetPixel(Origin + QuarterWidth, CenterY);
        var right = actual.GetPixel(Origin + PaintedWidth - 1, CenterY);
        await Assert.That(left.Blue).IsGreaterThan(left.Red);
        await Assert.That(right.Red).IsGreaterThan(right.Blue);
        await Assert.That(actual.GetPixel(0, CenterY).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Creates a red-to-blue gradient in normalized coordinates.</summary>
    /// <returns>The source brush.</returns>
    private static LinearGradientBrush CreateBrush() => new(Colors.Red, Colors.Blue, new Point(0, 0), new Point(1, 0));

    /// <summary>Renders the brush into an offset rectangle.</summary>
    /// <param name="brush">The paint resource.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(Brush brush)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(brush, null, new(Origin, 0, PaintedWidth, Height));
        }

        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
