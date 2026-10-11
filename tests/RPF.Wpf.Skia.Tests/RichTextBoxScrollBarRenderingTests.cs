// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the scroll bar of the template of a RichTextBox and its document clip in raster output.</summary>
[NotInParallel]
public sealed class RichTextBoxScrollBarRenderingTests
{
    /// <summary>The raster control width.</summary>
    private const int ControlWidth = 80;

    /// <summary>The raster control height.</summary>
    private const int ControlHeight = 60;

    /// <summary>The narrow embedded visual width.</summary>
    private const int NarrowChildWidth = 8;

    /// <summary>The embedded width exceeding the viewport.</summary>
    private const int WideChildWidth = 120;

    /// <summary>The embedded height exceeding the viewport.</summary>
    private const int ChildHeight = 200;

    /// <summary>The inset for sampling inside a surface.</summary>
    private const int SampleInset = 6;

    /// <summary>The distance from the end of the track of the sample inside the track.</summary>
    private const int TrackSampleInset = 3;

    /// <summary>The number that splits a length in half.</summary>
    private const double Halves = 2;

    /// <summary>The interior content sample coordinate.</summary>
    private const int ContentSample = 10;

    /// <summary>The expected scrollbar track pixel, which is the background of the scroll bar of the Aero2 theme.</summary>
    private static readonly SKColor TrackColor = new(0xF0, 0xF0, 0xF0);

    /// <summary>The expected scrollbar thumb pixel, which is the thumb of the Aero2 theme.</summary>
    private static readonly SKColor ThumbColor = new(0xCD, 0xCD, 0xCD);

    /// <summary>Shows a track and draggable thumb when overflowing content requests a visible bar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverflowingContentRendersVerticalTrackAndThumb()
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new GeometryTextMeasurer();
            var editor = CreateEditor(new Controls.Border { Width = NarrowChildWidth, Height = ChildHeight, Background = Brushes.Red }, Controls.ScrollBarVisibility.Visible);
            using var bitmap = Render(editor);
            var thumb = Bar(editor).Track!.Thumb!;
            var thumbCenter = thumb.TranslatePoint(new(thumb.RenderSize.Width / Halves, thumb.RenderSize.Height / Halves), editor);
            var trackEnd = TrackEnd(editor);
            var trackPixel = bitmap.GetPixel((int)trackEnd.X, (int)trackEnd.Y);
            var thumbPixel = bitmap.GetPixel((int)thumbCenter.X, (int)thumbCenter.Y);

            await Assert.That(trackPixel).IsEqualTo(TrackColor);
            await Assert.That(thumbPixel).IsEqualTo(ThumbColor);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Clips an oversized embedded visual at the viewport edge before painting the gutter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedEmbeddedVisualIsClippedBeforeVerticalGutter()
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new GeometryTextMeasurer();
            var editor = CreateEditor(new Controls.Border { Width = WideChildWidth, Height = ChildHeight, Background = Brushes.Red }, Controls.ScrollBarVisibility.Visible);
            using var bitmap = Render(editor);
            var contentPixel = bitmap.GetPixel(ContentSample, ContentSample);
            var trackEnd = TrackEnd(editor);
            var gutterPixel = bitmap.GetPixel((int)trackEnd.X, (int)trackEnd.Y);

            await Assert.That(contentPixel).IsEqualTo(SKColors.Red);
            await Assert.That(gutterPixel).IsEqualTo(TrackColor);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Leaves the content area through the edge when the vertical bar is hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenVerticalBarDoesNotReserveOrPaintGutter()
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new GeometryTextMeasurer();
            var editor = CreateEditor(new Controls.Border { Width = WideChildWidth, Height = ChildHeight, Background = Brushes.Red }, Controls.ScrollBarVisibility.Hidden);
            using var bitmap = Render(editor);
            var formerGutterPixel = bitmap.GetPixel(ControlWidth - SampleInset, ControlHeight - SampleInset);

            await Assert.That(formerGutterPixel).IsEqualTo(SKColors.Red);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Gets the vertical scroll bar of the template of the scroll viewer that hosts the document.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The scroll bar.</returns>
    private static Controls.Primitives.ScrollBar Bar(Controls.RichTextBox editor)
    {
        var host = (Controls.ScrollViewer)editor.Template!.FindName("PART_ContentHost", editor)!;
        return (Controls.Primitives.ScrollBar)host.Template!.FindName("PART_VerticalScrollBar", host)!;
    }

    /// <summary>Gets a point inside the track of the vertical scroll bar near its end, in the coordinates of the editor.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The point.</returns>
    private static Point TrackEnd(Controls.RichTextBox editor)
    {
        var track = Bar(editor).Track!;
        return track.TranslatePoint(new(track.RenderSize.Width / Halves, track.RenderSize.Height - TrackSampleInset), editor);
    }

    /// <summary>Creates an overflowing document with one embedded visual.</summary>
    /// <param name="child">The embedded visual.</param>
    /// <param name="visibility">The vertical scrollbar policy.</param>
    /// <returns>The arranged editor.</returns>
    private static Controls.RichTextBox CreateEditor(Controls.Border child, Controls.ScrollBarVisibility visibility)
    {
        var paragraph = new Documents.Paragraph();
        paragraph.Inlines.Add(new Documents.InlineUIContainer(child));
        var editor = new Controls.RichTextBox(new(paragraph))
        {
            VerticalScrollBarVisibility = visibility,
        };
        editor.Measure(new(ControlWidth, ControlHeight));
        editor.Arrange(new(0, 0, ControlWidth, ControlHeight));
        editor.UpdateLayout();
        return editor;
    }

    /// <summary>Renders an arranged editor to a transparent raster surface.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The rendered bitmap, owned by the caller.</returns>
    private static SKBitmap Render(Controls.RichTextBox editor)
    {
        var bitmap = new SKBitmap(ControlWidth, ControlHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(editor, canvas);
        return bitmap;
    }

    /// <summary>Measures text deterministically without loading native fonts.</summary>
    private sealed class GeometryTextMeasurer : ITextShaper
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            var clusters = new List<TextCluster>(text.Length);
            for (var index = 0; index < text.Length; index++)
            {
                clusters.Add(new(index, 1, index * fontSize, fontSize, false));
            }

            return clusters;
        }
    }
}
