// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks font-recommended decorations against Line Services ideal-unit rounding.</summary>
public sealed partial class TextBlockDecorationTests
{
    /// <summary>Rounds signed font metrics to 1/300 DIP with midpoint-to-even semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontRecommendedPositionsRoundTiesToEvenWithoutLosingNegativeSign()
    {
        TextServices.Measurer = new QuantizationMeasurer(new(PixelThickness, SubIdealThickness, NegativeMetricOffset, SubIdealThickness));
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextDecorations =
            [
                new TextDecoration() { Location = TextDecorationLocation.Underline },
                new TextDecoration() { Location = TextDecorationLocation.Strikethrough },
            ],
        };

        Layout(target);
        var strokes = CommandsOfType<RectangleDrawCommand>(Draw(target));
        await Assert.That(strokes[0].Rect.Y + (strokes[0].Rect.Height / StrokeCenterDivisor)).IsEqualTo(FontBaseline + (RoundedMetricIdealUnits / IdealUnitsPerDip));
        await Assert.That(strokes[1].Rect.Y + (strokes[1].Rect.Height / StrokeCenterDivisor)).IsEqualTo(FontBaseline - (RoundedMetricIdealUnits / IdealUnitsPerDip));
    }

    /// <summary>Raises zero native thickness to one ideal unit while retaining explicit pixel thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecommendedThicknessHasOneIdealUnitMinimumButPixelThicknessRemainsExact()
    {
        TextServices.Measurer = new QuantizationMeasurer(new(0, 0, 0, 0));
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextDecorations =
            [
                new TextDecoration() { Location = TextDecorationLocation.Underline },
                new TextDecoration(TextDecorationLocation.Strikethrough, new Pen(Brushes.Red, PixelThickness), 0, TextDecorationUnit.Pixel, TextDecorationUnit.Pixel),
            ],
        };

        Layout(target);
        var commands = Draw(target);
        var rectangle = SingleCommand<RectangleDrawCommand>(commands);
        var explicitStroke = SingleCommand<GeometryDrawCommand>(commands);
        await Assert.That(rectangle.Rect.Height).IsEqualTo(1.0 / IdealUnitsPerDip);
        await Assert.That(explicitStroke.Pen!.Thickness).IsEqualTo(PixelThickness);
    }

    /// <summary>Applies the recommended minimum before multiplying an explicit pen thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitRecommendedPenThicknessScalesTheMinimumIncludingZero()
    {
        TextServices.Measurer = new QuantizationMeasurer(new(0, 0, 0, 0));
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextDecorations =
            [
                new TextDecoration(),
                new TextDecoration(TextDecorationLocation.Underline, new Pen(Brushes.Red, 0), 0, TextDecorationUnit.FontRecommended, TextDecorationUnit.FontRecommended),
                new TextDecoration(TextDecorationLocation.Underline, new Pen(Brushes.Blue, HalfThicknessFactor), 0, TextDecorationUnit.FontRecommended, TextDecorationUnit.FontRecommended),
            ],
        };

        Layout(target);
        var commands = Draw(target);
        var pens = CommandsOfType<GeometryDrawCommand>(commands);
        await Assert.That(SingleCommand<RectangleDrawCommand>(commands).Rect.Height).IsEqualTo(1.0 / IdealUnitsPerDip);
        await Assert.That(pens.Length).IsEqualTo(TwoDecorations);
        await Assert.That(pens[0].Pen!.Thickness).IsEqualTo(0);
        await Assert.That(pens[1].Pen!.Thickness).IsEqualTo(HalfThicknessFactor / IdealUnitsPerDip);
    }

    /// <summary>Supplies deterministic shaping, baseline and already-DIP decoration metrics.</summary>
    /// <param name="metrics">The native font metrics to expose.</param>
    private sealed class QuantizationMeasurer(RPF.Media.TextDecorationMetrics metrics) : ITextShaper, RPF.Media.ITextBaselineProvider, RPF.Media.ITextDecorationMetricsProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize - BaselineDescent;

        /// <inheritdoc/>
        public RPF.Media.TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => metrics;

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface) =>
            CreateOrdinaryClusters(text, fontSize);
    }
}
