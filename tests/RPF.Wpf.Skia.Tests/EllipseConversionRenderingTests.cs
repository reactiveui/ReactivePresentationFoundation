// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks converted ellipse curves against independent native cubic drawing and clipping.</summary>
public sealed class EllipseConversionRenderingTests
{
    /// <summary>The bitmap extent.</summary>
    private const int Extent = 64;

    /// <summary>The local center coordinate.</summary>
    private const double Center = 24;

    /// <summary>The horizontal radius.</summary>
    private const double RadiusX = 16;

    /// <summary>The vertical radius.</summary>
    private const double RadiusY = 8;

    /// <summary>The horizontal translation.</summary>
    private const double OffsetX = 5;

    /// <summary>The vertical translation.</summary>
    private const double OffsetY = 7;

    /// <summary>The WPF quarter-ellipse cubic control factor.</summary>
    private const double ControlFactor = 0.5522847498307933984;

    /// <summary>Converted filled curves and clip regions match a separately built native path.</summary>
    /// <param name="clip">Whether to use the converted ellipse as a clip.</param>
    /// <returns>The complete bitmap comparison.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertedEllipseMatchesNativeCubics(bool clip)
    {
        using SKBitmap actual = RenderRetained(clip);
        using SKBitmap expected = RenderNative(clip);
        int differences = 0;
        for (int y = 0; y < Extent; y++)
        {
            for (int x = 0; x < Extent; x++)
            {
                if (actual.GetPixel(x, y) != expected.GetPixel(x, y))
                {
                    differences++;
                }
            }
        }

        await Assert.That(differences).IsEqualTo(0);
    }

    /// <summary>Renders the application conversion through retained geometry playback.</summary>
    /// <param name="clip">Whether to clip rather than fill the path.</param>
    /// <returns>The retained bitmap.</returns>
    private static SKBitmap RenderRetained(bool clip)
    {
        EllipseGeometry ellipse = new(new(Center, Center), RadiusX, RadiusY, new TranslateTransform(OffsetX, OffsetY));
        PathGeometry converted = PathGeometry.CreateFromGeometry(ellipse);
        DrawingVisual visual = new();
        using (DrawingContext context = visual.RenderOpen())
        {
            if (clip)
            {
                context.PushClip(converted);
                context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
                context.Pop();
            }
            else
            {
                context.DrawGeometry(Brushes.Red, null, converted);
            }
        }

        SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Builds independent cubic verbs directly in transformed native coordinates.</summary>
    /// <param name="clip">Whether to clip rather than fill the path.</param>
    /// <returns>The reference bitmap.</returns>
    private static SKBitmap RenderNative(bool clip)
    {
        const double horizontalControl = RadiusX * ControlFactor;
        const double verticalControl = RadiusY * ControlFactor;
        const double x = Center + OffsetX;
        const double y = Center + OffsetY;
        using SKPathBuilder builder = new();
        builder.MoveTo((float)(x + RadiusX), (float)y);
        builder.CubicTo((float)(x + RadiusX), (float)(y + verticalControl), (float)(x + horizontalControl), (float)(y + RadiusY), (float)x, (float)(y + RadiusY));
        builder.CubicTo((float)(x - horizontalControl), (float)(y + RadiusY), (float)(x - RadiusX), (float)(y + verticalControl), (float)(x - RadiusX), (float)y);
        builder.CubicTo((float)(x - RadiusX), (float)(y - verticalControl), (float)(x - horizontalControl), (float)(y - RadiusY), (float)x, (float)(y - RadiusY));
        builder.CubicTo((float)(x + horizontalControl), (float)(y - RadiusY), (float)(x + RadiusX), (float)(y - verticalControl), (float)(x + RadiusX), (float)y);
        builder.Close();
        using SKPath path = builder.Detach();
        SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        using SKPaint paint = new() { Color = SKColors.Red, IsAntialias = true };
        if (clip)
        {
            canvas.ClipPath(path, antialias: true);
            canvas.DrawRect(new(0, 0, Extent, Extent), paint);
        }
        else
        {
            canvas.DrawPath(path, paint);
        }

        return bitmap;
    }
}
