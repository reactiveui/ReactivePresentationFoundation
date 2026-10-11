// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that embedded visual ink retains its drawing command clip.</summary>
public sealed class VisualBrushEmbeddedBoundsTests
{
    /// <summary>The source horizontal origin.</summary>
    private const int SourceX = 20;

    /// <summary>The source vertical origin.</summary>
    private const int SourceY = 30;

    /// <summary>The size of each source square and output height.</summary>
    private const int TileSize = 8;

    /// <summary>The destination width.</summary>
    private const int OutputWidth = 16;

    /// <summary>The destination origin.</summary>
    private const int Origin = 0;

    /// <summary>An attached child embedded in commands must not contribute unclipped ink again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedEmbeddedChildRetainsDrawingClip()
    {
        EmbeddedVisual source = new(CreateChild(), true);
        await Assert.That(VisualTreeHelper.GetDescendantBounds(source)).IsEqualTo(new(SourceX, SourceY, TileSize, TileSize));
        using var bitmap = Render(source);
        for (var y = Origin; y < TileSize; y++)
        {
            for (var x = Origin; x < OutputWidth; x++)
            {
                await Assert.That(bitmap.GetPixel(x, y)).IsEqualTo(SKColors.Red);
            }
        }
    }

    /// <summary>An embedded child contributes clipped bounds without visual tree attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnattachedEmbeddedChildContributesClippedInk()
    {
        EmbeddedVisual source = new(CreateChild(), false);
        await Assert.That(VisualTreeHelper.GetDescendantBounds(source)).IsEqualTo(new(SourceX, SourceY, TileSize, TileSize));
        using var bitmap = Render(source);
        for (var y = Origin; y < TileSize; y++)
        {
            for (var x = Origin; x < OutputWidth; x++)
            {
                await Assert.That(bitmap.GetPixel(x, y)).IsEqualTo(SKColors.Red);
            }
        }
    }

    /// <summary>A recursive clipped command rejects and releases its path for a later valid query.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveEmbeddedClipReleasesDescendantBoundsPath()
    {
        EmbeddedVisual source = new(CreateChild(), true) { Recursive = true };
        await Assert.That(() => VisualTreeHelper.GetDescendantBounds(source)).Throws<InvalidOperationException>();
        source.Recursive = false;
        await Assert.That(VisualTreeHelper.GetDescendantBounds(source)).IsEqualTo(new(SourceX, SourceY, TileSize, TileSize));
    }

    /// <summary>Creates adjacent red and blue source squares.</summary>
    /// <returns>The retained drawing.</returns>
    private static DrawingVisual CreateChild()
    {
        DrawingVisual child = new();
        using var context = child.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(SourceX, SourceY, TileSize, TileSize));
        context.DrawRectangle(Brushes.Blue, null, new(SourceX + TileSize, SourceY, TileSize, TileSize));
        return child;
    }

    /// <summary>Renders the clipped source across a fixed destination.</summary>
    /// <param name="source">The source visual.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(Visual source)
    {
        DrawingVisual target = new();
        using (var context = target.RenderOpen())
        {
            context.DrawRectangle(new VisualBrush(source) { AutoLayoutContent = false }, null, new(Origin, Origin, OutputWidth, TileSize));
        }

        SKBitmap bitmap = new(OutputWidth, TileSize);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Embeds a child beneath a local drawing clip.</summary>
    private sealed class EmbeddedVisual : Visual
    {
        /// <summary>The embedded drawing.</summary>
        private readonly Visual _child;

        /// <summary>Initializes a new instance of the <see cref="EmbeddedVisual"/> class.</summary>
        /// <param name="child">The embedded drawing.</param>
        /// <param name="attach">Whether to also declare the drawing as a visual child.</param>
        public EmbeddedVisual(Visual child, bool attach)
        {
            _child = child;
            if (!attach)
            {
                return;
            }

            AttachVisual(child);
        }

        /// <summary>Gets or sets whether to embed the active visual recursively.</summary>
        public bool Recursive { get; set; }

        /// <inheritdoc/>
        public override void RenderDrawing(DrawingContext context)
        {
            context.PushClip(new RectangleGeometry(new(SourceX, SourceY, TileSize, TileSize)));
            context.DrawVisual(Recursive ? this : _child);
            context.Pop();
        }
    }
}
