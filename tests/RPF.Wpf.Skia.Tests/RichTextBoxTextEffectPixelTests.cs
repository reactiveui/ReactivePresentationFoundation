// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks rich-text effects against independently recorded Skia drawing commands.</summary>
[NotInParallel]
public sealed class RichTextBoxTextEffectPixelTests
{
    /// <summary>The offscreen bitmap width.</summary>
    private const int Width = 280;

    /// <summary>The offscreen bitmap height.</summary>
    private const int Height = 130;

    /// <summary>The shared font size.</summary>
    private const double FontSize = 30;

    /// <summary>The document viewport inset.</summary>
    private const double Inset = 1;

    /// <summary>The automatic document line-height multiplier.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>The first run's text position after opening paragraph and run symbols.</summary>
    private const int FirstTextPosition = 2;

    /// <summary>The scrolled variant's vertical viewport displacement.</summary>
    private const double ScrollOffset = 13;

    /// <summary>The requested face for actual and expected text.</summary>
    private const string FontName = "Arial";

    /// <summary>The process-wide measurement backend to restore.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the actual Skia measurement backend.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the previous measurement backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Keeps clips and transforms local to each aligned line, before the outer line translation.</summary>
    /// <param name="scrollOffset">The document's vertical scroll offset.</param>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(ScrollOffset)]
    public async Task EffectClipsAndScalingUseEachRightAlignedLinesLocalFrame(double scrollOffset)
    {
        const string Line = "MW";
        const string Source = "MW\nMW\nMW\nMW";
        const int LineCount = 4;
        const double ScaleX = 0.8;
        const double ScaleY = 1.1;
        const double ClipWidth = 29;
        const double ClipHeight = 26;
        var scale = new ScaleTransform(ScaleX, ScaleY);
        var clip = new RectangleGeometry(new(0, 0, ClipWidth, ClipHeight));
        var run = new Documents.Run(Source)
        {
            TextEffects = [new TextEffect(scale, Brushes.Blue, clip, FirstTextPosition, Source.Length)],
        };
        var editor = Create(new(run) { TextAlignment = TextAlignment.Right });
        editor.ScrollToVerticalOffset(scrollOffset);
        var formatted = Format(Line, Brushes.Blue);
        var lineX = Width - Inset - formatted.Width;
        var lineHeight = Math.Max(FontSize * LineHeightRatio, formatted.Height);

        using var actual = Render(editor);
        using var expected = RenderExpected(drawing =>
        {
            for (var line = 0; line < LineCount; line++)
            {
                drawing.PushTransform(new TranslateTransform(lineX, Inset + (line * lineHeight) - scrollOffset));
                drawing.PushTransform(scale);
                drawing.PushClip(clip);
                drawing.DrawText(formatted, new(0, 0));
                drawing.Pop();
                drawing.Pop();
                drawing.Pop();
            }
        });

        await Assert.That(editor.VerticalOffset).IsEqualTo(scrollOffset);
        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Composes each transform before its clip and retains the last nonnull foreground.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task OrderedEffectsComposeScaleTranslationClipsAndForeground()
    {
        const string Source = "MW";
        const double ScaleX = 1.2;
        const double ScaleY = 0.9;
        const double OffsetX = 17;
        const double OffsetY = 6;
        const double FirstClipWidth = 70;
        const double SecondClipWidth = 32;
        var scale = new ScaleTransform(ScaleX, ScaleY);
        var translate = new TranslateTransform(OffsetX, OffsetY);
        var firstClip = new RectangleGeometry(new(0, 0, FirstClipWidth, Height));
        var secondClip = new RectangleGeometry(new(0, 0, SecondClipWidth, Height));
        var run = new Documents.Run(Source)
        {
            TextEffects =
            [
                new TextEffect(scale, Brushes.Red, firstClip, FirstTextPosition, Source.Length),
                new TextEffect(translate, Brushes.Blue, secondClip, FirstTextPosition, Source.Length),
                new TextEffect(null, null, null, FirstTextPosition, Source.Length),
            ],
        };
        var editor = Create(new(run));

        using var actual = Render(editor);
        using var expected = RenderExpected(drawing =>
        {
            drawing.PushTransform(new TranslateTransform(Inset, Inset));
            drawing.PushTransform(scale);
            drawing.PushClip(firstClip);
            drawing.PushTransform(translate);
            drawing.PushClip(secondClip);
            drawing.DrawText(Format(Source, Brushes.Blue), new(0, 0));
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Uses absolute document symbols for each leaf and ignores ancestor effect collections.</summary>
    /// <returns>The asynchronous pixel assertions.</returns>
    [Test]
    public async Task LeafEffectsUseGlobalDocumentPositionsWithoutAncestorInheritance()
    {
        const string First = "A";
        const string Second = "W";
        const int SecondTextPosition = 5;
        const int AllSymbols = 100;
        const double AncestorOffset = 90;
        var firstRun = new Documents.Run(First)
        {
            TextEffects = [new TextEffect(null, Brushes.Red, null, FirstTextPosition, First.Length)],
        };
        var secondRun = new Documents.Run(Second)
        {
            TextEffects = [new TextEffect(null, Brushes.Blue, null, SecondTextPosition, Second.Length)],
        };
        var paragraph = new Documents.Paragraph(firstRun)
        {
            TextEffects = [new TextEffect(new TranslateTransform(AncestorOffset, 0), Brushes.Green, null, 0, AllSymbols)],
        };
        paragraph.Inlines.Add(secondRun);
        var editor = Create(paragraph);
        editor.Document.TextEffects = [new TextEffect(null, Brushes.Green, null, 0, AllSymbols)];
        var firstAdvance = Format(First, Brushes.Black).Width;

        using var actual = Render(editor);
        using var expected = RenderExpected(drawing =>
        {
            drawing.PushTransform(new TranslateTransform(Inset, Inset));
            drawing.DrawText(Format(First, Brushes.Red), new(0, 0));
            drawing.DrawText(Format(Second, Brushes.Blue), new(firstAdvance, 0));
            drawing.Pop();
        });

        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(secondRun.ContentStart)).IsEqualTo(SecondTextPosition);
        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Moves and recolors glyphs while their original background and underline stay in place.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task GlyphEffectsLeaveRunBackgroundAndUnderlineAtOriginalGeometry()
    {
        const string Source = "M";
        const double OffsetX = 26;
        const double OffsetY = 7;
        var translate = new TranslateTransform(OffsetX, OffsetY);
        var run = new Documents.Run(Source)
        {
            Background = Brushes.Yellow,
            TextDecorations = TextDecorations.Underline,
            TextEffects = [new TextEffect(translate, Brushes.Red, null, FirstTextPosition, Source.Length)],
        };
        var editor = Create(new(run));
        var formatted = Format(Source, Brushes.Red);
        var lineHeight = Math.Max(FontSize * LineHeightRatio, formatted.Height);

        using var actual = Render(editor);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawRectangle(Brushes.Yellow, null, new(Inset, Inset, formatted.Width, lineHeight));
            drawing.DrawRectangle(Brushes.Black, null, new(Inset, Inset + lineHeight - 1, formatted.Width, 1));
            drawing.PushTransform(new TranslateTransform(Inset, Inset));
            drawing.PushTransform(translate);
            drawing.DrawText(formatted, new(0, 0));
            drawing.Pop();
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Rerenders mutated foreground, transform and geometry resources without replacing the editor.</summary>
    /// <returns>The asynchronous pixel assertions.</returns>
    [Test]
    public async Task MutableEffectResourcesRefreshTheExistingEditorsPixels()
    {
        const string Source = "MW";
        const double InitialOffset = 7;
        const double ChangedOffset = 31;
        const double ChangedClipWidth = 23;
        var foreground = new SolidColorBrush(Colors.Red);
        var translate = new TranslateTransform(InitialOffset, 0);
        var clip = new RectangleGeometry(new(0, 0, Width, Height));
        var run = new Documents.Run(Source)
        {
            TextEffects = [new TextEffect(translate, foreground, clip, FirstTextPosition, Source.Length)],
        };
        var editor = Create(new(run));
        using var before = Render(editor);
        using var expectedBefore = RenderExpected(drawing => DrawEffect(drawing, Brushes.Red));
        await AssertBitmapsEqual(before, expectedBefore);

        foreground.Color = Colors.Blue;
        translate.X = ChangedOffset;
        clip.Rect = new(0, 0, ChangedClipWidth, Height);

        using var after = Render(editor);
        using var expectedAfter = RenderExpected(drawing => DrawEffect(drawing, Brushes.Blue));
        await AssertBitmapsEqual(after, expectedAfter);

        void DrawEffect(
            DrawingContext drawing,
            Brush brush)
        {
            drawing.PushTransform(new TranslateTransform(Inset, Inset));
            drawing.PushTransform(translate);
            drawing.PushClip(clip);
            drawing.DrawText(Format(Source, brush), new(0, 0));
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        }
    }

    /// <summary>Creates a fully arranged editor using the common actual font and viewport.</summary>
    /// <param name="paragraph">The document paragraph.</param>
    /// <returns>The arranged editor.</returns>
    private static Controls.RichTextBox Create(Documents.Paragraph paragraph)
    {
        var editor = new Controls.RichTextBox(new(paragraph))
        {
            FontFamily = new(FontName),
            FontSize = FontSize,
            Foreground = Brushes.Black,
            HorizontalScrollBarVisibility = Controls.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Controls.ScrollBarVisibility.Hidden,
        };
        editor.Measure(new(Width, Height));
        editor.Arrange(new(0, 0, Width, Height));
        return editor;
    }

    /// <summary>Creates a text descriptor independently of rich-text layout.</summary>
    /// <param name="text">The text to format.</param>
    /// <param name="foreground">The glyph brush.</param>
    /// <returns>The expected drawing descriptor.</returns>
    private static FormattedText Format(string text, Brush foreground) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(FontName), FontSize, foreground);

    /// <summary>Rasterizes an actual editor through the production visual renderer.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The offscreen raster.</returns>
    private static SKBitmap Render(Controls.RichTextBox editor)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(editor, canvas);
        return bitmap;
    }

    /// <summary>Draws independent editor chrome, viewport and expected content.</summary>
    /// <param name="record">The independent content drawing commands.</param>
    /// <returns>The expected offscreen raster.</returns>
    private static SKBitmap RenderExpected(Action<DrawingContext> record)
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            var borderBrush = new SolidColorBrush(Color.Parse("#ABADB3"));
            const double HalfStroke = Inset / 2;
            drawing.DrawRectangle(null, new(borderBrush, Inset), new(HalfStroke, HalfStroke, Width - Inset, Height - Inset));
            drawing.DrawRectangle(Brushes.White, null, new(Inset, Inset, Width - Inset - Inset, Height - Inset - Inset));
            drawing.PushClip(new RectangleGeometry(new(Inset, Inset, Width - Inset - Inset, Height - Inset - Inset)));
            record(drawing);
            drawing.Pop();
        }

        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Compares every pixel with the independently recorded expectation.</summary>
    /// <param name="actual">The editor raster.</param>
    /// <param name="expected">The expected drawing raster.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertBitmapsEqual(SKBitmap actual, SKBitmap expected)
    {
        var differingPixels = 0;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (actual.GetPixel(x, y) != expected.GetPixel(x, y))
                {
                    differingPixels++;
                }
            }
        }

        await Assert.That(differingPixels).IsEqualTo(0);
    }
}
