// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks TextBlock text effects against independently recorded Skia drawing commands.</summary>
[NotInParallel]
public sealed class TextBlockTextEffectPixelTests
{
    /// <summary>The offscreen bitmap width.</summary>
    private const int Width = 280;

    /// <summary>The offscreen bitmap height.</summary>
    private const int Height = 100;

    /// <summary>The shared font size for actual and expected text.</summary>
    private const double FontSize = 32;

    /// <summary>The requested face used by actual and expected text.</summary>
    private const string FontName = "Arial";

    /// <summary>The previous process-wide text measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the Skia backend used by the offscreen renderer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the shared text measurement backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Applies full-range foregrounds, transforms and clips in collection order.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task PlainTextEffectsUseLastForegroundAndOrderedDrawingScopes()
    {
        const string Source = "MW";
        const double FirstOffsetX = 11;
        const double FirstOffsetY = 4;
        const double SecondOffsetX = 5;
        const double SecondOffsetY = 2;
        const double FirstClipWidth = 132;
        const double SecondClipWidth = 116;
        var firstTransform = new TranslateTransform(FirstOffsetX, FirstOffsetY);
        var secondTransform = new TranslateTransform(SecondOffsetX, SecondOffsetY);
        var firstClip = new RectangleGeometry(new(0, 0, FirstClipWidth, Height));
        var secondClip = new RectangleGeometry(new(0, 0, SecondClipWidth, Height));
        var target = new Controls.TextBlock
        {
            Text = Source,
            FontFamily = new(FontName),
            FontSize = FontSize,
            Foreground = Brushes.Black,
            TextEffects =
            [
                new TextEffect(firstTransform, Brushes.Red, firstClip, 0, Source.Length),
                new TextEffect(secondTransform, Brushes.Blue, secondClip, 0, Source.Length),
            ],
        };
        Layout(target);

        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.PushTransform(firstTransform);
            drawing.PushClip(firstClip);
            drawing.PushTransform(secondTransform);
            drawing.PushClip(secondClip);
            drawing.DrawText(Format(Source, Brushes.Blue), new(0, 0));
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Composes a scale and translation in effect collection order.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task MultipleEffectTransformsComposeInCollectionOrder()
    {
        const string Source = "MW";
        const double ScaleX = 1.45;
        const double ScaleY = 0.8;
        const double OffsetX = 23;
        const double OffsetY = 7;
        var scale = new ScaleTransform(ScaleX, ScaleY);
        var translate = new TranslateTransform(OffsetX, OffsetY);
        var target = PlainText(Source);
        target.TextEffects =
        [
            new TextEffect(scale, null, null, 0, Source.Length),
            new TextEffect(translate, null, null, 0, Source.Length),
        ];
        Layout(target);

        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.PushTransform(scale);
            drawing.PushTransform(translate);
            drawing.DrawText(Format(Source, Brushes.Black), new(0, 0));
            drawing.Pop();
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Keeps the TextBlock background in place while moving only its glyphs.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task TextEffectTransformMovesGlyphsWithoutMovingBackground()
    {
        const string Source = "MW";
        const double OffsetX = 29;
        const double OffsetY = 8;
        var transform = new TranslateTransform(OffsetX, OffsetY);
        var target = PlainText(Source);
        target.Background = Brushes.Yellow;
        target.TextEffects = [new TextEffect(transform, null, null, 0, Source.Length)];
        Layout(target);

        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawRectangle(Brushes.Yellow, null, new(0, 0, Width, Height));
            drawing.PushTransform(transform);
            drawing.DrawText(Format(Source, Brushes.Black), new(0, 0));
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Uses each run's own absolute text-effect positions and ignores host effects on runs.</summary>
    /// <returns>The asynchronous pixel assertion.</returns>
    [Test]
    public async Task ExplicitRunEffectsUsePositionOneAndFourWithoutHostInheritance()
    {
        const string FirstRunText = "A";
        const string SecondRunText = "B";
        const double HostEffectOffsetX = 80;
        const int SecondRunEffectPosition = 4;
        var target = new Controls.TextBlock { FontFamily = new(FontName), FontSize = FontSize, Foreground = Brushes.Black };
        target.TextEffects = [new TextEffect(new TranslateTransform(HostEffectOffsetX, 0), Brushes.Green, null, 1, 1)];
        target.Inlines.Add(new Documents.Run(FirstRunText)
        {
            TextEffects = [new TextEffect(null, Brushes.Blue, null, 1, 1)],
        });
        target.Inlines.Add(new Documents.Run(SecondRunText)
        {
            TextEffects = [new TextEffect(null, Brushes.Red, null, SecondRunEffectPosition, 1)],
        });
        Layout(target);

        var firstRunAdvance = Format(FirstRunText, Brushes.Black).Width;
        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawText(Format(FirstRunText, Brushes.Blue), new(0, 0));
            drawing.DrawText(Format(SecondRunText, Brushes.Red), new(firstRunAdvance, 0));
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>Interprets a run clip in global drawing coordinates at a nonzero glyph origin.</summary>
    /// <returns>The asynchronous pixel assertions.</returns>
    [Test]
    public async Task RunClipUsesGlobalCoordinatesAtItsMeasuredGlyphOrigin()
    {
        const string FirstRunText = "A";
        const string SecondRunText = "W";
        const double ClipWidth = 6;
        const int SecondRunEffectPosition = 4;
        var clip = new RectangleGeometry(new(0, 0, ClipWidth, Height));
        var target = new Controls.TextBlock { FontFamily = new(FontName), FontSize = FontSize, Foreground = Brushes.Black };
        target.Inlines.Add(new Documents.Run(FirstRunText));
        target.Inlines.Add(new Documents.Run(SecondRunText)
        {
            TextEffects = [new TextEffect(null, null, clip, SecondRunEffectPosition, 1)],
        });
        Layout(target);

        var secondRunOrigin = Format(FirstRunText, Brushes.Black).Width;
        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawText(Format(FirstRunText, Brushes.Black), new(0, 0));
            drawing.PushClip(clip);
            drawing.DrawText(Format(SecondRunText, Brushes.Black), new(secondRunOrigin, 0));
            drawing.Pop();
        });

        await AssertBitmapsEqual(actual, expected);
        await Assert.That(secondRunOrigin).IsGreaterThan(clip.Rect.Right);
    }

    /// <summary>Creates a plain-text target with the shared face and foreground.</summary>
    /// <param name="text">The source text.</param>
    /// <returns>The unarranged TextBlock.</returns>
    private static Controls.TextBlock PlainText(string text) => new()
    {
        Text = text,
        FontFamily = new(FontName),
        FontSize = FontSize,
        Foreground = Brushes.Black,
    };

    /// <summary>Creates the expected text descriptor with the actual requested font.</summary>
    /// <param name="text">The text to format.</param>
    /// <param name="foreground">The glyph brush.</param>
    /// <returns>The independently issued drawing descriptor.</returns>
    private static FormattedText Format(string text, Brush foreground) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(FontName), FontSize, foreground);

    /// <summary>Measures and arranges the target to the full offscreen surface.</summary>
    /// <param name="target">The TextBlock.</param>
    private static void Layout(Controls.TextBlock target)
    {
        target.Measure(new(Width, Height));
        target.Arrange(new(0, 0, Width, Height));
    }

    /// <summary>Renders a production visual tree over the known white background.</summary>
    /// <param name="target">The arranged text block.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Controls.TextBlock target)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Records independent DrawingVisual commands and rasterizes them through Skia.</summary>
    /// <param name="record">The expected drawing commands.</param>
    /// <returns>The expected bitmap.</returns>
    private static SKBitmap RenderExpected(Action<DrawingContext> record)
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            record(drawing);
        }

        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Checks the complete output bitmap against the independent expected recording.</summary>
    /// <param name="actual">The TextBlock raster.</param>
    /// <param name="expected">The manual Skia drawing raster.</param>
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
