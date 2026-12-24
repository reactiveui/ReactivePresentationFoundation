// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies formatted flow text rendering and hit testing.</summary>
[NotInParallel]
public sealed class RichTextBoxRenderingTests
{
    /// <summary>The requested family used by shaping tests.</summary>
    private const string ArialFamily = "Arial";

    /// <summary>Keeps terminal paragraph text offsets without adding an empty visual line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalParagraphHasOneVisualLine()
    {
        const int FontSize = 24;
        const int Width = 200;
        const int Height = 100;
        const int Inset = 1;
        const double Tolerance = 0.001;
        var previous = TextServices.Measurer;
        try
        {
            var measurer = new SkiaTextMeasurer();
            TextServices.Measurer = measurer;
            var paragraph = new Documents.Paragraph(new Documents.Run("one"))
            {
                FontSize = FontSize,
                TextAlignment = TextAlignment.Right,
            };
            var editor = new Controls.RichTextBox(new(paragraph));
            editor.Measure(new(Width, Height));
            editor.Arrange(new(0, 0, Width, Height));
            var expectedHeight = measurer.Measure("one", FontSize, new("Segoe UI")).Height + Inset + Inset;
            await Assert.That(Math.Abs(editor.DesiredSize.Height - expectedHeight)).IsLessThan(Tolerance);

            // Character rectangles use UTF-16 text offsets, while TextPointer distances include element symbols.
            var length = new Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Length;
            await Assert.That(editor.GetCharacterRect(length).X).IsEqualTo((double)(Width - Inset));
            await Assert.That(editor.HitTestPosition(new(Width - Inset, Inset))).IsLessThan(length);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Rejects non-finite and unrepresentable Skia font sizes.</summary>
    /// <param name="fontSize">The invalid font size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task InvalidFontSizesFailBeforeNativeShaping(double fontSize)
    {
        var measurer = new SkiaTextMeasurer();
        var face = new Typeface(ArialFamily);
        await Assert.That(() => measurer.Measure("text", fontSize, face)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => measurer.Shape("text", fontSize, face)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Justifies wrapped words and hosts an inline visual under the document clip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustifiedWordsAndInlineVisualsUseDocumentGeometry()
    {
        const int FontSize = 24;
        const int Inset = 1;
        const int ChildWidth = 18;
        const int ChildHeight = 14;
        const int CanvasHeight = 110;
        const double Tolerance = 0.001;
        var previous = TextServices.Measurer;
        try
        {
            var measurer = new SkiaTextMeasurer();
            TextServices.Measurer = measurer;
            var face = new Typeface("Segoe UI");
            var lineWidth = measurer.Measure("a b ", FontSize, face).Width;
            var width = lineWidth + Inset + Inset;
            var child = new Controls.Border { Width = ChildWidth, Height = ChildHeight, Background = Brushes.Red };
            var paragraph = new Documents.Paragraph(new Documents.Run("a b c"))
            {
                FontSize = FontSize,
                TextAlignment = TextAlignment.Justify,
            };
            paragraph.Inlines.Add(new Documents.InlineUIContainer(child));
            var editor = new Controls.RichTextBox(new(paragraph));
            editor.Measure(new(width, CanvasHeight));
            var first = editor.GetCharacterRect(0);
            var height = first.Height + Inset;
            editor.Arrange(new(0, 0, width, height));
            var lastOnLine = editor.GetCharacterRect("a ".Length);
            var wrapped = editor.GetCharacterRect("a b ".Length);
            await Assert.That(wrapped.Y).IsGreaterThan(lastOnLine.Y);
            await Assert.That(Math.Abs(lastOnLine.X + lastOnLine.Width - lineWidth - Inset)).IsLessThan(Tolerance);
            await Assert.That(editor.IsAncestorOf(child)).IsTrue();
            var embedded = editor.GetCharacterRect("a b c".Length);
            await Assert.That(child.Bounds.X + Inset).IsEqualTo(embedded.X);
            using var bitmap = new SKBitmap((int)Math.Ceiling(width), CanvasHeight);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            new SkiaVisualRenderer().Render(editor, canvas);
            var outside = bitmap.GetPixel((int)embedded.X + 1, (int)Math.Ceiling(embedded.Y) + ChildHeight - 1);
            await Assert.That(outside.Alpha).IsEqualTo((byte)0);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Normalizes regular font stretch value equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultStretchEqualsOpenTypeNormal()
    {
        const int NormalWidth = 5;
        await Assert.That(default(FontStretch)).IsEqualTo(FontStretches.Normal);
        await Assert.That(FontStretch.FromOpenTypeStretch(NormalWidth)).IsEqualTo(FontStretches.Normal);
    }

    /// <summary>Maps shaped Arabic and supplementary characters to complete UTF-16 clusters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShapingRetainsLogicalUtf16ClusterOffsets()
    {
        const int FontSize = 24;
        const string Arabic = "سلام";
        const string Unicode = "A😀e\u0301";
        var measurer = new SkiaTextMeasurer();
        var face = new Typeface(ArialFamily);
        var arabic = measurer.Shape(Arabic, FontSize, face);
        await Assert.That(arabic.Count).IsLessThan(Arabic.Length);
        await Assert.That(arabic[0].IsRightToLeft).IsTrue();
        await Assert.That(arabic[0].X).IsGreaterThan(arabic[^1].X);
        await Assert.That(measurer.Shape("م", FontSize, face)[0].IsRightToLeft).IsTrue();
        var clusters = measurer.Shape(Unicode, FontSize, face);
        var length = 0;
        foreach (var cluster in clusters)
        {
            length += cluster.Length;
        }

        await Assert.That(length).IsEqualTo(Unicode.Length);
        await Assert.That(clusters[0].Start).IsEqualTo(0);
        await Assert.That(clusters[^1].Start + clusters[^1].Length).IsEqualTo(Unicode.Length);
    }

    /// <summary>Uses installed font variants rather than synthetic styles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldTypefaceChangesMeasuredGlyphWidth()
    {
        const int FontSize = 24;
        var measurer = new SkiaTextMeasurer();
        var regular = new Typeface(ArialFamily);
        var bold = new Typeface(new(ArialFamily), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var normalWidth = measurer.Measure("MMMM text", FontSize, regular).Width;
        var boldWidth = measurer.Measure("MMMM text", FontSize, bold).Width;
        await Assert.That(normalWidth).IsGreaterThan(0);
        await Assert.That(boldWidth).IsNotEqualTo(normalWidth);
    }

    /// <summary>Measures real bold/italic faces and draws the formatting into the glyph runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingAndWrappedHitTestingAgree()
    {
        const int Width = 110;
        const int Height = 110;
        const int FontSize = 20;
        const int Inset = 1;
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            using var font = new ControlledRenderingFont(boldItalic: true);
            var run = new Documents.Run("AAAA AAAA AAAA AAAA AAAA AAAA AAAA")
            {
                FontFamily = font.Family,
                FontSize = FontSize,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.Red,
                Background = new SolidColorBrush(Color.Parse("#FFFF00")),
                TextDecorations = TextDecorations.Underline,
            };
            var paragraph = new Documents.Paragraph(run);
            var editor = new Controls.RichTextBox(new(paragraph));
            editor.Measure(new(Width, Height));
            editor.Arrange(new(0, 0, Width, Height));
            var first = editor.GetCharacterRect(0);
            var later = editor.GetCharacterRect(run.Text.Length - 1);
            await Assert.That(later.Y).IsGreaterThan(first.Y);
            await Assert.That(editor.HitTestPosition(new(first.X, first.Y))).IsEqualTo(0);
            await Assert.That(editor.HitTestPosition(new(Width - Inset, first.Y))).IsLessThan(run.Text.Length);
            using var drawing = new DrawingRecorder();
            var host = (Controls.ScrollViewer)editor.Template!.FindName("PART_ContentHost", editor)!;
            ((UIElement)host.Content).RenderDrawing(drawing);

            // The runs are drawn from the formatter lines of their text, as WPF draws them, so the formatting reaches the glyph runs.
            var runs = new List<GlyphRun>();
            foreach (var command in drawing.Commands)
            {
                if (command is GeometryDrawCommand { GlyphRun: { } glyphs })
                {
                    runs.Add(glyphs);
                }
            }

            await Assert.That(runs.Count).IsGreaterThan(0);
            await Assert.That(runs.Count).IsLessThan(run.Text.Length);
            var face = runs[0].GlyphTypeface;
            await Assert.That(face.Weight == FontWeights.Bold || (face.StyleSimulations & StyleSimulations.BoldSimulation) != 0).IsTrue();
            await Assert.That(face.Style != FontStyles.Normal || (face.StyleSimulations & StyleSimulations.ItalicSimulation) != 0).IsTrue();
            using var bitmap = new SKBitmap(Width, Height);
            using var canvas = new SKCanvas(bitmap);
            new SkiaVisualRenderer().Render(editor, canvas);
            await Assert.That(bitmap.GetPixel(Inset, Inset)).IsEqualTo(SKColors.Yellow);

            // Installed fonts can fit the wrapped document within Height; use one actual line as the scroll viewport.
            var scrollViewport = new Size(Width, first.Height + Inset + Inset);
            await VerifyScrollingGeometryAsync(editor, run.Text.Length - 1, scrollViewport, Inset, FontSize);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Verifies scrolling shifts retained character geometry and invalidates the document view's arrangement.</summary>
    /// <param name="editor">The formatted editor under test.</param>
    /// <param name="offset">The character whose geometry must move.</param>
    /// <param name="viewport">The viewport derived from the installed font's actual line height.</param>
    /// <param name="inset">The content inset excluded from the viewport.</param>
    /// <param name="scrollOffset">The requested vertical displacement.</param>
    /// <returns>The asynchronous geometry and invalidation assertions.</returns>
    private static async Task VerifyScrollingGeometryAsync(Controls.RichTextBox editor, int offset, Size viewport, double inset, double scrollOffset)
    {
        // As in WPF, an element arranged smaller than its desired size keeps that size and is clipped, so the viewport is measured first.
        editor.Measure(viewport);
        editor.Arrange(new(0, 0, viewport.Width, viewport.Height));
        var character = editor.GetCharacterRect(offset);
        var minimumScrollableHeight = character.Bottom - (viewport.Height - inset);
        await Assert.That(minimumScrollableHeight).IsGreaterThanOrEqualTo(scrollOffset);
        var host = (Controls.ScrollViewer)editor.Template!.FindName("PART_ContentHost", editor)!;
        var view = (UIElement)host.Content;
        await Assert.That(view.IsArrangeValid).IsTrue();
        editor.ScrollToVerticalOffset(scrollOffset);
        await Assert.That(editor.VerticalOffset).IsEqualTo(scrollOffset);
        await Assert.That(view.IsArrangeValid).IsFalse();
        await Assert.That(editor.GetCharacterRect(offset).Y).IsEqualTo(character.Y - scrollOffset);
        await Assert.That(editor.GetPositionFromPoint(new(0, 0), false)).IsNull();
    }
}
