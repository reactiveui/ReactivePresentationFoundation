// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks direct retained drawing resources paint in local coordinates.</summary>
public sealed class DrawDrawingRenderingTests
{
    /// <summary>The output raster extent.</summary>
    private const int OutputSize = 32;

    /// <summary>The retained square extent and exterior sample.</summary>
    private const int ContentSize = 12;

    /// <summary>The local clip width and interior sample.</summary>
    private const int Interior = 6;

    /// <summary>The group translation.</summary>
    private const int Shift = 4;

    /// <summary>Checks nested group clipping and transforms retain live brush identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaintsLiveGroupAtItsOwnCoordinates()
    {
        GeometryDrawing leaf = new(Brushes.Red, null, new RectangleGeometry(new(0, 0, ContentSize, ContentSize)));
        DrawingGroup group = new()
        {
            Transform = new TranslateTransform(Shift, Shift),
            ClipGeometry = new RectangleGeometry(new(0, 0, Interior, ContentSize)),
        };
        group.Children.Add(leaf);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(group);
        }

        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ContentSize, Interior)).IsEqualTo(SKColors.White);
        leaf.Brush = Brushes.Blue;
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Checks unsupported settings fail without leaking canvas save state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedCompositionAndRestoresCanvas()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(new DrawingGroup { GuidelineSet = new([0], null) });
        }

        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }
}
