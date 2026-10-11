// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical decoration metadata, scope composition and font metric formulas.</summary>
[NotInParallel]
public sealed partial class TextBlockDecorationTests
{
    /// <summary>The first contextual glyph cluster advance.</summary>
    private const int PairFirstAdvance = 7;

    /// <summary>The expected number of overlapping decoration strokes.</summary>
    private const int TwoDecorations = 2;

    /// <summary>The retained glyph and first decoration command count.</summary>
    private const int GlyphAndFirstStrokeCount = 2;

    /// <summary>The live decoration offset in DIPs.</summary>
    private const double PixelOffset = 2;

    /// <summary>The deterministic distance below the font baseline.</summary>
    private const double BaselineDescent = 2;

    /// <summary>The divisor that centers a stroke on its metric coordinate.</summary>
    private const double StrokeCenterDivisor = 2;

    /// <summary>The deterministic baseline for the ordinary font size.</summary>
    private const double FontBaseline = 8;

    /// <summary>The deterministic fixture value for NegativeMetricOffset.</summary>
    private const double NegativeMetricOffset = -0.125;

    /// <summary>The deterministic fixture value for NegativePenFactor.</summary>
    private const double NegativePenFactor = -2;

    /// <summary>The deterministic fixture value for StrikeMetricOffset.</summary>
    private const double StrikeMetricOffset = -3;

    /// <summary>The deterministic fixture value for SubIdealThickness.</summary>
    private const double SubIdealThickness = 0.001;

    /// <summary>The deterministic fixture value for PixelThickness.</summary>
    private const double PixelThickness = 0.125;

    /// <summary>The deterministic fixture value for HalfThicknessFactor.</summary>
    private const double HalfThicknessFactor = 0.5;

    /// <summary>The deterministic fixture value for ShiftedUnderlineTop.</summary>
    private const double ShiftedUnderlineTop = 11;

    /// <summary>The deterministic fixture value for ContextualPairWidth.</summary>
    private const double ContextualPairWidth = 15;

    /// <summary>The deterministic fixture value for MixedFirstLineUnderlineTop.</summary>
    private const double MixedFirstLineUnderlineTop = 19;

    /// <summary>The deterministic fixture value for UnderlineThickness.</summary>
    private const int UnderlineThickness = 2;

    /// <summary>The deterministic fixture value for MixedSecondLineUnderlineTop.</summary>
    private const double MixedSecondLineUnderlineTop = 29;

    /// <summary>The deterministic fixture value for NestedDecorationCount.</summary>
    private const int NestedDecorationCount = 3;

    /// <summary>The deterministic fixture value for IdealUnitsPerDip.</summary>
    private const int IdealUnitsPerDip = 300;

    /// <summary>The deterministic fixture value for RoundedMetricIdealUnits.</summary>
    private const double RoundedMetricIdealUnits = 38.0;

    /// <summary>The deterministic fixture value for StrikethroughTop.</summary>
    private const double StrikethroughTop = 4.5;

    /// <summary>The deterministic fixture value for BaselineTop.</summary>
    private const double BaselineTop = 7.5;

    /// <summary>The deterministic fixture value for PairSecondAdvance.</summary>
    private const int PairSecondAdvance = 8;

    /// <summary>The deterministic fixture value for UnderlineTop.</summary>
    private const double UnderlineTop = 9;

    /// <summary>The deterministic em size and ordinary glyph advance.</summary>
    private const double FontSize = 10;

    /// <summary>The ordinary viewport width.</summary>
    private const double Width = 100;

    /// <summary>The ordinary viewport height.</summary>
    private const double Height = 80;

    /// <summary>The previous process-wide text backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs observable font metrics and contextual pair shaping.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new DecorationMeasurer();
    }

    /// <summary>Restores the previous measurement backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Shares Inline's dependency property with a separate mutable default and render-only metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostPropertyHasCanonicalOwnerMetadataAndIndependentDefaults()
    {
        var first = new TextBlock { Text = "A", FontSize = FontSize };
        var second = new TextBlock();
        var metadata = (FrameworkPropertyMetadata)TextBlock.TextDecorationsProperty.GetMetadata(typeof(TextBlock));
        await Assert.That(TextBlock.TextDecorationsProperty).IsEqualTo(Inline.TextDecorationsProperty);
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(((TextDecorationCollection)metadata.DefaultValue!).IsFrozen).IsTrue();
        await Assert.That(first.TextDecorations.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(first.TextDecorations, second.TextDecorations)).IsFalse();
        Layout(first);
        first.TextDecorations.Add(new TextDecoration());
        await Assert.That(first.IsMeasureValid).IsTrue();
        await Assert.That(second.TextDecorations.Count).IsEqualTo(0);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(first)).Length).IsEqualTo(0);
        Layout(first);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(first)).Length).IsEqualTo(1);
        first.TextDecorations = null!;
        await Assert.That(first.TextDecorations).IsNull();
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(first)).Length).IsEqualTo(1);
        Layout(first);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(first)).Length).IsEqualTo(0);
    }

    /// <summary>Draws every overlapping location using the foreground of the scope defining it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedSameLocationDecorationsAppendInScopeOrderWithTheirForegrounds()
    {
        var run = new Run("A") { Foreground = Brushes.Blue, TextDecorations = [new TextDecoration()] };
        var span = new Span(run) { Foreground = Brushes.Red, TextDecorations = [new TextDecoration()] };
        var target = new TextBlock(span) { Foreground = Brushes.Green, FontSize = FontSize, TextDecorations = [new TextDecoration()] };
        Layout(target);
        var commands = Draw(target);
        var strokes = CommandsOfType<RectangleDrawCommand>(commands);
        await Assert.That(strokes.Length).IsEqualTo(NestedDecorationCount);
        await Assert.That(strokes[0].Brush).IsEqualTo(Brushes.Green);
        await Assert.That(strokes[1].Brush).IsEqualTo(Brushes.Red);
        await Assert.That(strokes[2].Brush).IsEqualTo(Brushes.Blue);
        await Assert.That(commands[0]).IsTypeOf<FormattedTextDrawCommand>();
        await Assert.That(strokes[0].Rect).IsEqualTo(new(0, UnderlineTop, FontSize, UnderlineThickness));
    }

    /// <summary>Retains repeated entries even within one collection and does not clear outer scopes with null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullInnerCollectionDoesNotRemoveOuterOrDuplicateDecorations()
    {
        var decoration = new TextDecoration();
        var run = new Run("A") { TextDecorations = null! };
        var target = new TextBlock(new Span(run) { TextDecorations = [decoration, decoration] }) { FontSize = FontSize };
        Layout(target);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(target)).Length).IsEqualTo(TwoDecorations);
    }

    /// <summary>Uses font underline/strike metrics and the WPF strike-thickness adjustment for overline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllFourLocationsResolveCanonicalFontMetricCoordinates()
    {
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextDecorations =
            [
                new TextDecoration() { Location = TextDecorationLocation.Underline },
                new TextDecoration() { Location = TextDecorationLocation.OverLine },
                new TextDecoration() { Location = TextDecorationLocation.Strikethrough },
                new TextDecoration() { Location = TextDecorationLocation.Baseline },
            ],
        };
        Layout(target);
        var rectangles = CommandsOfType<RectangleDrawCommand>(Draw(target));
        Rect[] expected = [new(0, UnderlineTop, FontSize, UnderlineThickness), new(0, HalfThicknessFactor, FontSize, 1), new(0, StrikethroughTop, FontSize, 1), new(0, BaselineTop, FontSize, 1)];
        await Assert.That(rectangles.Length).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(rectangles[index].Rect).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Applies signed font-recommended offsets and each supported thickness multiplier.</summary>
    /// <param name="unit">The requested offset and thickness unit.</param>
    /// <param name="expectedY">The expected stroke center.</param>
    /// <param name="expectedThickness">The expected stroke thickness.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextDecorationUnit.FontRecommended, 11.0, 2.0)]
    [Arguments(TextDecorationUnit.FontRenderingEmSize, -15.0, 20.0)]
    [Arguments(TextDecorationUnit.Pixel, 3.0, 2.0)]
    public async Task ExplicitPenUsesCanonicalOffsetAndThicknessUnits(TextDecorationUnit unit, double expectedY, double expectedThickness)
    {
        var pen = new Pen(Brushes.Red, NegativePenFactor) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Square, DashStyle = DashStyles.Dash };
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextDecorations = [new TextDecoration(TextDecorationLocation.Strikethrough, pen, NegativePenFactor, unit, unit)],
        };
        Layout(target);
        var stroke = SingleCommand<GeometryDrawCommand>(Draw(target));
        var geometry = (LineGeometry)stroke.Geometry;
        await Assert.That(geometry.StartPoint).IsEqualTo(new(0, expectedY));
        await Assert.That(geometry.EndPoint).IsEqualTo(new(FontSize, expectedY));
        await Assert.That(stroke.Pen!.Thickness).IsEqualTo(expectedThickness);
        await Assert.That(((SolidColorBrush)stroke.Pen.Brush!).Color).IsEqualTo(Colors.Red);
        await Assert.That(stroke.Pen.StartLineCap).IsEqualTo(PenLineCap.Round);
        await Assert.That(stroke.Pen.EndLineCap).IsEqualTo(PenLineCap.Square);
        await Assert.That(stroke.Pen.DashStyle.Dashes.Count).IsEqualTo(DashStyles.Dash.Dashes.Count);
        await Assert.That(pen.Thickness).IsEqualTo(NegativePenFactor);
    }

    /// <summary>The recommended baseline offset is zero, including when a nonzero multiplier is requested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaselineFontRecommendedOffsetDoesNotMoveTheStroke()
    {
        const double LargeOffset = 20;
        var target = new TextBlock { Text = "A", FontSize = FontSize, TextDecorations = [new TextDecoration() { Location = TextDecorationLocation.Baseline, PenOffset = LargeOffset }] };
        Layout(target);
        await Assert.That(SingleCommand<RectangleDrawCommand>(Draw(target)).Rect).IsEqualTo(new(0, BaselineTop, FontSize, 1));
    }

    /// <summary>Creates one complete glyph run while retaining partial decoration geometry from shaped advances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecorationBoundariesPreserveContextualGlyphCoalescing()
    {
        const double PairWidth = 15;
        const double FirstClusterWidth = 7;
        var target = new TextBlock { FontSize = FontSize };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new Run("V") { TextDecorations = [new TextDecoration()] });
        Layout(target);
        var commands = Draw(target);
        await Assert.That(SingleCommand<FormattedTextDrawCommand>(commands).Text.Text).IsEqualTo("AV");
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
        await Assert.That(SingleCommand<RectangleDrawCommand>(commands).Rect).IsEqualTo(new(FirstClusterWidth, UnderlineTop, PairWidth - FirstClusterWidth, UnderlineThickness));
    }

    /// <summary>Extends an unchanged host decoration across ordinary logical run boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameDecorationScopeKeepsOneContinuousStrokeAcrossRuns()
    {
        const double PairWidth = 15;
        var target = new TextBlock { FontSize = FontSize, TextDecorations = [new TextDecoration()] };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new Run("V"));
        Layout(target);
        var commands = Draw(target);
        await Assert.That(SingleCommand<FormattedTextDrawCommand>(commands).Text.Text).IsEqualTo("AV");
        await Assert.That(SingleCommand<RectangleDrawCommand>(commands).Rect).IsEqualTo(new(0, UnderlineTop, PairWidth, UnderlineThickness));
    }

    /// <summary>Measures and arranges the control with the same viewport.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="width">The viewport width.</param>
    private static void Layout(TextBlock target, double width = Width)
    {
        target.Measure(new(width, Height));
        target.Arrange(new(0, 0, width, Height));
    }

    /// <summary>Captures production drawing commands.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The captured commands.</returns>
    private static IReadOnlyList<DrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        return [.. drawing.Commands];
    }

    /// <summary>Filters recorded commands without introducing query allocations.</summary>
    /// <typeparam name="TCommand">The required command type.</typeparam>
    /// <param name="commands">The captured commands.</param>
    /// <returns>The commands of the requested type.</returns>
    private static TCommand[] CommandsOfType<TCommand>(IReadOnlyList<DrawCommand> commands)
        where TCommand : DrawCommand
    {
        var matches = new List<TCommand>();
        foreach (var command in commands)
        {
            if (command is TCommand match)
            {
                matches.Add(match);
            }
        }

        return [.. matches];
    }

    /// <summary>Requires exactly one captured command of the requested type.</summary>
    /// <typeparam name="TCommand">The required command type.</typeparam>
    /// <param name="commands">The captured commands.</param>
    /// <returns>The single matching command.</returns>
    private static TCommand SingleCommand<TCommand>(IReadOnlyList<DrawCommand> commands)
        where TCommand : DrawCommand
    {
        var matches = CommandsOfType<TCommand>(commands);
        return matches.Length == 1 ? matches[0] : throw new InvalidOperationException("Expected exactly one matching drawing command.");
    }

    /// <summary>Shapes ordinary characters with one deterministic em advance each.</summary>
    /// <param name="text">The characters to shape.</param>
    /// <param name="fontSize">The advance per character.</param>
    /// <returns>The shaped clusters.</returns>
    private static TextCluster[] CreateOrdinaryClusters(string text, double fontSize)
    {
        var clusters = new TextCluster[text.Length];
        for (var index = 0; index < clusters.Length; index++)
        {
            clusters[index] = new(index, 1, index * fontSize, fontSize, false);
        }

        return clusters;
    }

    /// <summary>Supplies deliberately unequal underline and strike metrics without font approximations.</summary>
    private sealed class DecorationMeasurer : ITextShaper, RPF.Media.ITextBaselineProvider, RPF.Media.ITextDecorationMetricsProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text == "AV" ? ContextualPairWidth : text.Replace("\u200B", string.Empty, StringComparison.Ordinal).Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize - BaselineDescent;

        /// <inheritdoc/>
        public RPF.Media.TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => new(UnderlineThickness, UnderlineThickness, StrikeMetricOffset, 1);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            return text == "AV"
                ? [new(0, 1, 0, PairFirstAdvance, false), new(1, 1, PairFirstAdvance, PairSecondAdvance, false)]
                : CreateOrdinaryClusters(text, fontSize);
        }
    }
}
