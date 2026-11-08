// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NATIVE_WPF
using System.Windows.Media.Imaging;
#else
using System.Windows.Controls;
#endif

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the explicit UI element clip against rendered subtree pixels.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class UIElementClipRenderingTests
{
    /// <summary>The square size of the bitmap and root panel.</summary>
    private const int Extent = 48;

    /// <summary>The square size of the clipping element.</summary>
    private const int ClippedExtent = 32;

    /// <summary>The horizontal offset of the clipping element.</summary>
    private const int OffsetX = 7;

    /// <summary>The vertical offset of the clipping element.</summary>
    private const int OffsetY = 9;

    /// <summary>The radius of the local elliptical clip.</summary>
    private const int Radius = 10;

    /// <summary>The point offset from the ellipse center on both axes, within its bounds but outside its fill.</summary>
    private const int CornerOffset = 9;

    /// <summary>The width and height of the unclipped sibling.</summary>
    private const int SiblingExtent = 8;

    /// <summary>The divisor from the extent to the center on an axis.</summary>
    private const int CenterDivisor = 2;

    /// <summary>The inset for pixel samples near an edge.</summary>
    private const int EdgeInset = 2;

    /// <summary>The horizontal ellipse center in the Canvas clip scene.</summary>
    private const int CanvasClipCenterX = 24;

    /// <summary>The horizontal ellipse radius in the Canvas clip scene.</summary>
    private const int CanvasClipRadiusX = 20;

    /// <summary>The vertical ellipse radius in the Canvas clip scene.</summary>
    private const int CanvasClipRadiusY = 14;

    /// <summary>Verifies that the renderer masks descendants in local coordinates and restores the clip before the sibling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitEllipseMasksOnlyItsOwnSubtree()
    {
        const int ClipCenter = ClippedExtent / CenterDivisor;
        var clip = new EllipseGeometry(new(ClipCenter, ClipCenter), Radius, Radius);
        var child = new Border
        {
            Width = ClippedExtent,
            Height = ClippedExtent,
            Child = new Border { Background = Brushes.Red },
        };
        var sibling = new Border { Background = Brushes.Blue, Width = SiblingExtent, Height = SiblingExtent };
        Canvas.SetLeft(child, OffsetX);
        Canvas.SetTop(child, OffsetY);
        Canvas.SetLeft(sibling, Extent - SiblingExtent);
        Canvas.SetTop(sibling, Extent - SiblingExtent);
        var root = new Canvas { Children = { child, sibling } };
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));

        var inside = new Int32Rect(OffsetX + ClipCenter, OffsetY + ClipCenter, 1, 1);
        var outside = new Int32Rect(inside.X - CornerOffset, inside.Y - CornerOffset, 1, 1);
        const int SiblingCenter = Extent - (SiblingExtent / CenterDivisor);
        var siblingPixel = new Int32Rect(SiblingCenter, SiblingCenter, 1, 1);
        var originalAlpha = RenderAlpha(root, outside);
        child.Clip = clip;
        child.Arrange(new(OffsetX, OffsetY, ClippedExtent, ClippedExtent));
        var insideAlpha = RenderAlpha(root, inside);
        var outsideAlpha = RenderAlpha(root, outside);
        var siblingAlpha = RenderAlpha(root, siblingPixel);
        clip.Center = new(outside.X - OffsetX, outside.Y - OffsetY);
        var mutatedAlpha = RenderAlpha(root, outside);

        await Assert.That(originalAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(insideAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(outsideAlpha).IsEqualTo((byte)0);
        await Assert.That(siblingAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(mutatedAlpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Verifies that the retained clip restricts Canvas overflow and preserves the ellipse shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanvasLayoutClipIntersectsExplicitEllipse()
    {
        const int CenterY = ClippedExtent / CenterDivisor;
        const int OverflowX = 39;
        const int CornerX = 7;
        const int CornerY = 5;
        var (source, child) = CreateClippedCanvas();
        var inside = new Int32Rect(CanvasClipCenterX, CenterY, 1, 1);
        var ellipseCorner = new Int32Rect(CornerX, CornerY, 1, 1);
        var overflow = new Int32Rect(OverflowX, CenterY, 1, 1);
        var insideAlpha = RenderAlpha(source, inside);
        var cornerAlpha = RenderAlpha(source, ellipseCorner);
        var overflowAlpha = RenderAlpha(source, overflow);
        var insideHit = FindHit(source, inside);
        var cornerHit = FindHit(source, ellipseCorner);
        var overflowHit = FindHit(source, overflow);

        source.ClipToBounds = false;
        var pendingAlpha = RenderAlpha(source, overflow);
        var pendingHit = FindHit(source, overflow);
        source.Arrange(new(0, 0, ClippedExtent, ClippedExtent));
        var restoredAlpha = RenderAlpha(source, overflow);
        var restoredHit = FindHit(source, overflow);

        await Assert.That(insideAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(cornerAlpha).IsEqualTo((byte)0);
        await Assert.That(overflowAlpha).IsEqualTo((byte)0);
        await Assert.That(insideHit).IsSameReferenceAs(child);
        await Assert.That(cornerHit).IsNotSameReferenceAs(child);
        await Assert.That(overflowHit).IsNull();
        await Assert.That(pendingAlpha).IsEqualTo((byte)0);
        await Assert.That(pendingHit).IsNull();
        await Assert.That(restoredAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(restoredHit).IsSameReferenceAs(child);
    }

    /// <summary>Verifies that VisualBrush maps the combined extent and keeps the curved edge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisualBrushMapsCombinedCanvasClipBoundsAndFill()
    {
        var (source, _) = CreateClippedCanvas();
        var target = RecordBrush(source, Stretch.Fill);
        var nearRight = new Int32Rect(Extent - EdgeInset, Extent / CenterDivisor, 1, 1);
        var corner = new Int32Rect(EdgeInset, EdgeInset, 1, 1);
        var mappedAlpha = RenderAlpha(target, nearRight);
        var cornerAlpha = RenderAlpha(target, corner);

        await Assert.That(mappedAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(cornerAlpha).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that a VisualBrush maps the source clip bounds and masks pixels using the clip fill.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisualBrushMapsPublishedSourceClipBoundsAndFill()
    {
        const int ClipCenter = ClippedExtent / CenterDivisor;
        const int OutputCenter = Extent / CenterDivisor;
        var clip = new EllipseGeometry(new(ClipCenter, ClipCenter), Radius, Radius);
        var source = new Border { Background = Brushes.Red, Clip = clip };
        Size sourceSize = new(ClippedExtent, ClippedExtent);
        Rect sourceSlot = new(default(Point), sourceSize);
        source.Measure(sourceSize);
        source.Arrange(sourceSlot);

        var target = RecordBrush(source, Stretch.Fill);
        var nearRight = new Int32Rect(Extent - EdgeInset, OutputCenter, 1, 1);
        var corner = new Int32Rect(EdgeInset, EdgeInset, 1, 1);
        var mappedAlpha = RenderAlpha(target, nearRight);
        var clippedAlpha = RenderAlpha(target, corner);
        source.Clip = null;
        var pendingAlpha = RenderAlpha(target, corner);
        source.Arrange(sourceSlot);
        var restoredAlpha = RenderAlpha(target, corner);

        await Assert.That(mappedAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(clippedAlpha).IsEqualTo((byte)0);
        await Assert.That(pendingAlpha).IsEqualTo((byte)0);
        await Assert.That(restoredAlpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Verifies that uniform brush mapping uses the transformed clipped extent and centers its ink.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisualBrushMapsTransformedSourceClipBounds()
    {
        const int ClipCenter = ClippedExtent / CenterDivisor;
        const int OutputCenter = Extent / CenterDivisor;
        var source = new ContainerVisual
        {
            Clip = new EllipseGeometry(new(ClipCenter, ClipCenter), Radius, Radius),
            Transform = new ScaleTransform(CenterDivisor, 1),
            Offset = new(OffsetX, OffsetY),
        };
        var ink = new DrawingVisual();
        using (var drawing = ink.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, ClippedExtent, ClippedExtent));
        }

        _ = source.Children.Add(ink);
        var target = RecordBrush(source, Stretch.Uniform);
        var nearLeft = new Int32Rect(EdgeInset, OutputCenter, 1, 1);
        var nearRight = new Int32Rect(Extent - EdgeInset, OutputCenter, 1, 1);
        var topMargin = new Int32Rect(OutputCenter, OffsetY, 1, 1);
        var bottomMargin = new Int32Rect(OutputCenter, Extent - OffsetY, 1, 1);
        var nearLeftAlpha = RenderAlpha(target, nearLeft);
        var nearRightAlpha = RenderAlpha(target, nearRight);
        var topMarginAlpha = RenderAlpha(target, topMargin);
        var bottomMarginAlpha = RenderAlpha(target, bottomMargin);

        await Assert.That(nearLeftAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(nearRightAlpha).IsEqualTo(byte.MaxValue);
        await Assert.That(topMarginAlpha).IsEqualTo((byte)0);
        await Assert.That(bottomMarginAlpha).IsEqualTo((byte)0);
    }

    /// <summary>Arranges a Canvas whose ellipse admits some of its overflowing child ink.</summary>
    /// <returns>The clipped Canvas and its painted child.</returns>
    private static (Canvas Source, Border Child) CreateClippedCanvas()
    {
        const int CenterY = ClippedExtent / CenterDivisor;
        var child = new Border { Width = Extent, Height = ClippedExtent, Background = Brushes.Red };
        var source = new Canvas
        {
            ClipToBounds = true,
            Clip = new EllipseGeometry(new(CanvasClipCenterX, CenterY), CanvasClipRadiusX, CanvasClipRadiusY),
            Children = { child },
        };
        source.Measure(new(ClippedExtent, ClippedExtent));
        source.Arrange(new(0, 0, ClippedExtent, ClippedExtent));
        return (source, child);
    }

    /// <summary>Finds the visual at the sampled pixel.</summary>
    /// <param name="root">The root of the scene.</param>
    /// <param name="sample">The pixel to hit test.</param>
    /// <returns>The hit visual, if any.</returns>
    private static Visual? FindHit(Visual root, Int32Rect sample)
    {
#if NATIVE_WPF
        return VisualTreeHelper.HitTest(root, new(sample.X, sample.Y))?.VisualHit as Visual;
#else
        return VisualHitTester.HitTest(root, new(sample.X, sample.Y));
#endif
    }

    /// <summary>Records a brush painting its source into the fixed output rectangle.</summary>
    /// <param name="source">The retained source of the brush.</param>
    /// <param name="stretch">The mode mapping source bounds to the rectangle.</param>
    /// <returns>The recorded rectangle.</returns>
    private static DrawingVisual RecordBrush(Visual source, Stretch stretch)
    {
        var target = new DrawingVisual();
        using var drawing = target.RenderOpen();
        drawing.DrawRectangle(new VisualBrush(source) { AutoLayoutContent = false, Stretch = stretch }, null, new(0, 0, Extent, Extent));
        return target;
    }

    /// <summary>Renders the scene and samples the requested pixel's alpha channel.</summary>
    /// <param name="root">The root of the retained scene.</param>
    /// <param name="sample">The single pixel to read.</param>
    /// <returns>The alpha channel of the sampled pixel.</returns>
    private static byte RenderAlpha(Visual root, Int32Rect sample)
    {
#if NATIVE_WPF
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        var bitmap = new RenderTargetBitmap(Extent, Extent, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var pixel = new byte[BytesPerPixel];
        bitmap.CopyPixels(sample, pixel, BytesPerPixel, 0);
        return pixel[^1];
#else
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(root, canvas);
        return bitmap.GetPixel(sample.X, sample.Y).Alpha;
#endif
    }
}
