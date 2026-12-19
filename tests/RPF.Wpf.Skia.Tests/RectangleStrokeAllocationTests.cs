// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Guards the allocation of redrawing stroked rectangles in steady-state frames.</summary>
[NotInParallel]
public sealed class RectangleStrokeAllocationTests
{
    /// <summary>The number of frames that warm the renderer up.</summary>
    private const int WarmUp = 50;

    /// <summary>The number of measured frames.</summary>
    private const int Frames = 500;

    /// <summary>The number of stroked rectangles of the scene.</summary>
    private const int Rectangles = 20;

    /// <summary>The size of each rectangle and of the surface.</summary>
    private const int Extent = 40;

    /// <summary>The thickness of the dashed stroke, and the length of its dashes and gaps.</summary>
    private const double Dash = 2;

    /// <summary>The inset of each rectangle from the previous one.</summary>
    private const int Inset = 2;

    /// <summary>
    /// The largest allocation per stroked rectangle and frame, in bytes. Every unwidened stroke allocated a rectangle geometry, about
    /// 1,400 bytes with its property storage, before the geometry was limited to widened strokes; the rest pays for the stroke paint.
    /// </summary>
    private const double BytesPerRectangleBound = 400;

    /// <summary>Redrawing an unchanged visual with plain stroked rectangles allocates no geometry per rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RedrawingPlainStrokedRectanglesAllocatesNoGeometry()
    {
        var pen = new Pen(Brushes.Black, 1);
        pen.Freeze();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            for (var index = 0; index < Rectangles; index++)
            {
                context.DrawRectangle(null, pen, new(index, index, Extent - (index * Inset), Extent - (index * Inset)));
            }
        }

        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        for (var index = 0; index < WarmUp; index++)
        {
            renderer.Render(visual, canvas);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Frames; index++)
        {
            renderer.Render(visual, canvas);
        }

        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Frames / Rectangles;
        await TestContext.Current!.OutputWriter.WriteLineAsync($"Stroked rectangles: {bytes:F1} bytes per rectangle and frame");
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerRectangleBound);
        await Assert.That(bitmap.GetPixel(0, Extent >> 1).Alpha).IsGreaterThan((byte)0);
    }

    /// <summary>A dashed stroke, which needs the widened geometry, still draws its dashes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADashedRectangleStrokeStillDrawsDashes()
    {
        var pen = new Pen(Brushes.Black, Dash) { DashStyle = new([Dash, Dash], 0) };
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(null, pen, new(1, 1, Extent - Inset, Extent - Inset));
        }

        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);

        var painted = 0;
        for (var x = 0; x < Extent; x++)
        {
            if (bitmap.GetPixel(x, 1).Alpha != 0)
            {
                painted++;
            }
        }

        await Assert.That(painted).IsGreaterThan(0);
        await Assert.That(painted).IsLessThan(Extent);
    }
}
