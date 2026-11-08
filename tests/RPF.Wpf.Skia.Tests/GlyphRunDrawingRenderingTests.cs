// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks glyph resources fail explicitly until backend rendering is available.</summary>
public sealed class GlyphRunDrawingRenderingTests
{
    /// <summary>The output raster extent.</summary>
    private const int OutputSize = 16;

    /// <summary>Checks direct, image, and brush paths reject unsupported glyph content without painting.</summary>
    /// <param name="path">The retained resource path to exercise.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task RejectsGlyphResourcesAndPreservesCanvas(int path)
    {
        GlyphRunDrawing glyph = new();
        DrawingGroup group = new();
        group.Children.Add(glyph);
        DrawingVisual visual = new();
        Rect rectangle = new(0, 0, OutputSize, OutputSize);
        using (var context = visual.RenderOpen())
        {
            if (path == 0)
            {
                context.DrawDrawing(group);
            }
            else if (path == 1)
            {
                context.DrawImage(new DrawingImage(group), rectangle);
            }
            else
            {
                context.DrawRectangle(new DrawingBrush(group), null, rectangle);
            }
        }

        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).ThrowsExactly<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
    }
}
