// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>SkiaVisualRendererTests verifies native rendering behavior.</summary>
public sealed class SkiaVisualRendererTests
{
    /// <summary>Defines BackgroundInteriorCoordinate.</summary>
    private const int BackgroundInteriorCoordinate = 5;

    /// <summary>Defines LargeFontSize.</summary>
    private const int LargeFontSize = 24;

    /// <summary>Defines SmallSurfaceSize.</summary>
    private const int SmallSurfaceSize = 8;

    /// <summary>Defines TextSurfaceWidth.</summary>
    private const int TextSurfaceWidth = 100;

    /// <summary>Defines TextSurfaceHeight.</summary>
    private const int TextSurfaceHeight = 50;

    /// <summary>Defines the upper channel limit for dark pixels.</summary>
    private const byte DarkPixelThreshold = 128;

    /// <summary>Defines the minimum count that demonstrates visible glyphs.</summary>
    private const int MinimumGlyphPixelCount = 10;

    /// <summary>Defines the rectangle fill red channel.</summary>
    private const byte FillRed = 24;

    /// <summary>Defines ChildMargin.</summary>
    private const int ChildMargin = 10;

    /// <summary>Defines FillGreen.</summary>
    private const int FillGreen = 32;

    /// <summary>Defines FillBlue.</summary>
    private const int FillBlue = 42;

    /// <summary>Defines RectangleSurfaceSize.</summary>
    private const int RectangleSurfaceSize = 40;

    /// <summary>Defines ChildSize.</summary>
    private const int ChildSize = 20;

    /// <summary>Defines RootSurfaceSize.</summary>
    private const int RootSurfaceSize = 60;

    /// <summary>Defines ChildInteriorCoordinate.</summary>
    private const int ChildInteriorCoordinate = 15;

    /// <summary>Verifies RenderTextProducesVisibleGlyphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderTextProducesVisibleGlyphs()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawText("RPF", Brushes.Black, LargeFontSize, new(SmallSurfaceSize, SmallSurfaceSize));
        }

        using var bitmap = new SKBitmap(TextSurfaceWidth, TextSurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        var darkPixels = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).Red < DarkPixelThreshold)
                {
                    darkPixels++;
                }
            }
        }

        await Assert.That(darkPixels).IsGreaterThan(MinimumGlyphPixelCount);
    }

    /// <summary>Verifies RenderRetainedRectangleUsesFillColor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderRetainedRectangleUsesFillColor()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(FillRed, FillGreen, FillBlue)), null, new(0, 0, RectangleSurfaceSize, RectangleSurfaceSize));
        }

        using var bitmap = new SKBitmap(RectangleSurfaceSize, RectangleSurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(ChildSize, ChildSize)).IsEqualTo(new(FillRed, FillGreen, FillBlue));
    }

    /// <summary>Verifies RenderChildBoundsOffsetsDrawing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderChildBoundsOffsetsDrawing()
    {
        var root = new System.Windows.Controls.Grid
        {
            Background = Brushes.Black
        };
        var child = new System.Windows.Controls.Border
        {
            Background = Brushes.Red,
            Width = ChildSize,
            Height = ChildSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new(ChildMargin)
        };
        _ = root.Children.Add(child);
        root.Measure(new(RootSurfaceSize, RootSurfaceSize));
        root.Arrange(new(0, 0, RootSurfaceSize, RootSurfaceSize));
        using var bitmap = new SKBitmap(RootSurfaceSize, RootSurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(root, canvas);
        await Assert.That(bitmap.GetPixel(ChildInteriorCoordinate, ChildInteriorCoordinate)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(BackgroundInteriorCoordinate, BackgroundInteriorCoordinate)).IsEqualTo(SKColors.Black);
    }

    /// <summary>Verifies HitTestChildBoundsReturnsChildAndRejectsOutside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTestChildBoundsReturnsChildAndRejectsOutside()
    {
        var root = new System.Windows.Controls.Grid();
        var child = new System.Windows.Controls.Button
        {
            Width = ChildSize,
            Height = ChildSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new(ChildMargin)
        };
        _ = root.Children.Add(child);
        root.Measure(new(RootSurfaceSize, RootSurfaceSize));
        root.Arrange(new(0, 0, RootSurfaceSize, RootSurfaceSize));

        // The hit is the deepest visual, a part of the template of the button, as in WPF.
        var hit = VisualHitTester.HitTest(root, new(ChildInteriorCoordinate, ChildInteriorCoordinate));
        object? owner = hit is FrameworkElement { TemplatedParent: { } templatedParent } ? templatedParent : hit;
        await Assert.That(owner).IsEqualTo(child);
        await Assert.That(VisualHitTester.HitTest(root, new(RootSurfaceSize, RootSurfaceSize))).IsNull();
    }
}
