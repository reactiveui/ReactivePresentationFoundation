// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises bitmap cache brushes through production pixel playback.</summary>
public sealed class BitmapCacheBrushRenderingTests
{
    /// <summary>The output width.</summary>
    private const int Width = 16;

    /// <summary>The output and source height, and source half width.</summary>
    private const int Height = 8;

    /// <summary>The source ink horizontal origin.</summary>
    private const int SourceX = 20;

    /// <summary>The source ink vertical origin.</summary>
    private const int SourceY = 30;

    /// <summary>The left interior pixel.</summary>
    private const int Left = 2;

    /// <summary>The right interior pixel.</summary>
    private const int Right = 13;

    /// <summary>The interior scanline.</summary>
    private const int Middle = 4;

    /// <summary>The destination and descendant displacement.</summary>
    private const int Shift = 4;

    /// <summary>The pixel inside the blue half of the zero-anchored destination.</summary>
    private const int AnchoredBlue = 9;

    /// <summary>The descendant opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The expected half-opacity alpha.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The transparent alpha channel.</summary>
    private const byte ClearAlpha = 0;

    /// <summary>The maximum cache raster edge.</summary>
    private const int MaximumEdge = 2048;

    /// <summary>The first depth exceeding four maximum-size active cache allocations.</summary>
    private const int OverBudgetDepth = 5;

    /// <summary>The first nesting depth exceeding the shared brush recursion limit.</summary>
    private const int OverDepthLimit = 65;

    /// <summary>The source width producing a half-pixel rounded cache edge.</summary>
    private const int FractionalSourceWidth = 3;

    /// <summary>The number of normalized periods in the repetition output.</summary>
    private const int RepeatPeriods = 2;

    /// <summary>Tests native default repetition beyond the first normalized cache period.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CacheRepeatsAtTheZeroAnchoredPeriod()
    {
        using SKBitmap bitmap = new(Width * RepeatPeriods, Height);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        var visual = Record(new(Source()), new(Width, 0, Width, Height));
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(bitmap.GetPixel(Width + Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Width + Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Null settings borrow the target policy and explicit settings override it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetCacheModeSuppliesOnlyTheFallback()
    {
        var target = new PaintedElement { CacheMode = new BitmapCache(0) };
        BitmapCacheBrush brush = new(target) { AutoLayoutContent = false };
        using var disabled = Render(brush);
        brush.BitmapCache = new();
        using var explicitCache = Render(brush);
        brush.BitmapCache = null;
        ((BitmapCache)target.CacheMode).RenderAtScale = 1;
        using var inherited = Render(brush);
        await Assert.That(disabled.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(explicitCache.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(inherited.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Rounding cache dimensions preserves partial edge coverage instead of stretching ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FractionalScaleRetainsRoundedSurfacePadding()
    {
        DrawingVisual target = new();
        using (var context = target.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, FractionalSourceWidth, Height));
        }

        using var bitmap = Render(new(target) { BitmapCache = new(HalfOpacity) });
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Right, Middle).Alpha).IsGreaterThan(ClearAlpha);
        await Assert.That(bitmap.GetPixel(Right, Middle).Alpha).IsLessThan(byte.MaxValue);
    }

    /// <summary>Disabled and unrepresentable resolutions skip pending user drawing callbacks.</summary>
    /// <param name="scale">The disabled or unrepresentable scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-1.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task DisabledScaleSkipsPendingRender(double scale)
    {
        using var bitmap = Render(new(new UnrenderableElement()) { BitmapCache = new(scale), AutoLayoutContent = false });
        await Assert.That(bitmap.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>Null settings use the default cache and normalize nonzero source ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCacheNormalizesSourceInk()
    {
        using var bitmap = Render(new(Source()));
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Missing and inkless targets produce transparent paint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyTargetsAreTransparent()
    {
        using var missing = Render(new());
        using var empty = Render(new(new DrawingVisual()) { BitmapCache = new() });
        await Assert.That(missing.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(empty.GetPixel(Right, Middle).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>Destination origin clips paint but does not translate the cached-image mapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonzeroDestinationKeepsZeroAnchoredMapping()
    {
        using var bitmap = Render(new(Source()), new(Shift, 0, Width, Height));
        await Assert.That(bitmap.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(bitmap.GetPixel(AnchoredBlue, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Resolution changes leave both halves in the same logical positions.</summary>
    /// <param name="scale">The positive cache resolution multiplier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.5)]
    [Arguments(1.0)]
    [Arguments(2.0)]
    public async Task PositiveScalePreservesLogicalGeometry(double scale)
    {
        using var bitmap = Render(new(Source()) { BitmapCache = new(scale) });
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Nonpositive cache scales suppress paint.</summary>
    /// <param name="scale">The disabled cache resolution multiplier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-1.0)]
    public async Task NonpositiveScaleIsTransparent(double scale)
    {
        using var bitmap = Render(new(Source()) { BitmapCache = new(scale) });
        await Assert.That(bitmap.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(bitmap.GetPixel(Right, Middle).Alpha).IsEqualTo(ClearAlpha);
    }

    /// <summary>The target root's arrangement, opacity and clip do not affect its cached content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootOffsetOpacityAndClipAreBypassed()
    {
        PaintedElement target = new()
        {
            Opacity = 0,
            ClipToBounds = true,
            Clip = new EllipseGeometry(new(Shift, Shift), Shift, Shift),
        };
        target.Measure(new(Shift, Shift));
        target.Arrange(new(SourceX, SourceY, Shift, Shift));
        using var bitmap = Render(new(target) { AutoLayoutContent = false });
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Root content and ordinary children render together, preserving descendant opacity and clip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootContentAndDescendantPropertiesArePreserved()
    {
        PaintedElement root = new();
        PaintedElement child = new() { Opacity = HalfOpacity, ClipToBounds = true, Paint = Brushes.Lime };
        child.Measure(new(Shift, Height));
        child.Arrange(new(Shift, 0, Shift, Height));
        root.Add(child);
        using var bitmap = Render(new(root) { AutoLayoutContent = false });
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
        var composite = bitmap.GetPixel(Shift + Left, Middle);
        await Assert.That(composite.Green).IsEqualTo(HalfAlpha);
        await Assert.That(composite.Alpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Existing retained commands observe source, settings and target replacement mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedPlaybackObservesLiveMutations()
    {
        var target = Source();
        BitmapCache cache = new();
        BitmapCacheBrush brush = new(target) { BitmapCache = cache };
        var retained = Record(brush);
        using var before = RenderVisual(retained);
        using (var context = target.RenderOpen())
        {
            context.DrawRectangle(Brushes.Lime, null, new(SourceX, SourceY, Width, Height));
        }

        using var changed = RenderVisual(retained);
        cache.RenderAtScale = 0;
        using var disabled = RenderVisual(retained);
        cache.RenderAtScale = 1;
        brush.Target = Source();
        using var replaced = RenderVisual(retained);
        await Assert.That(before.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
        await Assert.That(changed.GetPixel(Left, Middle)).IsEqualTo(SKColors.Lime);
        await Assert.That(disabled.GetPixel(Left, Middle).Alpha).IsEqualTo(ClearAlpha);
        await Assert.That(replaced.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Brush cycles unwind canvas state and allow reuse of the same renderer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CyclicBrushRejectsAndRendererRecovers()
    {
        BitmapCacheBrush recursive = new();
        recursive.Target = Record(recursive);
        using SKBitmap bitmap = new(Width, Height);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        var saved = canvas.SaveCount;
        await Assert.That(() => renderer.Render(Record(recursive), canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(Record(new(Source())), canvas);
        await Assert.That(bitmap.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Nested allocations cannot exceed the shared aggregate pixel budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AggregateBudgetRejectsAndRecovers()
    {
        var brush = Nested(OverBudgetDepth, MaximumEdge);
        await Assert.That(() =>
        {
            using var rejected = Render(brush);
        }).Throws<NotSupportedException>();
        using var recovered = Render(new(Source()));
        await Assert.That(recovered.GetPixel(Left, Middle)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Small caches still obey the shared brush recursion guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DepthGuardRejectsAndRecovers()
    {
        var brush = Nested(OverDepthLimit, Height);
        await Assert.That(() =>
        {
            using var rejected = Render(brush);
        }).Throws<NotSupportedException>();
        using var recovered = Render(new(Source()));
        await Assert.That(recovered.GetPixel(Right, Middle)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Creates nested square cache sources.</summary>
    /// <param name="depth">The number of cache brushes.</param>
    /// <param name="edge">The source edge length.</param>
    /// <returns>The outer cache brush.</returns>
    private static BitmapCacheBrush Nested(int depth, int edge)
    {
        Brush content = Brushes.Red;
        for (var index = 0; index < depth; index++)
        {
            DrawingVisual source = new();
            using (var context = source.RenderOpen())
            {
                context.DrawRectangle(content, null, new(0, 0, edge, edge));
            }

            content = new BitmapCacheBrush(source);
        }

        return (BitmapCacheBrush)content;
    }

    /// <summary>Creates nonzero ink with two clearly separated interior colors.</summary>
    /// <returns>The live source.</returns>
    private static DrawingVisual Source()
    {
        DrawingVisual source = new();
        using var context = source.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(SourceX, SourceY, Height, Height));
        context.DrawRectangle(Brushes.Blue, null, new(SourceX + Height, SourceY, Height, Height));
        return source;
    }

    /// <summary>Records a brush without evaluating its source bounds.</summary>
    /// <param name="brush">The live brush.</param>
    /// <param name="destination">The optional destination rectangle.</param>
    /// <returns>The retained visual.</returns>
    private static DrawingVisual Record(BitmapCacheBrush brush, Rect? destination = null)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawRectangle(brush, null, destination ?? new(0, 0, Width, Height));
        return visual;
    }

    /// <summary>Renders a brush into owned pixels.</summary>
    /// <param name="brush">The live brush.</param>
    /// <param name="destination">The optional destination rectangle.</param>
    /// <returns>The owned output.</returns>
    private static SKBitmap Render(BitmapCacheBrush brush, Rect? destination = null) => RenderVisual(Record(brush, destination));

    /// <summary>Plays retained content through the production renderer.</summary>
    /// <param name="visual">The retained commands.</param>
    /// <returns>The owned output.</returns>
    private static SKBitmap RenderVisual(DrawingVisual visual)
    {
        SKBitmap bitmap = new(Width, Height);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Paints known ink independently of arrangement and permits normal visual children.</summary>
    private sealed class PaintedElement : UIElement
    {
        /// <summary>Gets or sets an optional single-color replacement.</summary>
        public Brush? Paint { get; set; }

        /// <summary>Attaches an ordinary child.</summary>
        /// <param name="child">The unparented child.</param>
        public void Add(Visual child) => AttachVisual(child);

        /// <inheritdoc/>
        public override void RenderDrawing(DrawingContext context)
        {
            base.RenderDrawing(context);
            context.DrawRectangle(Paint ?? Brushes.Red, null, new(0, 0, Height, Height));
            context.DrawRectangle(Paint ?? Brushes.Blue, null, new(Height, 0, Height, Height));
        }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => availableSize;
    }

    /// <summary>Detects unnecessary content recording for disabled cache scales.</summary>
    private sealed class UnrenderableElement : UIElement
    {
        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext) => throw new InvalidOperationException("Disabled cache scales must not record content.");
    }
}
