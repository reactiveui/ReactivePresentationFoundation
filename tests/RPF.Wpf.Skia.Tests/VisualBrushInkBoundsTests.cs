// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks command ink and independent geometric and playback visibility.</summary>
public sealed class VisualBrushInkBoundsTests
{
    /// <summary>The arranged square edge.</summary>
    private const int ArrangedSize = 100;

    /// <summary>The arranged horizontal offset.</summary>
    private const int ArrangedX = 7;

    /// <summary>The arranged vertical offset.</summary>
    private const int ArrangedY = 9;

    /// <summary>The source ink horizontal origin.</summary>
    private const int SourceX = 20;

    /// <summary>The source ink vertical origin.</summary>
    private const int SourceY = 30;

    /// <summary>The source ink and output width.</summary>
    private const int InkWidth = 16;

    /// <summary>The source ink and output height.</summary>
    private const int InkHeight = 8;

    /// <summary>The interior center sample coordinate.</summary>
    private const int CenterSample = 4;

    /// <summary>The left interior sample coordinate.</summary>
    private const int LeftSample = 2;

    /// <summary>The right interior sample coordinate.</summary>
    private const int RightSample = 13;

    /// <summary>The output and empty arrangement origin.</summary>
    private const int Origin = 0;

    /// <summary>The extent of point content.</summary>
    private const int EmptyExtent = 0;

    /// <summary>The fully transparent opacity.</summary>
    private const double TransparentOpacity = 0;

    /// <summary>The fully transparent alpha channel.</summary>
    private const byte ClearAlpha = 0;

    /// <summary>The drawing clip horizontal origin.</summary>
    private const int ClipX = 19;

    /// <summary>The drawing clip vertical origin.</summary>
    private const int ClipY = 29;

    /// <summary>The drawing clip square edge.</summary>
    private const int ClipSize = 4;

    /// <summary>The stroke thickness intersected by the clip.</summary>
    private const int StrokeThickness = 4;

    /// <summary>Arranged size alone does not create ink; drawing outside it does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentBoundsMeasureCommandsInsteadOfRenderSize()
    {
        InkElement element = new();
        element.Measure(new(ArrangedSize, ArrangedSize));
        element.Arrange(new(ArrangedX, ArrangedY, ArrangedSize, ArrangedSize));
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(SourceX, SourceY, InkWidth, InkHeight));
        element.Opacity = TransparentOpacity;
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(new(SourceX, SourceY, InkWidth, InkHeight));
        using var bitmap = Render(element);
        await Assert.That(bitmap.GetPixel(CenterSample, CenterSample).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>A large arranged source still maps its small offset command ink to the whole tile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetCommandInkFillsDestination()
    {
        InkElement element = new();
        element.Measure(new(ArrangedSize, ArrangedSize));
        element.Arrange(new(ArrangedX, ArrangedY, ArrangedSize, ArrangedSize));
        using var bitmap = Render(element);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>An empty arranged element has no content rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangedEmptyElementHasEmptyInk()
    {
        UIElement element = new();
        element.Measure(new(ArrangedSize, ArrangedSize));
        element.Arrange(new(Origin, Origin, ArrangedSize, ArrangedSize));
        await Assert.That(VisualTreeHelper.GetContentBounds(element)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Geometric bounds retain a point while renderer bounds discard zero-area content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointContentHasGeometricButNoRenderingArea()
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(SourceX, SourceY, EmptyExtent, EmptyExtent));
        }

        await Assert.That(VisualTreeHelper.GetContentBounds(visual)).IsEqualTo(new(SourceX, SourceY, EmptyExtent, EmptyExtent));
        await Assert.That(SkiaVisualRenderer.GetBrushVisualBounds(visual)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Drawing clips intersect live stroke ink rather than the geometry's fill box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingClipIntersectsStrokedInk()
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(new RectangleGeometry(new(ClipX, ClipY, ClipSize, ClipSize)));
            drawing.DrawRectangle(null, new(Brushes.Red, StrokeThickness), new(SourceX, SourceY, InkWidth, InkHeight));
            drawing.Pop();
        }

        await Assert.That(VisualTreeHelper.GetContentBounds(visual)).IsEqualTo(new(ClipX, ClipY, ClipSize, ClipSize));
    }

    /// <summary>Recursive embedded commands reject deterministically and release the active path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveEmbeddedCommandsReleaseBoundsPath()
    {
        RecursiveVisual visual = new();
        await Assert.That(() => VisualTreeHelper.GetContentBounds(visual)).Throws<InvalidOperationException>();
        visual.Recursive = false;
        await Assert.That(VisualTreeHelper.GetContentBounds(visual)).IsEqualTo(Rect.Empty);
    }

    /// <summary>The brush hook includes root clipping and position while descendant bounds exclude them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrushHookUsesGeometricOuterSpace()
    {
        PositionedInkVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(SourceX, SourceY, InkWidth, InkHeight));
        }

        await Assert.That(VisualTreeHelper.GetDescendantBounds(visual)).IsEqualTo(new(SourceX, SourceY, InkWidth, InkHeight));
        var method = typeof(VisualBrush).GetMethod(
            "GetContentBounds",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly)!;
        object?[] arguments = [null];
        _ = method.Invoke(new VisualBrush(visual), arguments);
        await Assert.That((Rect)arguments[0]!).IsEqualTo(new(SourceX + ArrangedX, SourceY + ArrangedY, ClipSize, ClipSize));
    }

    /// <summary>Draws the visual brush into a small CPU bitmap.</summary>
    /// <param name="source">The source visual.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(Visual source)
    {
        DrawingVisual target = new();
        using (var drawing = target.RenderOpen())
        {
            drawing.DrawRectangle(new VisualBrush(source) { AutoLayoutContent = false }, null, new(Origin, Origin, InkWidth, InkHeight));
        }

        SKBitmap bitmap = new(InkWidth, InkHeight);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Draws a small command region independently of arrangement.</summary>
    private sealed class InkElement : UIElement
    {
        /// <summary>The width of each colored half.</summary>
        private const double HalfInkWidth = 8;

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawRectangle(Brushes.Red, null, new(SourceX, SourceY, HalfInkWidth, InkHeight));
            drawingContext.DrawRectangle(Brushes.Blue, null, new(SourceX + HalfInkWidth, SourceY, HalfInkWidth, InkHeight));
        }
    }

    /// <summary>Provides independent root placement and clipping.</summary>
    private sealed class PositionedInkVisual : DrawingVisual, IVisualLayoutClipProvider
    {
        /// <summary>Initializes a new instance of the <see cref="PositionedInkVisual"/> class.</summary>
        public PositionedInkVisual() => Bounds = new(ArrangedX, ArrangedY, EmptyExtent, EmptyExtent);

        /// <inheritdoc/>
        public Rect? LayoutClip => new(SourceX, SourceY, ClipSize, ClipSize);
    }

    /// <summary>Embeds itself through drawing commands rather than child ownership.</summary>
    private sealed class RecursiveVisual : Visual
    {
        /// <summary>Gets or sets whether the command graph is recursive.</summary>
        public bool Recursive { get; set; } = true;

        /// <inheritdoc/>
        public override void RenderDrawing(DrawingContext context)
        {
            if (!Recursive)
            {
                return;
            }

            context.DrawVisual(this);
        }
    }
}
