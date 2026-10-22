// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks bounded failure and state recovery during alpha-mask playback.</summary>
public sealed class DrawingOpacityMaskFailureTests
{
    /// <summary>The test surface extent.</summary>
    private const int Extent = 16;

    /// <summary>The inner sample and transform offset.</summary>
    private const int Interior = 4;

    /// <summary>The unsupported nesting depth.</summary>
    private const int ExcessiveDepth = 130;

    /// <summary>Unsupported content and recursive brushes restore layers, matrices and recursion guards.</summary>
    /// <param name="recursive">Whether the mask references its own visual.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedMaskRestoresCanvasAndLaterRendering(bool recursive)
    {
        VisualBrush cycle = new();
        Brush mask = recursive ? cycle : Brushes.Black;
        var failing = Record(mask, !recursive);
        if (recursive)
        {
            cycle.Visual = failing;
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        var saves = canvas.SaveCount;
        var matrix = canvas.TotalMatrix;
        SkiaVisualRenderer renderer = new();
        var failure = Capture(() => renderer.Render(failing, canvas));
        var restored = canvas.SaveCount == saves && canvas.TotalMatrix.Equals(matrix);
        canvas.Clear(SKColors.White);
        renderer.Render(Record(Brushes.Black), canvas);
        var recovered = bitmap.GetPixel(Interior + Interior, Interior);
        await Assert.That(recursive ? failure is InvalidOperationException : failure is NotSupportedException).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(recovered).IsEqualTo(SKColors.Red);
    }

    /// <summary>Nested command masks fail at a bounded depth and unwind all layers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExcessiveMaskNestingIsBounded()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            for (var depth = 0; depth < ExcessiveDepth; depth++)
            {
                context.PushOpacityMask(Brushes.Black);
            }

            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        var saved = canvas.SaveCount;
        var failure = Capture(() => new SkiaVisualRenderer().Render(visual, canvas));
        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Vector mask cycles reject before recursive bounds evaluation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingMaskCycleRejectsBeforePublication()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(0, 0, Extent, Extent))));
        group.OpacityMask = new DrawingBrush(group);
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawDrawing(group);
        var failure = Capture(context.Close);
        await Assert.That(failure is InvalidOperationException).IsTrue();
    }

    /// <summary>Captures synchronous backend failures before asynchronous assertions.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The thrown exception.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records a transformed mask with automatic closing.</summary>
    /// <param name="mask">The mask brush.</param>
    /// <param name="unsupported">Whether to include content rejected by the backend.</param>
    /// <returns>The retained visual.</returns>
    private static DrawingVisual Record(Brush mask, bool unsupported = false)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.PushTransform(new TranslateTransform(Interior, 0));
        context.PushOpacityMask(mask);
        if (unsupported)
        {
            DrawingGroup group = new() { GuidelineSet = new([0], null) };
            context.DrawDrawing(group);
        }

        context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        return visual;
    }
}
