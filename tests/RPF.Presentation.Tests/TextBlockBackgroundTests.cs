// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks host fills and captured character backgrounds in retained text drawing.</summary>
[NotInParallel]
public sealed partial class TextBlockBackgroundTests
{
    /// <summary>The test em size and deterministic single-character advance.</summary>
    private const double FontSize = 10;

    /// <summary>The ordinary test viewport width.</summary>
    private const double Width = 100;

    /// <summary>The ordinary test viewport height.</summary>
    private const double Height = 80;

    /// <summary>The background and text commands emitted for one visible range.</summary>
    private const int CommandsPerRange = 2;

    /// <summary>The previous process-wide backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs predictable advances, heights and baselines.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BackgroundMeasurer();
    }

    /// <summary>Restores the previous process-wide backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Registers the canonical owner, null default and render-only metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostBackgroundUsesTextElementPropertyWithRenderMetadata()
    {
        var target = new TextBlock { Text = "A", FontSize = FontSize };
        var metadata = (FrameworkPropertyMetadata)TextBlock.BackgroundProperty.GetMetadata(typeof(TextBlock));
        await Assert.That(TextBlock.BackgroundProperty).IsEqualTo(TextElement.BackgroundProperty);
        await Assert.That(target.Background).IsNull();
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        Layout(target);
        target.Background = Brushes.Green;
        await Assert.That(target.IsMeasureValid).IsTrue();
        var retained = Draw(target);
        await Assert.That(retained.Count).IsEqualTo(1);
        await Assert.That(retained[0]).IsTypeOf<FormattedTextDrawCommand>();
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(CommandsPerRange);
        var fill = (RectangleDrawCommand)commands[0];
        await Assert.That(fill.Brush).IsEqualTo(Brushes.Green);
        await Assert.That(fill.Rect).IsEqualTo(new(0, 0, target.RenderSize.Width, target.RenderSize.Height));
        await Assert.That(commands[1]).IsTypeOf<FormattedTextDrawCommand>();
    }

    /// <summary>Paints the host area even when the text has no drawable fragments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyHostStillPaintsItsEntireRenderSize()
    {
        var target = new TextBlock { FontSize = FontSize, Background = Brushes.Green };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(((RectangleDrawCommand)commands[0]).Rect).IsEqualTo(new(0, 0, target.RenderSize.Width, target.RenderSize.Height));
    }

    /// <summary>Resolves nearest span backgrounds and explicit inner overrides in drawing order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedBackgroundsPaintNearestSpanAndRunOverrides()
    {
        var outer = new Span { Background = Brushes.Blue };
        outer.Inlines.Add(new Run("A"));
        var inner = new Span { Background = Brushes.Yellow };
        inner.Inlines.Add(new Run("B"));
        inner.Inlines.Add(new Run("C") { Background = Brushes.Red });
        outer.Inlines.Add(inner);
        outer.Inlines.Add(new Run("D"));
        var target = new TextBlock(outer) { FontSize = FontSize };
        Layout(target);
        var commands = Draw(target);
        Brush[] brushes = [Brushes.Blue, Brushes.Yellow, Brushes.Red, Brushes.Blue];
        await Assert.That(commands.Count).IsEqualTo(brushes.Length * CommandsPerRange);
        for (var index = 0; index < brushes.Length; index++)
        {
            var fill = (RectangleDrawCommand)commands[index * CommandsPerRange];
            var glyphs = (FormattedTextDrawCommand)commands[(index * CommandsPerRange) + 1];
            await Assert.That(fill.Brush).IsEqualTo(brushes[index]);
            await Assert.That(fill.Pen).IsNull();
            await Assert.That(fill.Rect).IsEqualTo(new(index * FontSize, 0, FontSize, FontSize));
            await Assert.That(glyphs.Origin).IsEqualTo(fill.Rect.TopLeft);
        }
    }

    /// <summary>Keeps unequal background ranges independently positioned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjacentDifferentBackgroundsRemainDistinct()
    {
        const int ExpectedCommands = 4;
        var target = new TextBlock { FontSize = FontSize };
        target.Inlines.Add(new Run("A") { Background = Brushes.Red });
        target.Inlines.Add(new Run("B") { Background = Brushes.Blue });
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(((RectangleDrawCommand)commands[0]).Rect).IsEqualTo(new(0, 0, FontSize, FontSize));
        await Assert.That(((RectangleDrawCommand)commands[2]).Rect).IsEqualTo(new(FontSize, 0, FontSize, FontSize));
        await Assert.That(((FormattedTextDrawCommand)commands[1]).Text.Text).IsEqualTo("A");
        await Assert.That(((FormattedTextDrawCommand)commands[3]).Text.Text).IsEqualTo("B");
    }

    /// <summary>Coalesces equal effective backgrounds without breaking existing contextual advances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualInheritedAndLocalBackgroundsPreserveCoalescedShaping()
    {
        const double PairWidth = 15;
        var span = new Span { Background = Brushes.Red };
        span.Inlines.Add(new Run("A"));
        span.Inlines.Add(new Run("V") { Background = Brushes.Red });
        var target = new TextBlock(span) { FontSize = FontSize };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(CommandsPerRange);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
        await Assert.That(((RectangleDrawCommand)commands[0]).Rect.Width).IsEqualTo(PairWidth);
        await Assert.That(((FormattedTextDrawCommand)commands[1]).Text.Text).IsEqualTo("AV");
    }

    /// <summary>Replaces retained brushes after live inherited changes and local override removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackgroundChangesInvalidateAndReplaceCapturedBrushes()
    {
        var run = new Run("A");
        var span = new Span(run) { Background = Brushes.Red };
        var target = new TextBlock(span) { FontSize = FontSize };
        Layout(target);
        var original = Draw(target);
        span.Background = Brushes.Blue;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(((RectangleDrawCommand)Draw(target)[0]).Brush).IsEqualTo(Brushes.Blue);
        run.Background = Brushes.Yellow;
        Layout(target);
        await Assert.That(((RectangleDrawCommand)Draw(target)[0]).Brush).IsEqualTo(Brushes.Yellow);
        run.Background = null;
        Layout(target);
        await Assert.That(((RectangleDrawCommand)Draw(target)[0]).Brush).IsEqualTo(Brushes.Blue);
        await Assert.That(((RectangleDrawCommand)original[0]).Brush).IsEqualTo(Brushes.Red);
    }

    /// <summary>Retains transparent brushes but omits backgrounds for zero advance text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentBackgroundIsRetainedAndZeroAdvanceIsSkipped()
    {
        const int ExpectedCommands = 3;
        var target = new TextBlock { FontSize = FontSize };
        target.Inlines.Add(new Run("A") { Background = Brushes.Transparent });
        target.Inlines.Add(new Run("\u200B") { Background = Brushes.Red });
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(((RectangleDrawCommand)commands[0]).Brush).IsEqualTo(Brushes.Transparent);
        await Assert.That(commands[2]).IsTypeOf<FormattedTextDrawCommand>();
    }

    /// <summary>Uses the same allocation for measurement and arrangement.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="width">The allocation width.</param>
    private static void Layout(TextBlock target, double width = Width)
    {
        target.Measure(new(width, Height));
        target.Arrange(new(0, 0, width, Height));
    }

    /// <summary>Captures the production drawing sequence.</summary>
    /// <param name="target">The text block.</param>
    /// <returns>The immutable command sequence.</returns>
    private static IReadOnlyList<DrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        return [.. drawing.Commands];
    }

    /// <summary>Provides observable contextual advances and baseline-relative rectangles.</summary>
    private sealed class BackgroundMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            const double PairAdvance = 1.5;
            var width = text == "AV" ? PairAdvance : StringInfo.ParseCombiningCharacters(text.Replace("\u200B", string.Empty, StringComparison.Ordinal)).Length;
            return new(width * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface)
        {
            const double AscentRatio = 0.75;
            return fontSize * AscentRatio;
        }
    }
}
