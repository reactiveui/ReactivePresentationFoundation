// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks symbol-based rich-text effects with a contextual measurement backend.</summary>
[NotInParallel]
public sealed partial class RichTextBoxTextEffectRenderingTests
{
    /// <summary>The exact ordinary character advance.</summary>
    private const double FontSize = 12;

    /// <summary>The arranged editor extent.</summary>
    private const double Extent = 120;

    /// <summary>The editor document inset, which is the border of the template.</summary>
    private const double Inset = RichTextBoxTestViews.TemplateBorder;

    /// <summary>The first text position after the paragraph and run opening symbols.</summary>
    private const int FirstTextStart = 2;

    /// <summary>The first text position inside a nested span.</summary>
    private const int NestedTextStart = 3;

    /// <summary>The character count of the contextual pair.</summary>
    private const int PairCount = 2;

    /// <summary>The fragment count of three distinct active effect sets.</summary>
    private const int ThreeFragments = 3;

    /// <summary>The contextual advance of an unsplit AV pair.</summary>
    private const double PairWidth = 15;

    /// <summary>The contextual advance of the pair's first cluster.</summary>
    private const double PairFirstWidth = 7;

    /// <summary>The baseline fraction supplied by the backend.</summary>
    private const double BaselineRatio = 0.75;

    /// <summary>A range spanning all symbols in small fixtures.</summary>
    private const int AllSymbols = 100;

    /// <summary>The horizontal effect translation.</summary>
    private const double TranslationX = 3;

    /// <summary>The vertical effect translation.</summary>
    private const double TranslationY = 5;

    /// <summary>The previously installed global backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The recording backend installed for the current test.</summary>
    private EffectMeasurer? _measurer;

    /// <summary>Installs deterministic contextual measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _measurer = new();
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores the global measurement backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Counts opening symbols independently of the plain editor text projection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstRunStartsAfterParagraphAndRunOpeningSymbols()
    {
        var run = new Run("AB") { TextEffects = [Effect(FirstTextStart, 1, Brushes.Red)] };
        var editor = Create(new(run));
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart)).IsEqualTo(FirstTextStart);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Partitions before both contextual measurement and contextual shaping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PartialRangeSplitsBeforeMeasurementAndShapingAndUpdatesCaretGeometry()
    {
        var editor = Create(new(new Run("AV") { TextEffects = [Effect(FirstTextStart + 1, 1, Brushes.Red)] }));
        var commands = Draw(editor);
        var glyphs = Glyphs(commands);
        var first = editor.GetCharacterRect(0);
        var second = editor.GetCharacterRect(1);
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("V");
        await Assert.That(WorldOrigin(commands, glyphs[1])).IsEqualTo(new(Inset + FontSize, Inset));
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Red);
        await Assert.That(first.Width).IsEqualTo(FontSize);
        await Assert.That(second.X).IsEqualTo(first.X + FontSize);
        await Assert.That(second.Width).IsEqualTo(FontSize);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + FontSize + FontSize);
        await Assert.That(editor.HitTestPosition(new(second.X + 1, second.Y + 1))).IsEqualTo(1);
        await Assert.That(_measurer!.Measured.Contains("AV")).IsFalse();
        await Assert.That(_measurer.Shaped.Contains("AV")).IsFalse();
        await Assert.That(_measurer.Measured.Contains("A")).IsTrue();
        await Assert.That(_measurer.Measured.Contains("V")).IsTrue();
        await Assert.That(_measurer.Shaped.Contains("A")).IsTrue();
        await Assert.That(_measurer.Shaped.Contains("V")).IsTrue();
    }

    /// <summary>An unchanged active set keeps contextual pair measurement intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullRangeKeepsContextualMeasurementAndShapingTogether()
    {
        var editor = Create(new(new Run("AV") { TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Red)] }));
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + PairFirstWidth);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + PairWidth);
        await Assert.That(_measurer!.Measured.Contains("AV")).IsTrue();
        await Assert.That(_measurer.Shaped.Contains("AV")).IsTrue();
    }

    /// <summary>A partition can change wrapping when the original contextual pair would fit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PartitionedPairWrapsUsingItsIndependentAdvances()
    {
        const double ContentWidth = 20;
        var editor = Create(new(new Run("AV") { TextEffects = [Effect(FirstTextStart + 1, 1, Brushes.Red)] }), ContentWidth + Inset + Inset);
        var first = editor.GetCharacterRect(0);
        var second = editor.GetCharacterRect(1);
        var commands = Draw(editor);
        var glyphs = Glyphs(commands);
        await Assert.That(second.X).IsEqualTo(Inset);
        await Assert.That(second.Y).IsEqualTo(first.Bottom);
        await Assert.That(WorldOrigin(commands, glyphs[1])).IsEqualTo(new(Inset, second.Y));
        await Assert.That(editor.HitTestPosition(new(second.X + 1, second.Y + 1))).IsEqualTo(1);
        await Assert.That(_measurer!.Measured.Contains("AV")).IsFalse();
        await Assert.That(_measurer.Shaped.Contains("AV")).IsFalse();
    }

    /// <summary>Applies overlapping effect foregrounds in collection order, ignoring null overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingRangesUseLastNonNullForeground()
    {
        var editor = Create(new(new Run("ABC")
        {
            TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Red), Effect(FirstTextStart + 1, PairCount, Brushes.Blue), Effect(FirstTextStart + 1, 1, null)],
        }));
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(ThreeFragments);
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Ignores empty, structural-only, disjoint and overflowing half-open ranges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonTextAndInactiveRangesKeepContextualPairUnpartitioned()
    {
        const int OverflowCount = 10;
        var editor = Create(new(new Run("AV")
        {
            TextEffects =
            [
                Effect(1, 1, Brushes.Red),
                Effect(FirstTextStart, 0, Brushes.Red),
                Effect(FirstTextStart + PairCount, 1, Brushes.Blue),
                Effect(int.MaxValue - 1, OverflowCount, Brushes.Red),
            ],
        }));
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + PairWidth);
    }

    /// <summary>Creates a mutable foreground effect at an absolute container position.</summary>
    /// <param name="start">The first source symbol.</param>
    /// <param name="count">The source length.</param>
    /// <param name="foreground">The foreground override.</param>
    /// <returns>The effect.</returns>
    private static TextEffect Effect(int start, int count, Brush? foreground) => new(null, foreground, null, start, count);

    /// <summary>Creates and lays out a rich editor with predictable styling.</summary>
    /// <param name="paragraph">The content paragraph.</param>
    /// <param name="width">The editor width including viewport insets.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(Paragraph paragraph, double width = Extent)
    {
        var editor = new RichTextBox(new(paragraph))
        {
            FontSize = FontSize,
            Foreground = Brushes.Green,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Layout(editor, width);
        return editor;
    }

    /// <summary>Measures and arranges an editor.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="width">The available width.</param>
    private static void Layout(RichTextBox editor, double width = Extent)
    {
        editor.Measure(new(width, Extent));
        editor.Arrange(new(0, 0, width, Extent));
    }

    /// <summary>Captures the current retained drawing.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The drawing commands.</returns>
    private static IReadOnlyList<DrawCommand> Draw(RichTextBox editor)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        return [.. drawing.Commands];
    }

    /// <summary>Extracts glyph publications from the editor chrome and state commands.</summary>
    /// <param name="commands">The commands.</param>
    /// <returns>The glyph commands.</returns>
    private static FormattedTextDrawCommand[] Glyphs(IReadOnlyList<DrawCommand> commands) => [.. CommandsOfType<FormattedTextDrawCommand>(commands)];

    /// <summary>Extracts commands without allocating a LINQ pipeline.</summary>
    /// <typeparam name="TCommand">The requested command kind.</typeparam>
    /// <param name="commands">The captured drawing.</param>
    /// <returns>The matching commands.</returns>
    private static List<TCommand> CommandsOfType<TCommand>(IReadOnlyList<DrawCommand> commands)
        where TCommand : DrawCommand
    {
        List<TCommand> matches = [];
        foreach (var command in commands)
        {
            if (command is TCommand match)
            {
                matches.Add(match);
            }
        }

        return matches;
    }

    /// <summary>Reads a glyph's captured solid foreground.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The foreground color.</returns>
    private static Color ColorOf(FormattedTextDrawCommand glyph) => ((SolidColorBrush)glyph.Text.Foreground).Color;

    /// <summary>Records measurement and shaping boundaries, preserving contextual AV behavior.</summary>
    private sealed class EffectMeasurer : ITextShaper, RPF.Media.ITextBaselineProvider, RPF.Media.ITextDecorationMetricsProvider
    {
        /// <summary>Gets measured strings.</summary>
        internal List<string> Measured { get; } = [];

        /// <summary>Gets shaped strings.</summary>
        internal List<string> Shaped { get; } = [];

        /// <summary>Gets the measurement and shaping advance multiplier.</summary>
        internal double Scale { get; init; } = 1;

        /// <summary>Gets or sets a one-shot measurement callback.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets or sets the sole measurement input permitted after a source replacement.</summary>
        internal string? RequiredMeasurementText { get; set; }

        /// <summary>Gets or sets a one-shot shaping callback.</summary>
        internal Action? ShapeCallback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Measured.Add(text);
            if (RequiredMeasurementText is { } required && text != required)
            {
                throw new InvalidOperationException("Detached document text reached measurement after shaping supersession.");
            }

            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new((text == "AV" ? PairWidth : text.Length * fontSize) * Scale, fontSize);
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
            var callback = ShapeCallback;
            ShapeCallback = null;
            callback?.Invoke();
            if (text == "AV")
            {
                return [new(0, 1, 0, PairFirstWidth * Scale, false), new(1, 1, PairFirstWidth * Scale, (PairWidth - PairFirstWidth) * Scale, false)];
            }

            var boundaries = System.Globalization.StringInfo.ParseCombiningCharacters(text);
            var clusters = new TextCluster[boundaries.Length];
            for (var index = 0; index < clusters.Length; index++)
            {
                var end = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
                clusters[index] = new(boundaries[index], end - boundaries[index], boundaries[index] * fontSize * Scale, (end - boundaries[index]) * fontSize * Scale, false);
            }

            return clusters;
        }
    }
}
