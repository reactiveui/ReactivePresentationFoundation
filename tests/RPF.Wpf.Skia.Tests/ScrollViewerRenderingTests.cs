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

    /// <summary>The width of the oversized content.</summary>
    private const int ContentWidth = 180;

    /// <summary>The height of the oversized content.</summary>
    private const int ContentHeight = 160;

    /// <summary>The horizontal scroll offset used by the scrolling tests.</summary>
    private const int HorizontalScrollOffset = 30;

    /// <summary>The vertical scroll offset used by the scrolling tests.</summary>
    private const int VerticalScrollOffset = 40;

    /// <summary>The opacity used to verify single rendering of translucent content.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The X coordinate of the blue pixel sample.</summary>
    private const int BluePixelX = 25;

    /// <summary>The Y coordinate of the blue pixel sample.</summary>
    private const int BluePixelY = 25;

    /// <summary>The X coordinate of the red pixel sample.</summary>
    private const int RedPixelX = 15;

    /// <summary>The Y coordinate of the red pixel sample.</summary>
    private const int RedPixelY = 15;

    /// <summary>The X coordinate outside the viewer on the left.</summary>
    private const int LeftOutsidePixelX = 5;

    /// <summary>The X coordinate outside the viewer on the right.</summary>
    private const int RightOutsidePixelX = 95;

    /// <summary>The X coordinate near the right scrollbar gutter.</summary>
    private const int RightGutterPixelX = 85;

    /// <summary>The Y coordinate outside the viewer below its bounds.</summary>
    private const int BelowViewerPixelY = 75;

    /// <summary>The Y coordinate near the bottom scrollbar gutter.</summary>
    private const int BottomGutterPixelY = 65;

    /// <summary>The coordinate used to sample rendered content.</summary>
    private const int ContentPixelCoordinate = 10;

    /// <summary>The X coordinate within the right scrollbar gutter.</summary>
    private const int RightGutterHitTestX = 75;

    /// <summary>The Y coordinate within the bottom scrollbar gutter.</summary>
    private const int BottomGutterHitTestY = 55;

    /// <summary>Scrolled content translates within a clip that remains at the viewport origin.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RenderScrolledContentTranslatesPixelsAndClipsOverflow()
    {
        const int SurfaceExtent = 120;
        const int ViewerOrigin = 10;
        var content = new MarkedContent { Width = ContentWidth, Height = ContentHeight };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(ViewerOrigin, ViewerOrigin, ViewerWidth, ViewerHeight));
        viewer.ScrollToHorizontalOffset(HorizontalScrollOffset);
        viewer.ScrollToVerticalOffset(VerticalScrollOffset);

        // As in WPF, the scroll commands run on the scroll content presenter after the next layout.
        viewer.UpdateLayout();

        // The layout arranges a root at the origin, as WPF's layout manager does, so the viewer is put back where the test draws it.
        viewer.Arrange(new(ViewerOrigin, ViewerOrigin, ViewerWidth, ViewerHeight));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saveCount = canvas.SaveCount;
        new SkiaVisualRenderer().Render(viewer, canvas);
        await Assert.That(bitmap.GetPixel(BluePixelX, BluePixelY)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(RedPixelX, RedPixelY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(LeftOutsidePixelX, BluePixelY)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(RightOutsidePixelX, BluePixelY)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(BluePixelX, BelowViewerPixelY)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(RightGutterPixelX, BluePixelY)).IsNotEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(BluePixelX, BottomGutterPixelY)).IsNotEqualTo(SKColors.Red);
        await Assert.That(canvas.SaveCount).IsEqualTo(saveCount);
    }

    /// <summary>The embedded viewport draws translucent content only once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RenderEmbeddedViewportRendersContentOnce()
    {
        const byte MinimumHalfAlpha = 127;
        const byte MaximumHalfAlpha = 128;
        var content = new MarkedContent { Width = ContentWidth, Height = ContentHeight, Opacity = HalfOpacity };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        using var bitmap = new SKBitmap(ViewerWidth, ViewerHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(viewer, canvas);
        var pixel = bitmap.GetPixel(ContentPixelCoordinate, ContentPixelCoordinate);
        await Assert.That(content.RenderCount).IsEqualTo(1);
        await Assert.That(pixel.Alpha).IsGreaterThanOrEqualTo(MinimumHalfAlpha);
        await Assert.That(pixel.Alpha).IsLessThanOrEqualTo(MaximumHalfAlpha);
        await Assert.That(pixel.Red).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Oversized content remains hittable after translation but cannot capture scrollbar gutters.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HitTestOversizedScrolledContentExcludesGuttersAndOutsideBounds()
    {
        var content = new MarkedContent { Width = ContentWidth, Height = ContentHeight };
        var viewer = CreateViewer(content);
        viewer.Measure(new(ViewerWidth, ViewerHeight));
        viewer.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        viewer.ScrollToHorizontalOffset(HorizontalScrollOffset);
        viewer.ScrollToVerticalOffset(VerticalScrollOffset);

        // As in WPF, the scroll commands run on the scroll content presenter after the next layout.
        viewer.UpdateLayout();
        await Assert.That(VisualHitTester.HitTest(viewer, new(ContentPixelCoordinate, ContentPixelCoordinate))).IsSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(RightGutterHitTestX, ContentPixelCoordinate))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(ContentPixelCoordinate, BottomGutterHitTestY))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(RightGutterHitTestX, BottomGutterHitTestY))).IsNotSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(viewer, new(-1, ContentPixelCoordinate))).IsNull();
        await Assert.That(VisualHitTester.HitTest(viewer, new(ViewerWidth, ContentPixelCoordinate))).IsNull();
        await Assert.That(VisualHitTester.HitTest(viewer, new(ContentPixelCoordinate, ViewerHeight))).IsNull();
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
        /// <summary>The horizontal coordinate of the blue content marker.</summary>
        private const int MarkerX = 40;

        /// <summary>The vertical coordinate of the blue content marker.</summary>
        private const int MarkerY = 50;

        /// <summary>The width of the blue content marker.</summary>
        private const int MarkerWidth = 20;

        /// <summary>The height of the blue content marker.</summary>
        private const int MarkerHeight = 20;

        /// <summary>Gets the number of render invocations.</summary>
        public int RenderCount { get; private set; }

        /// <summary>Paints the background and an inset marker in content coordinates.</summary>
        /// <param name="drawingContext">The retained drawing context.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            RenderCount++;
            drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, RenderSize.Width, RenderSize.Height));
            drawingContext.DrawRectangle(Brushes.Blue, null, new(MarkerX, MarkerY, MarkerWidth, MarkerHeight));
        }
    }
}
