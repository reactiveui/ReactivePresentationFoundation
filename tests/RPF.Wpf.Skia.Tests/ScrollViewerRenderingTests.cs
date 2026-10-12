// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies physical scrolling clips pixels and pointer targets to the viewport.</summary>
public sealed class ScrollViewerRenderingTests
{
    /// <summary>The width of the arranged viewer.</summary>
    private const int ViewerWidth = 80;

    /// <summary>The height of the arranged viewer.</summary>
    private const int ViewerHeight = 60;

    /// <summary>Scrolled content translates within a clip that remains at the viewport origin.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task Render_ScrolledContent_TranslatesPixelsAndClipsOverflow()
    {
        const int SurfaceExtent = 120;
        const int ViewerOrigin = 10;
        var content = new MarkedContent { Width = 180, Height = 160 };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(ViewerOrigin, ViewerOrigin, ViewerWidth, ViewerHeight));
        viewer.ScrollToHorizontalOffset(30);
        viewer.ScrollToVerticalOffset(40);
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saveCount = canvas.SaveCount;
        new SkiaVisualRenderer().Render(viewer, canvas);
        await Assert.That(bitmap.GetPixel(25, 25)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(15, 15)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(5, 25)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(95, 25)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(25, 75)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(85, 25)).IsNotEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(25, 65)).IsNotEqualTo(SKColors.Red);
        await Assert.That(canvas.SaveCount).IsEqualTo(saveCount);
    }

    /// <summary>The embedded viewport draws translucent content only once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task Render_EmbeddedViewport_RendersContentOnce()
    {
        const byte MinimumHalfAlpha = 127;
        const byte MaximumHalfAlpha = 128;
        var content = new MarkedContent { Width = 180, Height = 160, Opacity = 0.5 };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        using var bitmap = new SKBitmap(ViewerWidth, ViewerHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(viewer, canvas);
        var pixel = bitmap.GetPixel(10, 10);
        await Assert.That(content.RenderCount).IsEqualTo(1);
        await Assert.That(pixel.Alpha).IsGreaterThanOrEqualTo(MinimumHalfAlpha);
        await Assert.That(pixel.Alpha).IsLessThanOrEqualTo(MaximumHalfAlpha);
        await Assert.That(pixel.Red).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Oversized content remains hittable after translation but cannot capture scrollbar gutters.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HitTest_OversizedScrolledContent_ExcludesGuttersAndOutsideBounds()
    {
        var content = new MarkedContent { Width = 180, Height = 160 };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        viewer.ScrollToHorizontalOffset(30);
        viewer.ScrollToVerticalOffset(40);
        await Assert.That(VisualHitTester.HitTest(viewer, new(10, 10))).IsSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(75, 10))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(10, 55))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(75, 55))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(-1, 10))).IsNull();
        await Assert.That(VisualHitTester.HitTest(viewer, new(ViewerWidth, 10))).IsNull();
        await Assert.That(VisualHitTester.HitTest(viewer, new(10, ViewerHeight))).IsNull();
    }

    /// <summary>Creates a viewer with both scrollbar gutters reserved.</summary>
    /// <param name="content">The oversized visual content.</param>
    /// <returns>The viewer.</returns>
    private static Controls.ScrollViewer CreateViewer(FrameworkElement content) => new()
    {
        Content = content,
        HorizontalScrollBarVisibility = Controls.ScrollBarVisibility.Visible,
        VerticalScrollBarVisibility = Controls.ScrollBarVisibility.Visible,
    };

    /// <summary>Paints a known marker and records each actual render invocation.</summary>
    private sealed class MarkedContent : FrameworkElement
    {
        /// <summary>Gets the number of render invocations.</summary>
        public int RenderCount { get; private set; }

        /// <summary>Paints the background and an inset marker in content coordinates.</summary>
        /// <param name="drawingContext">The retained drawing context.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            RenderCount++;
            drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, RenderSize.Width, RenderSize.Height));
            drawingContext.DrawRectangle(Brushes.Blue, null, new(40, 50, 20, 20));
        }
    }
}
