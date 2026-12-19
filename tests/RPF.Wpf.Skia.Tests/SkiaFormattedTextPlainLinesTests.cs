// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that single-style text measured and drawn through the glyphs of the Skia measurer takes its sizes and its glyph runs from the formatter line, as restyled text does.</summary>
[NotInParallel]
public sealed class SkiaFormattedTextPlainLinesTests
{
    /// <summary>The em size of the text.</summary>
    private const double FontSize = 20;

    /// <summary>A family with Latin glyphs.</summary>
    private const string Family = "DejaVu Sans";

    /// <summary>The text.</summary>
    private const string Greeting = "Hello world";

    /// <summary>The tolerance of one ideal unit.</summary>
    private const double Tolerance = 1.0 / 300;

    /// <summary>The margin around the rendered text.</summary>
    private const double Inset = 4;

    /// <summary>The width of the rendered bitmap.</summary>
    private const int BitmapWidth = 160;

    /// <summary>The height of the rendered bitmap.</summary>
    private const int BitmapHeight = 40;

    /// <summary>The red value below which a pixel counts as ink: half covered or more.</summary>
    private const int InkRed = 128;

    /// <summary>The pixels an edge of the rendered ink may move against the filled outlines: the glyph origins are rounded to whole pixels and the glyphs are hinted.</summary>
    private const int EdgeSlack = 1;

    /// <summary>The number of frames rendered to warm up and then to measure.</summary>
    private const int RenderCount = 16;

    /// <summary>The previous text measurer.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Registers the Skia text measurer.</summary>
    [Before(Test)]
    public void RegisterMeasurer()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the previous text measurer.</summary>
    [After(Test)]
    public void RestoreMeasurer() => TextServices.Measurer = _previous;

    /// <summary>Plain text has the sizes of the same text with a restyled range, which is drawn from its formatter line, and records the same glyph run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainTextMatchesTheFormatterLineOfRestyledText()
    {
        RequireFamily(Family);
        var plain = Create();
        var restyled = Create();
        restyled.SetForegroundBrush(Brushes.Black);
        using var plainRecorder = new DrawingRecorder();
        plainRecorder.DrawText(plain, new(0, 0));
        using var restyledRecorder = new DrawingRecorder();
        restyledRecorder.DrawText(restyled, new(0, 0));
        var plainTextCommands = Count<FormattedTextDrawCommand>(plainRecorder);
        var plainOutline = FirstGeometry(plainRecorder);
        var restyledOutline = FirstGeometry(restyledRecorder);

        await Assert.That(plainTextCommands).IsEqualTo(0);
        await Assert.That(plainOutline).IsNotNull();
        await Assert.That(plain.Width).IsEqualTo(restyled.Width).Within(Tolerance);
        await Assert.That(plain.Height).IsEqualTo(restyled.Height).Within(Tolerance);
        await Assert.That(plain.Baseline).IsEqualTo(restyled.Baseline).Within(Tolerance);
        await Assert.That(plain.MinWidth).IsEqualTo(restyled.MinWidth).Within(Tolerance);
        await Assert.That(plainOutline!.Value.X).IsEqualTo(restyledOutline!.Value.X).Within(Tolerance);
        await Assert.That(plainOutline.Value.Width).IsEqualTo(restyledOutline.Value.Width).Within(Tolerance);
    }

    /// <summary>Rendered text paints the area of the outlines of its glyph run, which the renderer draws as text of the font file with the glyphs at the origins of their outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderedTextPaintsTheOutlinesOfItsRun()
    {
        RequireFamily(Family);
        var text = Create();
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(Inset, Inset));
        GlyphRun? run = null;
        for (var index = 0; index < recorder.Commands.Count && run is null; index++)
        {
            run = (recorder.Commands[index] as GeometryDrawCommand)?.GlyphRun;
        }

        DrawingVisual drawnText = new();
        using (var context = drawnText.RenderOpen())
        {
            context.DrawText(text, new(Inset, Inset));
        }

        DrawingVisual drawnOutlines = new();
        using (var context = drawnOutlines.RenderOpen())
        {
            context.DrawGeometry(Brushes.Black, null, run!.BuildGeometry());
        }

        using var textBitmap = Render(drawnText);
        using var outlineBitmap = Render(drawnOutlines);
        var textInk = FindInk(textBitmap);
        var outlineInk = FindInk(outlineBitmap);

        await Assert.That(outlineInk.Right).IsGreaterThan(outlineInk.Left);
        await Assert.That(Math.Abs(textInk.Left - outlineInk.Left)).IsLessThanOrEqualTo(EdgeSlack);
        await Assert.That(Math.Abs(textInk.Top - outlineInk.Top)).IsLessThanOrEqualTo(EdgeSlack);
        await Assert.That(Math.Abs(textInk.Right - outlineInk.Right)).IsLessThanOrEqualTo(EdgeSlack);
        await Assert.That(Math.Abs(textInk.Bottom - outlineInk.Bottom)).IsLessThanOrEqualTo(EdgeSlack);
    }

    /// <summary>Rendering a glyph run again allocates no more than rendering a filled rectangle again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderingAGlyphRunAgainAllocatesNoMoreThanAFilledRectangle()
    {
        RequireFamily(Family);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(Create(), new(Inset, Inset));
        GlyphRun? run = null;
        for (var index = 0; index < recorder.Commands.Count && run is null; index++)
        {
            run = (recorder.Commands[index] as GeometryDrawCommand)?.GlyphRun;
        }

        DrawingVisual glyphs = new();
        using (var context = glyphs.RenderOpen())
        {
            context.DrawGlyphRun(Brushes.Black, run!);
        }

        DrawingVisual rectangle = new();
        using (var context = rectangle.RenderOpen())
        {
            context.DrawRectangle(Brushes.Black, null, new(Inset, Inset, BitmapHeight - Inset - Inset, BitmapHeight - Inset - Inset));
        }

        using var bitmap = new SKBitmap(BitmapWidth, BitmapHeight);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();
        var glyphBytes = RenderAllocationBytes(renderer, glyphs, canvas);
        var rectangleBytes = RenderAllocationBytes(renderer, rectangle, canvas);

        await Assert.That(glyphBytes).IsLessThanOrEqualTo(rectangleBytes);
    }

    /// <summary>Measures the managed allocations of rendering a visual again, after warming it up.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The bytes allocated on this thread over the measured frames.</returns>
    private static long RenderAllocationBytes(SkiaVisualRenderer renderer, Visual visual, SKCanvas canvas)
    {
        for (var index = 0; index < RenderCount; index++)
        {
            renderer.Render(visual, canvas);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < RenderCount; index++)
        {
            renderer.Render(visual, canvas);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Finds the pixel box of the ink of a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The left, top, right and bottom pixel of the ink; the right is less than the left when there is none.</returns>
    private static SKRectI FindInk(SKBitmap bitmap)
    {
        var box = new SKRectI(BitmapWidth, BitmapHeight, -1, -1);
        for (var y = 0; y < BitmapHeight; y++)
        {
            for (var x = 0; x < BitmapWidth; x++)
            {
                if (bitmap.GetPixel(x, y).Red >= InkRed)
                {
                    continue;
                }

                box = new(Math.Min(box.Left, x), Math.Min(box.Top, y), Math.Max(box.Right, x), Math.Max(box.Bottom, y));
            }
        }

        return box;
    }

    /// <summary>Renders a visual onto a white bitmap.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The bitmap.</returns>
    private static SKBitmap Render(Visual visual)
    {
        var bitmap = new SKBitmap(BitmapWidth, BitmapHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Counts the commands of a type a recorder holds.</summary>
    /// <typeparam name="T">The command type.</typeparam>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The number of commands.</returns>
    private static int Count<T>(DrawingRecorder recorder)
        where T : DrawCommand
    {
        var count = 0;
        for (var index = 0; index < recorder.Commands.Count; index++)
        {
            if (recorder.Commands[index] is T)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Gets the bounds of the first filled geometry a recorder holds, which is the outline of the first glyph run.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The bounds, or null when the text was recorded otherwise.</returns>
    private static Rect? FirstGeometry(DrawingRecorder recorder)
    {
        for (var index = 0; index < recorder.Commands.Count; index++)
        {
            if (recorder.Commands[index] is GeometryDrawCommand { Brush: not null, Pen: null } command)
            {
                return command.Geometry.Bounds;
            }
        }

        return null;
    }

    /// <summary>Creates the text.</summary>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create() =>
        new(Greeting, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Family), FontSize, Brushes.Black, 1);

    /// <summary>Skips the test when a family is not installed.</summary>
    /// <param name="family">The family.</param>
    private static void RequireFamily(string family)
    {
        using var face = SKTypeface.FromFamilyName(family);
        if (face is not null && string.Equals(face.FamilyName, family, StringComparison.Ordinal))
        {
            return;
        }

        Skip.Test($"The font family '{family}' is not installed.");
    }
}
