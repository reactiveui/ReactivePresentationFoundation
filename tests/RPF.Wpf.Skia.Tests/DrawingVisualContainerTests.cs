// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies combined retained drawing and container state through rendered pixels.</summary>
public sealed class DrawingVisualContainerTests
{
    /// <summary>The target bitmap size.</summary>
    private const int BitmapExtent = 40;

    /// <summary>The scale applied to the complete subtree.</summary>
    private const int ScaleFactor = 2;

    /// <summary>The visual's horizontal parent offset.</summary>
    private const int OffsetX = 10;

    /// <summary>The visual's vertical parent offset.</summary>
    private const int OffsetY = 4;

    /// <summary>The local drawing extent.</summary>
    private const int DrawingExtent = 8;

    /// <summary>The local horizontal offset of the child.</summary>
    private const int ChildOffsetX = 4;

    /// <summary>The local clip width.</summary>
    private const int ClipWidth = 10;

    /// <summary>The opacity applied by the visual and independently by its mask.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The resulting opacity after the complete subtree is composited once.</summary>
    private const byte ExpectedAlpha = 64;

    /// <summary>The sample inset from the top and left edges.</summary>
    private const int Inset = 2;

    /// <summary>The local coordinate used to sample overlap between parent and child.</summary>
    private const int OverlapSample = 5;

    /// <summary>The local coordinate used to sample the child's exclusive ink.</summary>
    private const int ChildSample = 9;

    /// <summary>Child ink draws over parent ink before inherited opacity and mask apply to the complete subtree.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task InheritedStateCompositesOwnDrawingAndChildrenTogether()
    {
        var parent = CreateDrawing(Brushes.Red);
        var child = CreateDrawing(Brushes.Blue);
        child.Offset = new(ChildOffsetX, 0);
        _ = parent.Children.Add(child);
        parent.Offset = new(OffsetX, OffsetY);
        parent.Transform = new ScaleTransform(ScaleFactor, ScaleFactor);
        parent.Clip = new RectangleGeometry(new(0, 0, ClipWidth, DrawingExtent));
        parent.Opacity = HalfOpacity;
        parent.OpacityMask = new SolidColorBrush(Colors.Black) { Opacity = HalfOpacity };
        using var bitmap = Render(parent);

        var parentPixel = bitmap.GetPixel(OffsetX + Inset, OffsetY + Inset);
        var overlapPixel = bitmap.GetPixel(OffsetX + (OverlapSample * ScaleFactor), OffsetY + Inset);
        var childPixel = bitmap.GetPixel(OffsetX + (ChildSample * ScaleFactor), OffsetY + Inset);
        await Assert.That(parentPixel.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(parentPixel.Alpha - ExpectedAlpha)).IsLessThanOrEqualTo(1);
        await Assert.That(overlapPixel.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(overlapPixel.Red).IsEqualTo((byte)0);
        await Assert.That(Math.Abs(overlapPixel.Alpha - ExpectedAlpha)).IsLessThanOrEqualTo(1);
        await Assert.That(childPixel.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(childPixel.Alpha - ExpectedAlpha)).IsLessThanOrEqualTo(1);
        await Assert.That(bitmap.GetPixel(OffsetX + (ClipWidth * ScaleFactor) + Inset, OffsetY + Inset).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(0, 0).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Replacing the parent's retained drawing leaves its child drawing visible and foremost.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ReplacingOwnDrawingPreservesChildPixels()
    {
        var parent = CreateDrawing(Brushes.Red);
        var child = CreateDrawing(Brushes.Blue);
        child.Offset = new(ChildOffsetX, 0);
        _ = parent.Children.Add(child);
        using (var context = parent.RenderOpen())
        {
            context.DrawRectangle(Brushes.Lime, null, new(0, 0, DrawingExtent, DrawingExtent));
        }

        using var bitmap = Render(parent);
        await Assert.That(bitmap.GetPixel(Inset, Inset)).IsEqualTo(SKColors.Lime);
        await Assert.That(bitmap.GetPixel(OverlapSample, Inset)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(ChildSample, Inset)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Records one solid local rectangle.</summary>
    /// <param name="brush">The rectangle fill.</param>
    /// <returns>The completed retained drawing.</returns>
    private static DrawingVisual CreateDrawing(Brush brush)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(brush, null, new(0, 0, DrawingExtent, DrawingExtent));
        return visual;
    }

    /// <summary>Renders one complete visual subtree to a transparent bitmap.</summary>
    /// <param name="visual">The retained visual root.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(Visual visual)
    {
        var bitmap = new SKBitmap(BitmapExtent, BitmapExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
