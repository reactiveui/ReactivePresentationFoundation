// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the visual targets of brushes inside a drawing are validated before any sibling of the drawing is painted.</summary>
public sealed class MaskBrushPrevalidationTests
{
    /// <summary>The edge of the output and of the squares.</summary>
    private const int Size = 16;

    /// <summary>A drawing whose opacity mask shows a visual that contains itself fails the render without painting the sibling drawn before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveMaskVisualFailsBeforeTheSiblingPaints()
    {
        var group = CreateGroup(new VisualBrush(CreateCycle()), true);

        await AssertRenderFailsWithoutPainting(group);
    }

    /// <summary>A bitmap cache brush target that fails validation also leaves the sibling unpainted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveBitmapCacheTargetFailsBeforeTheSiblingPaints()
    {
        var group = CreateGroup(new BitmapCacheBrush(CreateCycle()), false);

        await AssertRenderFailsWithoutPainting(group);
    }

    /// <summary>A valid mask target paints the masked content over the sibling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidMaskVisualPaintsTheMaskedContent()
    {
        DrawingVisual target = new();
        using (var context = target.RenderOpen())
        {
            context.DrawRectangle(Brushes.Black, null, new(0, 0, Size, Size));
        }

        var group = CreateGroup(new VisualBrush(target), true);
        using var bitmap = Render(group);
        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Creates a visual whose rectangle is painted with a visual brush of the visual itself.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateCycle()
    {
        VisualBrush recursive = new();
        DrawingVisual cycle = new();
        using (var context = cycle.RenderOpen())
        {
            context.DrawRectangle(recursive, null, new(0, 0, Size, Size));
        }

        recursive.Visual = cycle;
        return cycle;
    }

    /// <summary>Creates a drawing with a red sibling and then a blue square whose brush or opacity mask is the given brush.</summary>
    /// <param name="brush">The brush to validate.</param>
    /// <param name="asOpacityMask">Whether the brush is the opacity mask of a nested group, otherwise it paints the blue square.</param>
    /// <returns>The drawing.</returns>
    private static DrawingGroup CreateGroup(Brush brush, bool asOpacityMask)
    {
        var area = new RectangleGeometry(new(0, 0, Size, Size));
        DrawingGroup root = new();
        root.Children.Add(new GeometryDrawing(Brushes.Red, null, area));
        if (asOpacityMask)
        {
            DrawingGroup masked = new() { OpacityMask = brush };
            masked.Children.Add(new GeometryDrawing(Brushes.Blue, null, area));
            root.Children.Add(masked);
        }
        else
        {
            root.Children.Add(new GeometryDrawing(brush, null, area));
        }

        return root;
    }

    /// <summary>Renders a drawing and checks that the render fails with nothing painted and the canvas state restored.</summary>
    /// <param name="group">The drawing.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRenderFailsWithoutPainting(DrawingGroup group)
    {
        using SKBitmap bitmap = new(Size, Size);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(CreateRoot(group), canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(bitmap.GetPixel(1, 1).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Renders a drawing into owned pixels.</summary>
    /// <param name="group">The drawing.</param>
    /// <returns>The pixels.</returns>
    private static SKBitmap Render(DrawingGroup group)
    {
        SKBitmap bitmap = new(Size, Size);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(CreateRoot(group), canvas);
        return bitmap;
    }

    /// <summary>Creates a visual that draws a drawing.</summary>
    /// <param name="group">The drawing.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateRoot(DrawingGroup group)
    {
        DrawingVisual root = new();
        using var context = root.RenderOpen();
        context.DrawDrawing(group);
        return root;
    }
}
