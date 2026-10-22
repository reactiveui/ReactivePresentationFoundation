// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks hidden cache roots replay only previously recorded local ink.</summary>
public sealed class BitmapCacheBrushHiddenRootTests
{
    /// <summary>The square source and output dimension.</summary>
    private const int Dimension = 8;

    /// <summary>The interior sample coordinate.</summary>
    private const int Sample = 2;

    /// <summary>The number of callbacks after becoming visible again.</summary>
    private const int RebuiltCount = 2;

    /// <summary>Dirty hidden roots retain old pixels until visible recording resumes.</summary>
    /// <param name="visibility">The suppressed root visibility.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Visibility.Hidden)]
    [Arguments(Visibility.Collapsed)]
    public async Task HiddenDirtyRootReplaysCompletedDrawing(Visibility visibility)
    {
        var source = new InkElement();
        var root = Host(source);
        var renderer = new SkiaVisualRenderer();
        using SKBitmap bitmap = new(Dimension, Dimension);
        using SKCanvas canvas = new(bitmap);
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        source.Visibility = visibility;
        source.Paint = Brushes.Blue;
        source.InvalidateVisual();
        canvas.Clear(SKColors.Transparent);
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        await Assert.That(source.Count).IsEqualTo(1);
        source.Visibility = Visibility.Visible;
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Blue);
        await Assert.That(source.Count).IsEqualTo(RebuiltCount);
    }

    /// <summary>An unrecorded hidden root does not invoke its callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NeverRecordedRootIsTransparent()
    {
        var source = new InkElement { Visibility = Visibility.Hidden };
        using SKBitmap bitmap = new(Dimension, Dimension);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(Host(source), canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample).Alpha).IsEqualTo(byte.MinValue);
        await Assert.That(source.Count).IsEqualTo(0);
    }

    /// <summary>Ordinary descendants still paint once beneath a hidden root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenRootTraversesVisibleChild()
    {
        var source = new InkElement { Visibility = Visibility.Hidden, Opacity = 0, ClipToBounds = true };
        var child = new InkElement { Paint = Brushes.Blue };
        source.Add(child);
        using SKBitmap bitmap = new(Dimension, Dimension);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(Host(source), canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Blue);
        await Assert.That(source.Count).IsEqualTo(0);
        await Assert.That(child.Count).IsEqualTo(1);
    }

    /// <summary>Unsupported retained extension commands unwind the visual guard before recovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedDrawingRejectsAndSameRootRecovers()
    {
        var source = new InkElement { Extension = true };
        using DrawingRecorder recorded = new();
        source.RenderDrawing(recorded);
        source.Visibility = Visibility.Hidden;
        var root = Host(source);
        var renderer = new SkiaVisualRenderer();
        using SKBitmap bitmap = new(Dimension, Dimension);
        using SKCanvas canvas = new(bitmap);
        var saved = canvas.SaveCount;
        await Assert.That(() => renderer.Render(root, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        source.Extension = false;
        source.Visibility = Visibility.Visible;
        source.InvalidateVisual();
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Records the cache brush without automatic source layout.</summary>
    /// <param name="source">The source element.</param>
    /// <returns>The retained host visual.</returns>
    private static DrawingVisual Host(UIElement source)
    {
        DrawingVisual root = new();
        using var drawing = root.RenderOpen();
        drawing.DrawRectangle(new BitmapCacheBrush(source) { AutoLayoutContent = false }, null, new(0, 0, Dimension, Dimension));
        return root;
    }

    /// <summary>Records a mutable local fill and optional unsupported visual extension.</summary>
    private sealed class InkElement : UIElement
    {
        /// <summary>Gets or sets the next fill.</summary>
        public Brush Paint { get; set; } = Brushes.Red;

        /// <summary>Gets or sets a value indicating whether to append a visual extension.</summary>
        public bool Extension { get; set; }

        /// <summary>Gets the number of completed callbacks.</summary>
        public int Count { get; private set; }

        /// <summary>Attaches an ordinary child.</summary>
        /// <param name="child">The child visual.</param>
        public void Add(Visual child) => AttachVisual(child);

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            Count++;
            drawingContext.DrawRectangle(Paint, null, new(0, 0, Dimension, Dimension));
            if (!Extension)
            {
                return;
            }

            drawingContext.DrawVisual(new DrawingVisual());
        }
    }
}
