// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks symbol-aware text effect partitioning with a deterministic shaping backend.</summary>
[NotInParallel]
public sealed partial class TextBlockTextEffectRenderingTests
{
    /// <summary>The deterministic font size and ordinary character advance.</summary>
    private const double FontSize = 12;

    /// <summary>The fixed layout viewport extent.</summary>
    private const double Extent = 120;

    /// <summary>The baseline fraction supplied by the fixture.</summary>
    private const double BaselineRatio = 0.75;

    /// <summary>The contextual width of the unpartitioned AV pair.</summary>
    private const double PairWidth = 15;

    /// <summary>The first contextual cluster advance.</summary>
    private const double PairFirstWidth = 7;

    /// <summary>The character count and expected fragment count of a partitioned pair.</summary>
    private const int PairCount = 2;

    /// <summary>The expected number of fragments when all three characters have distinct active sets.</summary>
    private const int ThreeFragments = 3;

    /// <summary>The first text symbol inside a Span containing a Run.</summary>
    private const int NestedTextStart = 2;

    /// <summary>A range covering all symbols in the small fixtures.</summary>
    private const int FullContentCount = 10;

    /// <summary>The previously installed process-wide backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The current recording measurement backend.</summary>
    private EffectMeasurer? _measurer;

    /// <summary>Installs exact advances and observable measurement boundaries.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _measurer = new();
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores the process-wide backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Partitions before contextual measurement and shaping, rather than recoloring an already shaped pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PartialRangePartitionsBeforeContextualMeasurementAndShaping()
    {
        var target = new TextBlock { Text = "AV", FontSize = FontSize, TextEffects = [Effect(1, 1, Brushes.Red)] };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("V");
        await Assert.That(glyphs[1].Origin).IsEqualTo(new(FontSize, 0));
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Red);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(FontSize + FontSize);
        await Assert.That(_measurer!.Measured.Contains("AV")).IsFalse();
        await Assert.That(_measurer.Measured.Contains("A")).IsTrue();
        await Assert.That(_measurer.Measured.Contains("V")).IsTrue();
    }

    /// <summary>Preserves contextual shaping when the active effect set does not change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullRangeKeepsContextualPairTogether()
    {
        var target = new TextBlock { Text = "AV", FontSize = FontSize, TextEffects = [Effect(0, PairCount, Brushes.Red)] };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
        await Assert.That(_measurer!.Measured.Contains("AV")).IsTrue();
    }

    /// <summary>Uses half-open ranges and ignores zero-length and disjoint effects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroCountAndOutOfRangeEffectsDoNotPartitionOrPaint()
    {
        const int Outside = 8;
        var target = new TextBlock
        {
            Text = "AV",
            FontSize = FontSize,
            Foreground = Brushes.Green,
            TextEffects = [Effect(0, 0, Brushes.Red), Effect(PairCount, 1, Brushes.Blue), Effect(Outside, 1, Brushes.Red)],
        };
        Layout(target);
        var commands = Draw(target);
        var glyphs = Glyphs(commands);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
    }

    /// <summary>Does not saturate an unchecked overflowing exclusive end into a visible source range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleOverflowingRangeHasNoVisibleGlyphEffect()
    {
        const int OverflowCount = 10;
        var target = new TextBlock
        {
            Text = "AV",
            FontSize = FontSize,
            Foreground = Brushes.Green,
            TextEffects = [Effect(int.MaxValue - 1, OverflowCount, Brushes.Red)],
        };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(ColorOf(Glyphs(commands)[0])).IsEqualTo(Colors.Green);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
    }

    /// <summary>Keeps the last non-null foreground among the effects active at each character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingRangesUseCollectionOrderAndLastNonNullForeground()
    {
        var target = new TextBlock
        {
            Text = "ABC",
            FontSize = FontSize,
            TextEffects = [Effect(0, PairCount, Brushes.Red), Effect(1, PairCount, Brushes.Blue), Effect(1, 1, null)],
        };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(ThreeFragments);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("B");
        await Assert.That(glyphs[2].Text.Text).IsEqualTo("C");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Switches from the host's zero-origin text source to the implicit Run's own symbol-based source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaterializingInlinesChangesTheEffectOwnerAndSourceOrigin()
    {
        var target = new TextBlock { Text = "AB", FontSize = FontSize, Foreground = Brushes.Green, TextEffects = [Effect(0, 1, Brushes.Red)] };
        Layout(target);
        await Assert.That(ColorOf(Glyphs(Draw(target))[0])).IsEqualTo(Colors.Red);
        var run = (Run)target.Inlines[0];
        Layout(target);
        var unaffected = Glyphs(Draw(target));
        await Assert.That(unaffected.Length).IsEqualTo(1);
        await Assert.That(ColorOf(unaffected[0])).IsEqualTo(Colors.Green);
        run.TextEffects = [Effect(1, 1, Brushes.Blue)];
        Layout(target);
        var affected = Glyphs(Draw(target));
        await Assert.That(affected.Length).IsEqualTo(PairCount);
        await Assert.That(affected[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(affected[0])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(affected[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Applies only the immediate Run's own collection using absolute container symbol positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRunUsesAbsoluteSymbolsAndDoesNotConcatenateAncestorEffects()
    {
        var run = new Run("AB") { TextEffects = [Effect(NestedTextStart, 1, Brushes.Blue)] };
        var span = new Span(run) { TextEffects = [Effect(0, FullContentCount, Brushes.Red)] };
        var target = new TextBlock(span) { FontSize = FontSize, Foreground = Brushes.Green, TextEffects = [Effect(0, FullContentCount, Brushes.Red)] };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Creates a foreground effect with an explicit half-open source range.</summary>
    /// <param name="start">The absolute source start.</param>
    /// <param name="count">The source length.</param>
    /// <param name="foreground">The optional overriding foreground.</param>
    /// <returns>The mutable effect.</returns>
    private static TextEffect Effect(int start, int count, Brush? foreground) => new(null, foreground, null, start, count);

    /// <summary>Measures and arranges a block with exact fixture dimensions.</summary>
    /// <param name="target">The block.</param>
    /// <param name="width">The wrapping viewport width.</param>
    private static void Layout(TextBlock target, double width = Extent)
    {
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
    }

    /// <summary>Captures the current retained drawing.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The drawing commands.</returns>
    private static IReadOnlyList<DrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        return [.. drawing.Commands];
    }

    /// <summary>Extracts glyph publications from drawing state and other primitives.</summary>
    /// <param name="commands">The drawing commands.</param>
    /// <returns>The glyph fragments.</returns>
    private static FormattedTextDrawCommand[] Glyphs(IReadOnlyList<DrawCommand> commands)
    {
        var glyphs = new List<FormattedTextDrawCommand>();
        foreach (var command in commands)
        {
            if (command is FormattedTextDrawCommand glyph)
            {
                glyphs.Add(glyph);
            }
        }

        return [.. glyphs];
    }

    /// <summary>Reads a solid foreground without relying on snapshot resource identity.</summary>
    /// <param name="glyph">The glyph publication.</param>
    /// <returns>The solid foreground color.</returns>
    private static Color ColorOf(FormattedTextDrawCommand glyph) => ((SolidColorBrush)glyph.Text.Foreground).Color;

    /// <summary>Records source measurements and shapes AV differently from its isolated characters.</summary>
    private sealed class EffectMeasurer : ITextShaper, RPF.Media.ITextBaselineProvider, RPF.Media.ITextDecorationMetricsProvider
    {
        /// <summary>Gets each source string submitted for measurement.</summary>
        internal List<string> Measured { get; } = [];

        /// <summary>Gets each source string submitted for shaping.</summary>
        internal List<string> Shaped { get; } = [];

        /// <summary>Gets or sets a one-shot measurement callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Measured.Add(text);
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(text == "AV" ? PairWidth : text.Length * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineRatio;

        /// <inheritdoc/>
        public RPF.Media.TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => new(1, 1, -1, 1);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            Shaped.Add(text);
            if (text == "AV")
            {
                return [new(0, 1, 0, PairFirstWidth, false), new(1, 1, PairFirstWidth, PairWidth - PairFirstWidth, false)];
            }

            var clusters = new TextCluster[text.Length];
            for (var index = 0; index < clusters.Length; index++)
            {
                clusters[index] = new(index, 1, index * fontSize, fontSize, false);
            }

            return clusters;
        }
    }
}
