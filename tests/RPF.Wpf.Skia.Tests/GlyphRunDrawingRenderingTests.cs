// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the bounded glyph outline renderer through retained resource paths.</summary>
public sealed class GlyphRunDrawingRenderingTests
{
    /// <summary>The output raster extent.</summary>
    private const int OutputSize = 32;

    /// <summary>The controlled font rendering size.</summary>
    private const int EmSize = 20;

    /// <summary>The group translation and blank-content case.</summary>
    private const int Shift = 2;

    /// <summary>The baseline horizontal origin.</summary>
    private const int OriginX = 4;

    /// <summary>The brush and group opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The unsupported subnormal font scale.</summary>
    private const double UnsupportedScale = 1E-40;

    /// <summary>The triangle's stable interior horizontal sample.</summary>
    private const int SampleX = 8;

    /// <summary>The triangle's stable interior vertical sample.</summary>
    private const int SampleY = 18;

    /// <summary>Checks live foreground painting through direct, image and brush resources.</summary>
    /// <param name="path">The retained resource path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task PaintsLiveGlyphResources(int path)
    {
        GlyphRunDrawing glyph = new(Brushes.Red, CreateRun());
        DrawingVisual visual = CreateVisual(glyph, path);
        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(SampleX, SampleY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        glyph.ForegroundBrush = Brushes.Blue;
        await Assert.That(invalidations).IsGreaterThan(0);
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(SampleX, SampleY)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Checks baseline placement, brush opacity and transforms, group clipping and opacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComposesGlyphsLikeTheirBuiltGeometry()
    {
        var run = CreateRun();
        LinearGradientBrush brush = new(Colors.Red, Colors.Blue, new Point(0, 0), new Point(1, 0))
        {
            Opacity = HalfOpacity,
            Transform = new TranslateTransform(1, 0),
        };
        using var actual = new SKBitmap(OutputSize, OutputSize);
        using var expected = new SKBitmap(OutputSize, OutputSize);
        using var actualCanvas = new SKCanvas(actual);
        using var expectedCanvas = new SKCanvas(expected);
        actualCanvas.Clear(SKColors.White);
        expectedCanvas.Clear(SKColors.White);
        SkiaVisualRenderer renderer = new();
        renderer.Render(CreateVisual(Wrap(new GlyphRunDrawing(brush, run)), 0), actualCanvas);
        renderer.Render(CreateVisual(Wrap(new GeometryDrawing(brush, null, run.BuildGeometry())), 0), expectedCanvas);
        await Assert.That(actual.Pixels.AsSpan().SequenceEqual(expected.Pixels)).IsTrue();
        await Assert.That(actual.GetPixel(SampleX + Shift, SampleY + Shift)).IsNotEqualTo(SKColors.White);
        await Assert.That(actual.GetPixel(EmSize, SampleY + Shift)).IsEqualTo(SKColors.White);
    }

    /// <summary>Checks absent runs, absent brushes, blank outlines and transparent paint.</summary>
    /// <param name="variant">The invisible content kind.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task InvisibleGlyphContentPreservesCanvas(int variant)
    {
        GlyphRunDrawing glyph = variant switch
        {
            0 => new(Brushes.Red, null),
            1 => new(null, CreateRun()),
            Shift => new(Brushes.Red, CreateRun(0)),
            _ => new(Brushes.Transparent, CreateRun()),
        };
        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        new SkiaVisualRenderer().Render(CreateVisual(glyph, 0), canvas);
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(Array.TrueForAll(bitmap.Pixels, static pixel => pixel == SKColors.White)).IsTrue();
    }

    /// <summary>Checks recursive foregrounds fail before painting preceding siblings.</summary>
    /// <param name="path">Zero for direct recursion, one for fill-only recursion, or two for pen-only recursion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task RejectsRecursiveForegroundBeforePainting(int path)
    {
        GlyphRunDrawing glyph = new(Brushes.Black, CreateRun());
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new(0, 0, OutputSize, OutputSize))));
        group.Children.Add(glyph);
        DrawingVisual visual = CreateVisual(group, 0);
        DrawingBrush recursive = new(glyph);
        Brush foreground = path switch
        {
            0 => recursive,
            1 => new DrawingBrush(new GeometryDrawing(recursive, null, new RectangleGeometry(new(0, 0, OutputSize, OutputSize)))),
            _ => new DrawingBrush(new GeometryDrawing(null, new Pen(recursive, 1), new RectangleGeometry(new(0, 0, OutputSize, OutputSize)))),
        };
        await Assert.That(() => glyph.ForegroundBrush = foreground).ThrowsExactly<InvalidOperationException>();
        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(Array.TrueForAll(bitmap.Pixels, static pixel => pixel == SKColors.White)).IsTrue();
    }

    /// <summary>Checks unsupported outline scales fail before painting preceding siblings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedOutlineBeforePainting()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new(0, 0, OutputSize, OutputSize))));
        group.Children.Add(new GlyphRunDrawing(Brushes.Black, CreateRun(renderingSize: UnsupportedScale)));
        DrawingVisual visual = CreateVisual(group, 0);
        using var bitmap = new SKBitmap(OutputSize, OutputSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).ThrowsExactly<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(Array.TrueForAll(bitmap.Pixels, static pixel => pixel == SKColors.White)).IsTrue();
    }

    /// <summary>Creates an independently generated triangle at a nonzero baseline origin.</summary>
    /// <param name="glyph">The controlled glyph ID, zero for blank.</param>
    /// <param name="renderingSize">The font scale to render.</param>
    /// <returns>The initialized glyph run.</returns>
    private static GlyphRun CreateRun(ushort glyph = 1, double renderingSize = EmSize)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-render-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttf");
        File.WriteAllBytes(path, ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new(new GlyphTypeface(new Uri(path)), 0, false, renderingSize, 1, [glyph], new(OriginX, EmSize), [EmSize], null!, null!, null!, null!, null!, null!);
    }

    /// <summary>Wraps a drawing in a translated, clipped opacity group.</summary>
    /// <param name="drawing">The drawing to wrap.</param>
    /// <returns>The composed group.</returns>
    private static DrawingGroup Wrap(Drawing drawing)
    {
        DrawingGroup group = new()
        {
            Transform = new TranslateTransform(Shift, Shift),
            ClipGeometry = new RectangleGeometry(new(0, 0, EmSize * HalfOpacity, OutputSize)),
            Opacity = HalfOpacity,
        };
        group.Children.Add(drawing);
        return group;
    }

    /// <summary>Retains content directly or in an image or brush at its own bounds.</summary>
    /// <param name="drawing">The live retained drawing.</param>
    /// <param name="path">The resource path.</param>
    /// <returns>The visual retaining the resource.</returns>
    private static DrawingVisual CreateVisual(Drawing drawing, int path)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        if (path == 0)
        {
            context.DrawDrawing(drawing);
        }
        else if (path == 1)
        {
            context.DrawImage(new DrawingImage(drawing), drawing.Bounds);
        }
        else
        {
            context.DrawRectangle(new DrawingBrush(drawing), null, drawing.Bounds);
        }

        return visual;
    }
}
