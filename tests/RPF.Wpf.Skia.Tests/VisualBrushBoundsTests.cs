// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that source bounds describe the subtree actually painted.</summary>
public sealed class VisualBrushBoundsTests
{
    /// <summary>The destination width.</summary>
    private const int OutputWidth = 16;

    /// <summary>The square source region size and destination height.</summary>
    private const int TileSize = 8;

    /// <summary>The container horizontal position.</summary>
    private const int ContainerX = 4;

    /// <summary>The container vertical position.</summary>
    private const int ContainerY = 6;

    /// <summary>The child horizontal origin.</summary>
    private const int SourceX = 20;

    /// <summary>The child vertical origin.</summary>
    private const int SourceY = 30;

    /// <summary>The hidden element size and position.</summary>
    private const int HiddenSize = 100;

    /// <summary>The left interior sample.</summary>
    private const int LeftSample = 2;

    /// <summary>The right interior sample.</summary>
    private const int RightSample = 13;

    /// <summary>The center scanline.</summary>
    private const int CenterSample = 4;

    /// <summary>A generic zero-area container does not add the origin to child ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyContainerMapsPositionedChildInk()
    {
        Container source = new(new Rect(ContainerX, ContainerY, 0, 0));
        source.Add(Source(SourceX, SourceY));
        using var bitmap = Render(source);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Hidden content outside the visible ink does not change its mapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenChildDoesNotExpandBounds()
    {
        Container source = new(default);
        source.Add(Source(SourceX, SourceY));
        HiddenElement hidden = new() { Visibility = Visibility.Hidden };
        hidden.Measure(new(HiddenSize, HiddenSize));
        hidden.Arrange(new(HiddenSize, HiddenSize, HiddenSize, HiddenSize));
        source.Add(hidden);
        using var bitmap = Render(source);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>The local layout clip is applied before the root position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutClipMapsOnlyVisibleChildInk()
    {
        Container source = new(new Rect(ContainerX, ContainerY, 0, 0)) { LayoutClip = new Rect(SourceX, SourceY, TileSize, TileSize) };
        var child = Source(SourceX, SourceY);
        source.Add(child);
        using var bitmap = Render(source);
        var visible = VisualHitTester.HitTest(source, new(ContainerX + SourceX + LeftSample, ContainerY + SourceY + CenterSample));
        var clipped = VisualHitTester.HitTest(source, new(ContainerX + SourceX + RightSample, ContainerY + SourceY + CenterSample));
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(visible).IsSameReferenceAs(child);
        await Assert.That(clipped).IsNull();
    }

    /// <summary>ClipToBounds excludes overflowing child ink from source mapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipToBoundsMapsOnlyVisibleChildInk()
    {
        ClippedElement source = new() { ClipToBounds = true };
        source.Measure(new(TileSize, TileSize));
        source.Arrange(new(ContainerX, ContainerY, TileSize, TileSize));
        using var bitmap = Render(source);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Creates two adjacent colored regions.</summary>
    /// <param name="x">The local horizontal origin.</param>
    /// <param name="y">The local vertical origin.</param>
    /// <returns>The retained ink.</returns>
    private static DrawingVisual Source(double x, double y)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(x, y, TileSize, TileSize));
        context.DrawRectangle(Brushes.Blue, null, new(x + TileSize, y, TileSize, TileSize));
        return visual;
    }

    /// <summary>Renders a source into a fixed destination without automatic layout.</summary>
    /// <param name="source">The source subtree.</param>
    /// <returns>The owned pixels.</returns>
    private static SKBitmap Render(Visual source)
    {
        DrawingVisual target = new();
        using (var context = target.RenderOpen())
        {
            context.DrawRectangle(new VisualBrush(source) { AutoLayoutContent = false }, null, new(0, 0, OutputWidth, TileSize));
        }

        SKBitmap bitmap = new(OutputWidth, TileSize);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>A generic visual container with optional local layout clipping.</summary>
    private sealed class Container : Visual, RPF.Presentation.IVisualLayoutClipProvider
    {
        /// <summary>Initializes a new instance of the <see cref="Container"/> class.</summary>
        /// <param name="bounds">The container position and own size.</param>
        public Container(Rect bounds) => Bounds = bounds;

        /// <inheritdoc/>
        public Rect? LayoutClip { get; init; }

        /// <summary>Attaches a retained child.</summary>
        /// <param name="child">The source child.</param>
        public void Add(Visual child) => AttachVisual(child);
    }

    /// <summary>Provides an invisible arranged subtree outside the visible source.</summary>
    private sealed class HiddenElement : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(HiddenSize, HiddenSize);
    }

    /// <summary>Contains child ink extending past its arranged width.</summary>
    private sealed class ClippedElement : UIElement
    {
        /// <summary>Initializes a new instance of the <see cref="ClippedElement"/> class.</summary>
        public ClippedElement() => AttachVisual(Source(0, 0));

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(TileSize, TileSize);
    }
}
