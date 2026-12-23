// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.Media;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies explicit list line height baseline geometry against the WPF rule.</summary>
[NotInParallel]
public sealed class ExplicitListLineHeightTests
{
    /// <summary>Text for the larger run.</summary>
    private const string LargeText = "large";

    /// <summary>Checks text and marker baselines while preserving the line box advance.</summary>
    /// <param name="height">The explicit line height.</param>
    /// <param name="exact">Whether the explicit height determines the baseline.</param>
    /// <param name="mixed">Whether the first line includes a larger run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8, true, false)]
    [Arguments(24, true, false)]
    [Arguments(48, true, false)]
    [Arguments(8, false, false)]
    [Arguments(24, false, false)]
    [Arguments(48, false, false)]
    [Arguments(8, true, true)]
    [Arguments(24, true, true)]
    [Arguments(48, true, true)]
    [Arguments(8, false, true)]
    [Arguments(24, false, true)]
    [Arguments(48, false, true)]
    [Arguments(0, false, true)]
    public async Task ExplicitHeightAlignsTextAndMarker(int height, bool exact, bool mixed)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
        try
        {
            const int Indent = 30;
            var list = new List
            {
                MarkerStyle = TextMarkerStyle.Decimal,
                Margin = default,
                Padding = new(Indent, 0, 0, 0),
                LineHeight = height > 0 ? height : double.NaN,
                LineStackingStrategy = exact ? LineStackingStrategy.BlockLineHeight : LineStackingStrategy.MaxHeight,
            };
            var first = TextParagraph("ab");
            if (mixed)
            {
                first.Inlines.Add(new Run(LargeText) { FontSize = FontSize + FontSize });
            }

            list.ListItems.Add(new(first));
            list.ListItems.Add(new(TextParagraph("cd")));
            var editor = Create(Document(list));
            var texts = DrawnTexts(editor);
            var naturalBaseline = mixed ? FontSize + FontSize : FontSize;
            var expectedBaseline = exact ? height : naturalBaseline;
            var expectedTop = expectedBaseline - FontSize;
            var advance = exact ? height : Math.Max(height, naturalBaseline);
            await Assert.That(Math.Abs(Find(texts, "1.").Y - expectedTop)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(Find(texts, "ab").Y - expectedTop)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(Find(texts, "2.").Y - (exact ? expectedTop : 0) - advance)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(Find(texts, "cd").Y - (exact ? expectedTop : 0) - advance)).IsLessThan(Tolerance);
            if (mixed)
            {
                await Assert.That(Math.Abs(Find(texts, LargeText).Y + FontSize + FontSize - expectedBaseline)).IsLessThan(Tolerance);
            }
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>A mixed line includes the largest descent as well as the largest baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedLineCombinesIndependentAscentAndDescent()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SplitMetricsMeasurer();
        try
        {
            var first = TextParagraph("ab");
            first.Inlines.Add(new Run(LargeText) { FontSize = FontSize + FontSize });
            var list = new List { Margin = default, MarkerStyle = TextMarkerStyle.Decimal };
            list.ListItems.Add(new(first));
            list.ListItems.Add(new(TextParagraph("cd")));
            var texts = DrawnTexts(Create(Document(list)));
            const double SmallTextTop = SplitMetricsMeasurer.LargeBaseline - SplitMetricsMeasurer.SmallBaseline;
            const double NextLineTop = SplitMetricsMeasurer.LargeBaseline + FontSize - SplitMetricsMeasurer.SmallBaseline;
            await Assert.That(Find(texts, "ab").Y).IsEqualTo(SmallTextTop);
            await Assert.That(Find(texts, "1.").Y).IsEqualTo(SmallTextTop);
            await Assert.That(Find(texts, LargeText).Y).IsEqualTo(0D);
            await Assert.That(Find(texts, "cd").Y).IsEqualTo(NextLineTop);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Supplies different ascent ratios to distinguish combined metrics from maximum height.</summary>
    private sealed class SplitMetricsMeasurer : ITextMeasurer, ITextBaselineProvider
    {
        /// <summary>The smaller run's baseline.</summary>
        internal const double SmallBaseline = 2;

        /// <summary>The larger run's baseline.</summary>
        internal const double LargeBaseline = 18;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => Math.Abs(fontSize - FontSize) < Tolerance ? SmallBaseline : LargeBaseline;
    }
}
