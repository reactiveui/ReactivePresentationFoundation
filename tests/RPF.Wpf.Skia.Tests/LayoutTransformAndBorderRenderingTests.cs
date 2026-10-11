// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that the renderer and the hit tester honor layout transforms and borders with corner radii that differ per corner.</summary>
public sealed class LayoutTransformAndBorderRenderingTests
{
    /// <summary>The distance of a probe pixel from the edge.</summary>
    private const int Inset = 2;

    /// <summary>The distance outside the transformed element.</summary>
    private const int Gap = 3;

    /// <summary>The divisor that gives the center.</summary>
    private const int Half = 2;

    /// <summary>The size of the surface.</summary>
    private const int SurfaceExtent = 120;

    /// <summary>The width of the bordered element.</summary>
    private const double BorderWidth = 100;

    /// <summary>The height of the bordered element.</summary>
    private const double BorderHeight = 60;

    /// <summary>The border thickness.</summary>
    private const double Thickness = 4;

    /// <summary>The radius of the rounded corner.</summary>
    private const double Radius = 30;

    /// <summary>The width of the transformed element.</summary>
    private const double ContentWidth = 20;

    /// <summary>The height of the transformed element.</summary>
    private const double ContentHeight = 10;

    /// <summary>The horizontal scale of the layout transform.</summary>
    private const double ScaleX = 2;

    /// <summary>The vertical scale of the layout transform.</summary>
    private const double ScaleY = 3;

    /// <summary>The offset of the transformed element in its canvas.</summary>
    private const double Offset = 10;

    /// <summary>The single-pixel border thickness.</summary>
    private const double UnitThickness = 1;

    /// <summary>A square border paints its full stroke inside the arranged bounds, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformBorderPaintsInsideItsBounds()
    {
        var border = new Controls.Border
        {
            Width = ContentWidth,
            Height = ContentHeight,
            BorderThickness = new(UnitThickness),
            BorderBrush = Brushes.Black,
            Background = Brushes.Red,
            SnapsToDevicePixels = true,
        };
        var canvas = new Controls.Canvas { Width = SurfaceExtent, Height = SurfaceExtent };
        Controls.Canvas.SetLeft(border, Offset);
        Controls.Canvas.SetTop(border, Offset);
        _ = canvas.Children.Add(border);
        canvas.Measure(new(SurfaceExtent, SurfaceExtent));
        canvas.Arrange(new(0, 0, SurfaceExtent, SurfaceExtent));
        using var bitmap = Render(canvas);
        const int Edge = (int)Offset;
        const int Middle = Edge + ((int)ContentHeight / Half);

        await Assert.That(bitmap.GetPixel(Edge - 1, Middle)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(Edge, Middle)).IsEqualTo(SKColors.Black);
        await Assert.That(bitmap.GetPixel(Edge + 1, Middle)).IsEqualTo(SKColors.Red);
    }

    /// <summary>A border with one rounded corner draws a square ring in the other corners and nothing outside the arc.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BorderWithOneRoundedCornerDrawsRingAndBackground()
    {
        var border = new Controls.Border
        {
            Width = BorderWidth,
            Height = BorderHeight,
            CornerRadius = new(Radius, 0, 0, 0),
            BorderThickness = new(Thickness),
            BorderBrush = Brushes.Black,
            Background = Brushes.Red,
        };
        border.Measure(new(BorderWidth, BorderHeight));
        border.Arrange(new(0, 0, BorderWidth, BorderHeight));
        using var bitmap = Render(border);

        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel((int)BorderWidth - Inset, Inset)).IsEqualTo(SKColors.Black);
        await Assert.That(bitmap.GetPixel(Inset, (int)BorderHeight / Half)).IsEqualTo(SKColors.Black);
        await Assert.That(bitmap.GetPixel((int)BorderWidth / Half, (int)BorderHeight / Half)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel((int)BorderWidth - Inset, (int)BorderHeight - Inset)).IsEqualTo(SKColors.Black);
    }

    /// <summary>A layout transformed element is drawn and hit tested at its transformed bounding box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutTransformScalesTheDrawingAndTheHitTestArea()
    {
        var child = new Controls.Border { Width = ContentWidth, Height = ContentHeight, Background = Brushes.Red, LayoutTransform = new ScaleTransform(ScaleX, ScaleY) };
        var canvas = new Controls.Canvas { Width = SurfaceExtent, Height = SurfaceExtent };
        Controls.Canvas.SetLeft(child, Offset);
        Controls.Canvas.SetTop(child, Offset);
        _ = canvas.Children.Add(child);
        canvas.Measure(new(SurfaceExtent, SurfaceExtent));
        canvas.Arrange(new(0, 0, SurfaceExtent, SurfaceExtent));
        using var bitmap = Render(canvas);
        var insideX = (int)(Offset + (ContentWidth * ScaleX) - 1);
        var insideY = (int)(Offset + (ContentHeight * ScaleY) - 1);

        await Assert.That(bitmap.GetPixel(insideX, insideY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(insideX + Gap, insideY)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(canvas, new(insideX, insideY))).IsSameReferenceAs(child);
        await Assert.That(VisualHitTester.HitTest(canvas, new(insideX + Gap, insideY))).IsNotSameReferenceAs(child);
    }

    /// <summary>Renders a visual into a white surface.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The bitmap.</returns>
    private static SKBitmap Render(Visual visual)
    {
        var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
