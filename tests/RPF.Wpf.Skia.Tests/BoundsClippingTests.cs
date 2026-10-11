// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies bounds clipping for rendered and hit-tested visual trees.</summary>
public sealed class BoundsClippingTests
{
    /// <summary>The arranged Canvas extent.</summary>
    private const int CanvasExtent = 30;

    /// <summary>The overflowing child's extent.</summary>
    private const int ChildExtent = 20;

    /// <summary>The bitmap extent.</summary>
    private const int SurfaceExtent = 70;

    /// <summary>The vertical sampling coordinate.</summary>
    private const int SampleY = 10;

    /// <summary>The horizontal overflow sampling coordinate.</summary>
    private const int DefaultOverflowSampleX = 45;

    /// <summary>The overflowing child's horizontal offset.</summary>
    private const int DefaultChildOffset = 40;

    /// <summary>Default Canvas overflow remains visible and can receive pointer input.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanvasOverflowRendersAndReceivesPointerInputByDefault()
    {
        var canvas = new Controls.Canvas { Width = CanvasExtent, Height = CanvasExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, DefaultChildOffset);
        _ = canvas.Children.Add(child);
        Arrange(canvas, CanvasExtent, CanvasExtent);
        using var bitmap = Render(canvas, SurfaceExtent, SurfaceExtent);

        await Assert.That(canvas.ClipToBounds).IsFalse();
        await Assert.That(bitmap.GetPixel(DefaultOverflowSampleX, SampleY)).IsEqualTo(SKColors.Red);
        await Assert.That(VisualHitTester.HitTest(canvas, new(DefaultOverflowSampleX, SampleY))).IsSameReferenceAs(child);
    }

    /// <summary>A negative Canvas offset can render beyond the parent's left edge.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NegativeOffsetOverflowRemainsVisibleByDefault()
    {
        const int ParentOriginX = 10;
        const int ParentOriginY = 10;
        const int NegativeChildOffset = -10;
        const int OverflowSampleX = 5;
        const int OverflowSampleY = 15;
        var canvas = new Controls.Canvas { Width = CanvasExtent, Height = CanvasExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, NegativeChildOffset);
        _ = canvas.Children.Add(child);
        Arrange(canvas, CanvasExtent, CanvasExtent, ParentOriginX, ParentOriginY);
        using var bitmap = Render(canvas, SurfaceExtent, SurfaceExtent);

        await Assert.That(bitmap.GetPixel(OverflowSampleX, OverflowSampleY)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Arrangement publishes clipping changes to pixels and hit testing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipToBoundsToggleUpdatesRenderingAndHitTestingAfterArrange()
    {
        const int ChildOffset = 20;
        const int OverflowSampleX = 35;
        var canvas = new Controls.Canvas { Width = CanvasExtent, Height = CanvasExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, ChildOffset);
        _ = canvas.Children.Add(child);
        Arrange(canvas, CanvasExtent, CanvasExtent);
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var drawingCanvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();

        Render(renderer, canvas, drawingCanvas);
        var overflowPixelBeforeClip = bitmap.GetPixel(OverflowSampleX, SampleY);
        var overflowHitBeforeClip = VisualHitTester.HitTest(canvas, new(OverflowSampleX, SampleY));

        canvas.ClipToBounds = true;
        Render(renderer, canvas, drawingCanvas);
        var overflowPixelBeforeClippingArrange = bitmap.GetPixel(OverflowSampleX, SampleY);
        var overflowHitBeforeClippingArrange = VisualHitTester.HitTest(canvas, new(OverflowSampleX, SampleY));

        Arrange(canvas, CanvasExtent, CanvasExtent);
        Render(renderer, canvas, drawingCanvas);
        var overflowPixelWhileClipped = bitmap.GetPixel(OverflowSampleX, SampleY);
        var overflowHitWhileClipped = VisualHitTester.HitTest(canvas, new(OverflowSampleX, SampleY));

        canvas.ClipToBounds = false;
        Render(renderer, canvas, drawingCanvas);
        var overflowPixelBeforeUnclippingArrange = bitmap.GetPixel(OverflowSampleX, SampleY);
        var overflowHitBeforeUnclippingArrange = VisualHitTester.HitTest(canvas, new(OverflowSampleX, SampleY));

        Arrange(canvas, CanvasExtent, CanvasExtent);
        Render(renderer, canvas, drawingCanvas);
        var overflowPixelAfterUnclip = bitmap.GetPixel(OverflowSampleX, SampleY);
        var overflowHitAfterUnclip = VisualHitTester.HitTest(canvas, new(OverflowSampleX, SampleY));

        await Assert.That(overflowPixelBeforeClip).IsEqualTo(SKColors.Red);
        await Assert.That(overflowHitBeforeClip).IsSameReferenceAs(child);
        await Assert.That(overflowPixelBeforeClippingArrange).IsEqualTo(SKColors.Red);
        await Assert.That(overflowHitBeforeClippingArrange).IsSameReferenceAs(child);
        await Assert.That(overflowPixelWhileClipped).IsEqualTo(SKColors.White);
        await Assert.That(overflowHitWhileClipped).IsNull();
        await Assert.That(overflowPixelBeforeUnclippingArrange).IsEqualTo(SKColors.White);
        await Assert.That(overflowHitBeforeUnclippingArrange).IsNull();
        await Assert.That(overflowPixelAfterUnclip).IsEqualTo(SKColors.Red);
        await Assert.That(overflowHitAfterUnclip).IsSameReferenceAs(child);
    }

    /// <summary>Nested clips intersect after parent and child translations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedClipIntersectsAfterTranslation()
    {
        const int ParentExtent = 30;
        const int InnerCanvasExtent = 30;
        const int InnerCanvasOffset = 10;
        const int ChildOffset = 10;
        const int VisibleIntersectionX = 25;
        const int ClippedByOuterX = 35;
        var outer = new Controls.Canvas { Width = ParentExtent, Height = ParentExtent, ClipToBounds = true };
        var inner = new Controls.Canvas { Width = InnerCanvasExtent, Height = InnerCanvasExtent, ClipToBounds = true };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(inner, InnerCanvasOffset);
        Controls.Canvas.SetLeft(child, ChildOffset);
        _ = inner.Children.Add(child);
        _ = outer.Children.Add(inner);
        Arrange(outer, ParentExtent, ParentExtent);
        using var bitmap = Render(outer, SurfaceExtent, SurfaceExtent);

        await Assert.That(bitmap.GetPixel(VisibleIntersectionX, SampleY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ClippedByOuterX, SampleY)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(outer, new(VisibleIntersectionX, SampleY))).IsSameReferenceAs(child);
        await Assert.That(VisualHitTester.HitTest(outer, new(ClippedByOuterX, SampleY))).IsNull();
    }

    /// <summary>A zero-sized Canvas can still render overflowing children by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZeroSizedCanvasKeepsOverflowVisibleByDefault()
    {
        const int ZeroExtent = 0;
        const int ChildOrigin = 0;
        const int SampleCoordinate = 5;
        var canvas = new Controls.Canvas { Width = ZeroExtent, Height = ZeroExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, ChildOrigin);
        _ = canvas.Children.Add(child);
        Arrange(canvas, ZeroExtent, ZeroExtent);
        using var bitmap = Render(canvas, SurfaceExtent, SurfaceExtent);

        await Assert.That(bitmap.GetPixel(SampleCoordinate, SampleCoordinate)).IsEqualTo(SKColors.Red);
        await Assert.That(VisualHitTester.HitTest(canvas, new(SampleCoordinate, SampleCoordinate))).IsSameReferenceAs(child);
    }

    /// <summary>Platform pointer picking uses retained rounded ink instead of a drawing visual's zero layout bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrawingVisualHitTestingUsesRetainedRoundedInk()
    {
        const int Origin = 10;
        const int Width = 100;
        const int Height = 80;
        const int Radius = 20;
        const int InteriorX = 50;
        const int InteriorY = 40;
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRoundedRectangle(Brushes.Red, null, new(Origin, Origin, Width, Height), Radius, Radius);
        }

        var corner = VisualHitTester.HitTest(visual, new(Origin, Origin));
        var interior = VisualHitTester.HitTest(visual, new(InteriorX, InteriorY));
        await Assert.That(corner).IsNull();
        await Assert.That(interior).IsSameReferenceAs(visual);
    }

    /// <summary>A rounded rectangle geometry clips both rendered pixels and platform pointer hits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrawingVisualRoundedGeometryClipShapesRenderingAndHitTesting()
    {
        const int Extent = 60;
        const int Radius = 20;
        const int Corner = 0;
        const int Interior = 30;
        var bounds = new Rect(0, 0, Extent, Extent);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(new RectangleGeometry(bounds, Radius, Radius));
            drawing.DrawRectangle(Brushes.Red, null, bounds);
            drawing.Pop();
        }

        using var bitmap = Render(visual, Extent, Extent);
        var cornerHit = VisualHitTester.HitTest(visual, new(Corner, Corner));
        var interiorHit = VisualHitTester.HitTest(visual, new(Interior, Interior));

        await Assert.That(bitmap.GetPixel(Corner, Corner)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Red);
        await Assert.That(cornerHit).IsNull();
        await Assert.That(interiorHit).IsSameReferenceAs(visual);
    }

    /// <summary>Clipping invalidates arrangement only and does not inherit into children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipToBoundsInvalidatesArrangeAndDoesNotChangeChildProperty()
    {
        var parent = new Controls.Canvas { Width = CanvasExtent, Height = CanvasExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent };
        _ = parent.Children.Add(child);
        Arrange(parent, CanvasExtent, CanvasExtent);
        var childClipBeforeParentChange = child.ClipToBounds;
        var childMeasureValidBeforeParentChange = child.IsMeasureValid;
        var childArrangeValidBeforeParentChange = child.IsArrangeValid;

        parent.ClipToBounds = true;
        var parentMeasureValidAfterClipChange = parent.IsMeasureValid;
        var parentArrangeValidAfterClipChange = parent.IsArrangeValid;
        var childClipAfterParentChange = child.ClipToBounds;
        var childMeasureValidAfterParentChange = child.IsMeasureValid;
        var childArrangeValidAfterParentChange = child.IsArrangeValid;

        await Assert.That(childClipBeforeParentChange).IsFalse();
        await Assert.That(childMeasureValidBeforeParentChange).IsTrue();
        await Assert.That(childArrangeValidBeforeParentChange).IsTrue();
        await Assert.That(parentMeasureValidAfterClipChange).IsTrue();
        await Assert.That(parentArrangeValidAfterClipChange).IsFalse();
        await Assert.That(childClipAfterParentChange).IsFalse();
        await Assert.That(childMeasureValidAfterParentChange).IsTrue();
        await Assert.That(childArrangeValidAfterParentChange).IsTrue();

        child.ClipToBounds = true;
        var childMeasureValidAfterOwnChange = child.IsMeasureValid;
        var childArrangeValidAfterOwnChange = child.IsArrangeValid;
        await Assert.That(childMeasureValidAfterOwnChange).IsTrue();
        await Assert.That(childArrangeValidAfterOwnChange).IsFalse();
    }

    /// <summary>Measures and arranges a visual element at the supplied origin.</summary>
    /// <param name="element">The element to arrange.</param>
    /// <param name="width">The available and arranged width.</param>
    /// <param name="height">The available and arranged height.</param>
    /// <param name="x">The arranged horizontal origin.</param>
    /// <param name="y">The arranged vertical origin.</param>
    private static void Arrange(UIElement element, double width, double height, double x = 0, double y = 0)
    {
        element.Measure(new(width, height));
        element.Arrange(new(x, y, width, height));
    }

    /// <summary>Renders a visual to a white bitmap.</summary>
    /// <param name="visual">The visual to render.</param>
    /// <param name="width">The target bitmap width.</param>
    /// <param name="height">The target bitmap height.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Visual visual, int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        Render(new(), visual, canvas);
        return bitmap;
    }

    /// <summary>Clears a drawing surface and renders a visual into it.</summary>
    /// <param name="renderer">The visual renderer.</param>
    /// <param name="visual">The visual to render.</param>
    /// <param name="canvas">The target drawing surface.</param>
    private static void Render(SkiaVisualRenderer renderer, Visual visual, SKCanvas canvas)
    {
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
    }
}
