// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks state edge values and backend restoration after rejected content.</summary>
public sealed class DrawingStateScopeFailureTests
{
    /// <summary>The test rectangle and canvas extent.</summary>
    private const int Extent = 16;

    /// <summary>The opaque sample coordinate.</summary>
    private const int Interior = 4;

    /// <summary>An opacity exceeding the normalized range.</summary>
    private const double OverOpaque = 2;

    /// <summary>The fractional group opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Special opacity values use WPF's clamp in direct and queried drawing playback.</summary>
    /// <param name="opacity">The recorded opacity.</param>
    /// <param name="opaque">Whether clamping makes the content opaque.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, false)]
    [Arguments(double.NegativeInfinity, false)]
    [Arguments(double.PositiveInfinity, true)]
    [Arguments(-1, false)]
    [Arguments(OverOpaque, true)]
    public async Task SpecialOpacityValuesMatchDirectAndDrawingTrees(double opacity, bool opaque)
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacity(opacity);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        DrawingVisual replay = new();
        using (var context = replay.RenderOpen())
        {
            context.DrawDrawing(visual.Drawing);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        var direct = bitmap.GetPixel(Interior, Interior);
        canvas.Clear(SKColors.White);
        renderer.Render(replay, canvas);
        var queried = bitmap.GetPixel(Interior, Interior);
        await Assert.That(direct).IsEqualTo(opaque ? SKColors.Red : SKColors.White);
        await Assert.That(queried).IsEqualTo(direct);
    }

    /// <summary>A rejected resource inside open scopes cannot leak a layer or matrix to later playback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingContentRestoresCanvasStateAndLaterRendering()
    {
        GuidelineSet guidelines = new();
        guidelines.GuidelinesX.Add(0);
        DrawingGroup unsupported = new() { GuidelineSet = guidelines };
        unsupported.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(0, 0, Extent, Extent))));
        DrawingVisual failing = new();
        using (var context = failing.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Interior, 0));
            context.PushOpacity(HalfOpacity);
            context.DrawDrawing(unsupported);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        var saves = canvas.SaveCount;
        var matrix = canvas.TotalMatrix;
        SkiaVisualRenderer renderer = new();
        Exception? failure = null;
        try
        {
            renderer.Render(failing, canvas);
        }
        catch (NotSupportedException exception)
        {
            failure = exception;
        }

        var restored = canvas.SaveCount == saves && canvas.TotalMatrix.Equals(matrix);
        DrawingVisual next = new();
        using (var context = next.RenderOpen())
        {
            context.DrawRectangle(Brushes.Blue, null, new(0, 0, Extent, Extent));
        }

        canvas.Clear(SKColors.White);
        renderer.Render(next, canvas);
        var pixel = bitmap.GetPixel(Interior, Interior);
        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(pixel).IsEqualTo(SKColors.Blue);
    }
}
