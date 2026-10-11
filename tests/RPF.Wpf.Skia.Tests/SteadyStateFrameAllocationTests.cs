// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Guards the allocation of steady-state frames, and the drawing of the paints, recorders and guideline plans frames reuse.</summary>
[NotInParallel]
public sealed class SteadyStateFrameAllocationTests
{
    /// <summary>The number of frames that warm the renderer up.</summary>
    private const int WarmUp = 50;

    /// <summary>The number of measured frames.</summary>
    private const int Frames = 200;

    /// <summary>The number of bordered boxes of the scene.</summary>
    private const int Boxes = 40;

    /// <summary>The size of a box.</summary>
    private const double BoxSize = 12;

    /// <summary>The size of the inner border of a box.</summary>
    private const double InnerSize = BoxSize / 2;

    /// <summary>The width and height of the surface.</summary>
    private const int Extent = 128;

    /// <summary>
    /// The largest allocation per box and frame, in bytes. Each box is two snapped borders. Before the renderer reused its paints, drawing
    /// recorders and guideline plans, a box allocated about 1,800 bytes per frame: a native paint per fill and stroke, a recorder and its command
    /// storage per visual, and the guideline lists of every snapped border.
    /// </summary>
    private const double BytesPerBoxBound = 16;

    /// <summary>The fractional guideline positions of the plan reuse test.</summary>
    private static readonly double[] ManyGuidelines = [0.3, 3.6, 7.2, 10.8, 14.4, 18.1, 21.7, 25.2];

    /// <summary>The horizontal guideline positions of the plan reuse test.</summary>
    private static readonly double[] HorizontalGuidelines = [0.4, 20.4];

    /// <summary>Two of the guideline positions, for the visual with few guidelines.</summary>
    private static readonly double[] FewGuidelines = [3.6, 10.8];

    /// <summary>Redrawing an unchanged tree of snapped, filled and stroked borders allocates nothing per box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RedrawingAnUnchangedTreeOfBordersAllocatesNothingPerBox()
    {
        var root = CreateScene();
        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        for (var index = 0; index < WarmUp; index++)
        {
            renderer.Render(root, canvas);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Frames; index++)
        {
            renderer.Render(root, canvas);
        }

        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Frames / Boxes;
        await TestContext.Current!.OutputWriter.WriteLineAsync($"Snapped borders: {bytes:F1} bytes per box and frame");

        // The first box has its lime border in its first pixel column and its red background inside.
        await Assert.That(bitmap.GetPixel(0, (int)InnerSize).Red).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(0, (int)InnerSize).Green).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel((int)InnerSize, (int)InnerSize).Red).IsEqualTo(byte.MaxValue);
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerBoxBound);
    }

    /// <summary>A reused paint that last stroked a rectangle fills the next one, and the next stroke uses its own pen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReusedPaintKeepsNoSettingsOfThePreviousDraw()
    {
        const int Half = Extent / 2;
        const int Quarter = Half / 2;
        const double Thick = 6;
        const double StrokedSide = Half - (2 * Thick);
        const double PixelCenter = 0.5;
        const int RoundedCorner = 3;
        const byte HalfCoverage = 128;
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(null, new(Brushes.Blue, Thick) { LineJoin = PenLineJoin.Round }, new(Thick, Thick, StrokedSide, StrokedSide));
            context.DrawRectangle(Brushes.Red, null, new(Half, 0, Half, Half));
            context.DrawRectangle(null, new(Brushes.Lime, 1), new(Half + PixelCenter, Half + PixelCenter, Half - 1, Half - 1));
        }

        using var reused = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(reused))
        {
            var renderer = new SkiaVisualRenderer();
            renderer.Render(visual, canvas);
            canvas.Clear(SKColors.Transparent);
            renderer.Render(visual, canvas);
        }

        // The interior of the filled rectangle is painted, the interior of the thin stroke is not, and the thick stroke's corner
        // is rounded, so the pixel a mitered corner would cover is mostly empty.
        await Assert.That(reused.GetPixel(Half + Quarter, Quarter)).IsEqualTo(SKColors.Red);
        await Assert.That(reused.GetPixel(Half + Quarter, Half + Quarter).Alpha).IsEqualTo((byte)0);
        await Assert.That(reused.GetPixel(Half + Quarter, Extent - 1).Green).IsEqualTo(byte.MaxValue);
        await Assert.That(reused.GetPixel(Quarter, (int)Thick)).IsEqualTo(SKColors.Blue);
        await Assert.That(reused.GetPixel(RoundedCorner, RoundedCorner).Alpha).IsLessThan(HalfCoverage);
    }

    /// <summary>A guideline plan reused after a visual with many guidelines snaps a visual with few exactly as a new renderer does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReusedGuidelinePlanKeepsNoCellsOfThePreviousVisual()
    {
        var many = CreateGuidedVisual(ManyGuidelines);
        var few = CreateGuidedVisual(FewGuidelines);
        using var reused = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(reused))
        {
            var renderer = new SkiaVisualRenderer();
            renderer.Render(many, canvas);
            canvas.Clear(SKColors.Transparent);
            renderer.Render(few, canvas);
        }

        using var fresh = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(fresh))
        {
            new SkiaVisualRenderer().Render(few, canvas);
        }

        using var stripped = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(stripped))
        {
            new SkiaVisualRenderer().Render(many, canvas);
        }

        await Assert.That(CountDifferentPixels(reused, fresh)).IsEqualTo(0);
        await Assert.That(CountDifferentPixels(reused, stripped)).IsGreaterThan(0);
    }

    /// <summary>A plan reused after a drawing that pushed many guidelines snaps a drawing that pushes few exactly as a new renderer does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReusedPlanOfPushedGuidelinesKeepsNoCellsOfThePreviousDrawing()
    {
        var many = CreatePushedGuidelineVisual(ManyGuidelines);
        var few = CreatePushedGuidelineVisual(FewGuidelines);
        using var reused = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(reused))
        {
            var renderer = new SkiaVisualRenderer();
            renderer.Render(many, canvas);
            canvas.Clear(SKColors.Transparent);
            renderer.Render(few, canvas);
        }

        using var fresh = new SKBitmap(Extent, Extent);
        using (var canvas = new SKCanvas(fresh))
        {
            new SkiaVisualRenderer().Render(few, canvas);
        }

        await Assert.That(CountDifferentPixels(reused, fresh)).IsEqualTo(0);
    }

    /// <summary>Creates the scene of the allocation test: a wrap panel of boxes, each a snapped border inside another.</summary>
    /// <returns>The laid out root.</returns>
    private static Controls.WrapPanel CreateScene()
    {
        var panel = new Controls.WrapPanel { Background = Brushes.Black, SnapsToDevicePixels = true };
        for (var index = 0; index < Boxes; index++)
        {
            var inner = new Controls.Border { Background = Brushes.Red, Width = InnerSize, Height = InnerSize, SnapsToDevicePixels = true };
            _ = panel.Children.Add(new Controls.Border
            {
                Width = BoxSize,
                Height = BoxSize,
                Background = Brushes.Red,
                BorderBrush = Brushes.Lime,
                BorderThickness = new(1),
                SnapsToDevicePixels = true,
                Child = inner,
            });
        }

        panel.Measure(new(Extent, Extent));
        panel.Arrange(new(0, 0, Extent, Extent));
        panel.UpdateLayout();
        return panel;
    }

    /// <summary>Creates a visual that draws stripes between vertical guidelines.</summary>
    /// <param name="guidelines">The vertical guideline positions.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateGuidedVisual(double[] guidelines)
    {
        const double StripeHeight = 20;
        const int StripeStride = 2;
        var visual = new DrawingVisual { XSnappingGuidelines = new(guidelines), YSnappingGuidelines = new(HorizontalGuidelines) };
        using var context = visual.RenderOpen();
        for (var index = 0; index < ManyGuidelines.Length - 1; index += StripeStride)
        {
            context.DrawRectangle(Brushes.Black, null, new(ManyGuidelines[index], HorizontalGuidelines[0], ManyGuidelines[index + 1] - ManyGuidelines[index], StripeHeight));
        }

        return visual;
    }

    /// <summary>Creates a visual whose drawing pushes vertical guidelines around stripes.</summary>
    /// <param name="guidelines">The vertical guideline positions.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreatePushedGuidelineVisual(double[] guidelines)
    {
        const double StripeHeight = 20;
        const int StripeStride = 2;
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.PushGuidelineSet(new(guidelines, HorizontalGuidelines));
        for (var index = 0; index < ManyGuidelines.Length - 1; index += StripeStride)
        {
            context.DrawRectangle(Brushes.Black, null, new(ManyGuidelines[index], HorizontalGuidelines[0], ManyGuidelines[index + 1] - ManyGuidelines[index], StripeHeight));
        }

        context.Pop();
        return visual;
    }

    /// <summary>Counts the pixels in which two bitmaps differ.</summary>
    /// <param name="first">The first bitmap.</param>
    /// <param name="second">The second bitmap.</param>
    /// <returns>The number of different pixels.</returns>
    private static int CountDifferentPixels(SKBitmap first, SKBitmap second)
    {
        var count = 0;
        for (var y = 0; y < first.Height; y++)
        {
            for (var x = 0; x < first.Width; x++)
            {
                if (first.GetPixel(x, y) != second.GetPixel(x, y))
                {
                    count++;
                }
            }
        }

        return count;
    }
}
