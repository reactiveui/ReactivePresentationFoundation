// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises retained drawing brush mapping through the production renderer.</summary>
public sealed class ImageBrushVectorTests
{
    /// <summary>The output width and square output height.</summary>
    private const int OutputSize = 16;

    /// <summary>The tile and source half width.</summary>
    private const int TileSize = 8;

    /// <summary>The source horizontal origin.</summary>
    private const int SourceX = 20;

    /// <summary>The source vertical origin.</summary>
    private const int SourceY = 30;

    /// <summary>The left interior sample.</summary>
    private const int LeftSample = 2;

    /// <summary>The right interior sample.</summary>
    private const int RightSample = 13;

    /// <summary>The center scanline.</summary>
    private const int CenterSample = 4;

    /// <summary>The left interior of the second tile.</summary>
    private const int SecondTileSample = 10;

    /// <summary>The translation applied to the brush and group.</summary>
    private const int Shift = 4;

    /// <summary>The translated interior sample.</summary>
    private const int TranslatedSample = 6;

    /// <summary>The opacity used by each composition level.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The expected combined alpha.</summary>
    private const byte QuarterAlpha = 64;

    /// <summary>The transparent alpha channel.</summary>
    private const byte ClearAlpha = 0;

    /// <summary>The maximum raster tile edge.</summary>
    private const int MaximumTileSize = 2048;

    /// <summary>The first nesting depth that exceeds four full-sized active tiles.</summary>
    private const int OverBudgetDepth = 5;

    /// <summary>Nonzero drawing bounds map both source colors into the destination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFillMapsNonzeroBounds()
    {
        using var bitmap = Render(new(new DrawingImage(Source())));
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>An absolute viewbox selects only the blue half of the drawing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsoluteViewboxCropsDrawing()
    {
        ImageBrush brush = new(new DrawingImage(Source()))
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(SourceX + TileSize, SourceY, TileSize, TileSize),
        };
        using var bitmap = Render(brush);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Uniform bottom alignment leaves transparent padding above the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformBottomLeavesTopPadding()
    {
        ImageBrush brush = new(new DrawingImage(Source())) { Stretch = Stretch.Uniform, AlignmentY = AlignmentY.Bottom };
        using var bitmap = Render(brush, OutputSize);
        await Assert.That(bitmap.GetPixel(LeftSample, LeftSample).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(bitmap.GetPixel(LeftSample, RightSample)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Horizontal mirroring reverses the colors in alternate tiles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlipXMirrorsAlternateTiles()
    {
        ImageBrush brush = new(new DrawingImage(Source()))
        {
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new(0, 0, TileSize, TileSize),
            TileMode = TileMode.Tile,
        };
        using var repeated = Render(brush);
        brush.TileMode = TileMode.FlipX;
        using var mirrored = Render(brush);
        await Assert.That(repeated.GetPixel(SecondTileSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(mirrored.GetPixel(SecondTileSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Group transforms normalize into the tile and group and brush alpha compose.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupAndBrushTransformsAndOpacityCompose()
    {
        var group = Source();
        group.Transform = new TranslateTransform(Shift, Shift);
        group.Opacity = HalfOpacity;
        ImageBrush brush = new(new DrawingImage(group)) { Opacity = HalfOpacity, Transform = new TranslateTransform(Shift, 0) };
        using var bitmap = Render(brush);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(bitmap.GetPixel(TranslatedSample, CenterSample).Alpha).IsEqualTo(QuarterAlpha);
        await Assert.That(bitmap.GetPixel(TranslatedSample, CenterSample).Red).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Missing and empty content produce transparent paint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyDrawingAreTransparent()
    {
        using var missing = Render(new());
        using var empty = Render(new(new DrawingImage(new DrawingGroup())));
        await Assert.That(missing.GetPixel(LeftSample, CenterSample).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(empty.GetPixel(RightSample, CenterSample).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>Both drawing and brush cycles fail and leave subsequent playback usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCyclesRejectAndRendererRecovers()
    {
        DrawingGroup cycle = new();
        cycle.Children.Add(cycle);
        ImageBrush recursive = new();
        recursive.ImageSource = new DrawingImage(new GeometryDrawing(recursive, null, new RectangleGeometry(new Rect(0, 0, TileSize, TileSize))));
        using SKBitmap bitmap = new(OutputSize, TileSize);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        var saved = canvas.SaveCount;
        await Assert.That(() => renderer.Render(Record(new(new DrawingImage(cycle))), canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(() => renderer.Render(Record(recursive), canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(Record(new(new DrawingImage(Source()))), canvas);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Rejects aggregate nested tile allocation and restores the budget afterward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTileBudgetRejectsAndRecovers()
    {
        Brush content = Brushes.Red;
        for (var depth = 0; depth < OverBudgetDepth; depth++)
        {
            content = new ImageBrush(new DrawingImage(new GeometryDrawing(content, null, new RectangleGeometry(new Rect(0, 0, MaximumTileSize, MaximumTileSize)))))
            {
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new(0, 0, MaximumTileSize, MaximumTileSize),
            };
        }

        var oversized = (ImageBrush)content;
        await Assert.That(() =>
        {
            using var rejected = Render(oversized);
        }).Throws<NotSupportedException>();
        using var recovered = Render(new(new DrawingImage(Source())));
        await Assert.That(recovered.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Retained mutations are reflected on the next playback without decoding a bitmap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveDrawingMutationChangesPixelsAndBounds()
    {
        var group = Source();
        DrawingImage image = new(group);
        ImageBrush brush = new(image);
        using var before = Render(brush);
        ((GeometryDrawing)group.Children[0]).Brush = Brushes.Green;
        using var after = Render(brush);
        await Assert.That(before.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(after.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Green);
        await Assert.That(image.Width).IsEqualTo((double)OutputSize);
        await Assert.That(image.Height).IsEqualTo((double)TileSize);
        image.Drawing = null;
        using var cleared = Render(brush);
        await Assert.That(cleared.GetPixel(LeftSample, CenterSample).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>Creates adjacent red and blue rectangles with a nonzero origin.</summary>
    /// <returns>The live retained drawing.</returns>
    private static DrawingGroup Source()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(SourceX, SourceY, TileSize, TileSize))));
        group.Children.Add(new GeometryDrawing(Brushes.Blue, null, new RectangleGeometry(new Rect(SourceX + TileSize, SourceY, TileSize, TileSize))));
        return group;
    }

    /// <summary>Records brush playback without evaluating recursive resource bounds.</summary>
    /// <param name="brush">The drawing brush.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The retained visual.</returns>
    private static DrawingVisual Record(ImageBrush brush, int height = TileSize)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawRectangle(brush, null, new(0, 0, OutputSize, height));
        return visual;
    }

    /// <summary>Renders a drawing brush into owned pixels.</summary>
    /// <param name="brush">The drawing brush.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The owned bitmap.</returns>
    private static SKBitmap Render(ImageBrush brush, int height = TileSize)
    {
        SKBitmap bitmap = new(OutputSize, height);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(Record(brush, height), canvas);
        return bitmap;
    }
}
