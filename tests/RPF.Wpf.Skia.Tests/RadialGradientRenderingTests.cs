// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks radial gradient ellipses, focal origins, and brush transforms.</summary>
public sealed class RadialGradientRenderingTests
{
    /// <summary>The square surface dimension.</summary>
    private const int Size = 80;

    /// <summary>The center of the surface.</summary>
    private const int Center = Size / 2;

    /// <summary>The horizontal radius of the test ellipse.</summary>
    private const int RadiusX = 30;

    /// <summary>The vertical radius of the test ellipse.</summary>
    private const int RadiusY = 15;

    /// <summary>The maximum channel error between equal radial distances.</summary>
    private const int Tolerance = 5;

    /// <summary>The displacement of a focal origin from the center.</summary>
    private const int FocalOffset = 10;

    /// <summary>The minimum channel separation used to distinguish the focal origin.</summary>
    private const int FocalSeparation = 40;

    /// <summary>The opacity used by the alpha check.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The rounded byte alpha at half opacity.</summary>
    private const int HalfAlpha = 128;

    /// <summary>Different ellipse radii produce the same color at equal normalized distances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseUsesIndependentRadii()
    {
        using var bitmap = Render(CreateBrush());
        var center = bitmap.GetPixel(Center, Center);
        var horizontal = bitmap.GetPixel(Center + RadiusX, Center);
        var vertical = bitmap.GetPixel(Center, Center + RadiusY);
        await Assert.That(center.Red).IsGreaterThan(center.Blue);
        await Assert.That(horizontal.Blue).IsGreaterThan(horizontal.Red);
        await Assert.That(vertical.Blue).IsGreaterThan(vertical.Red);
        await Assert.That(Math.Abs(horizontal.Blue - vertical.Blue)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>An offset focal origin locates the first stop independently of the ellipse center.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocalOriginMovesFirstStop()
    {
        var brush = CreateBrush();
        brush.GradientOrigin = new(Center - FocalOffset, Center);
        using var bitmap = Render(brush);
        var focal = bitmap.GetPixel(Center - FocalOffset, Center);
        var opposite = bitmap.GetPixel(Center + FocalOffset, Center);
        await Assert.That(focal.Red - opposite.Red).IsGreaterThan(FocalSeparation);
    }

    /// <summary>Absolute transforms and opacity also apply to radial shaders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformAndOpacityAffectRadialPaint()
    {
        var brush = CreateBrush();
        brush.Transform = new TranslateTransform(FocalOffset, 0);
        brush.Opacity = HalfOpacity;
        using var bitmap = Render(brush);
        var translatedCenter = bitmap.GetPixel(Center + FocalOffset, Center);
        var oldCenter = bitmap.GetPixel(Center, Center);
        await Assert.That(translatedCenter.Red).IsGreaterThan(oldCenter.Red);
        await Assert.That((int)translatedCenter.Alpha).IsEqualTo(HalfAlpha);
    }

    /// <summary>Creates an absolute red-to-blue ellipse.</summary>
    /// <returns>The source resource.</returns>
    private static RadialGradientBrush CreateBrush() => new(Colors.Red, Colors.Blue)
    {
        Center = new(Center, Center),
        GradientOrigin = new(Center, Center),
        RadiusX = RadiusX,
        RadiusY = RadiusY,
        MappingMode = BrushMappingMode.Absolute,
    };

    /// <summary>Renders the resource into a square retained rectangle.</summary>
    /// <param name="brush">The source paint.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(Brush brush)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(brush, null, new(0, 0, Size, Size));
        }

        var bitmap = new SKBitmap(Size, Size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
