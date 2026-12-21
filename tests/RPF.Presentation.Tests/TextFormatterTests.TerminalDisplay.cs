// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks terminal Display metrics against genuine WPF boundary observations.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The native oracle's fractional baseline ratio.</summary>
    private const double DisplayCompositeBaseline = 0.713;

    /// <summary>The native oracle's fractional line spacing ratio.</summary>
    private const double DisplayCompositeSpacing = 1.137;

    /// <summary>A positive ratio whose ideal metric rounds to zero at the smallest em.</summary>
    private const double SubIdealRatio = 0.1;

    /// <summary>The native oracle's smallest positive rendering size.</summary>
    private const double SubIdealSize = 0.0001;

    /// <summary>The rejected family setup that resets an explicitly assigned baseline.</summary>
    private const string ResetMetricSetup = "reset";

    /// <summary>The case whose font family is installed on the host.</summary>
    private const string PhysicalFamilyCase = "physical";

    /// <summary>Checks em quantization, intermediate metric quantization and pixel ties.</summary>
    /// <param name="size">The rendering size.</param>
    /// <param name="scale">The display scale.</param>
    /// <param name="baseline">The native baseline.</param>
    /// <param name="height">The native line height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0001, 1.0, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(0.001, 2.0, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(0.003, 1.0, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(0.01, 0.5, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(0.01, 1.0, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(0.01, 2.0, 1.0 / IdealScale, 1.0 / IdealScale)]
    [Arguments(1.1, 1.0, 1.0, 1.0)]
    [Arguments(1.1, 1.25, 0.8, 1.6)]
    [Arguments(1.1, 1.5, 2.0 / 3.0, 4.0 / 3.0)]
    [Arguments(1.1, 2.0, 1.0, 1.0)]
    [Arguments(13.123, 1.0, 9.0, 15.0)]
    [Arguments(13.123, 1.25, 9.6, 15.2)]
    [Arguments(13.123, 1.5, 28.0 / 3.0, 44.0 / 3.0)]
    [Arguments(13.123, 2.0, 9.5, 15.0)]
    [Arguments(17.375, 1.0, 12.0, 20.0)]
    [Arguments(17.375, 1.25, 12.0, 20.0)]
    [Arguments(17.375, 1.5, 38.0 / 3.0, 20.0)]
    [Arguments(17.375, 2.0, 12.5, 20.0)]
    public async Task DisplayTerminalMetricsMatchNativeQuantization(double size, double scale, double baseline, double height)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Display);
        var family = new FontFamily { Baseline = DisplayCompositeBaseline, LineSpacing = DisplayCompositeSpacing };
        var paragraph = new ParagraphProperties
        {
            Run = new RunProperties { Face = new(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Size = size },
        };
        using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = scale }, TerminalIndex, ParagraphWidth, paragraph, null);
        await Assert.That(line.Baseline).IsEqualTo(baseline);
        await Assert.That(line.Height).IsEqualTo(height);
        await Assert.That(line.TextBaseline).IsEqualTo(baseline);
        await Assert.That(line.MarkerBaseline).IsEqualTo(baseline);
        await Assert.That(line.TextHeight).IsEqualTo(height);
        await Assert.That(line.MarkerHeight).IsEqualTo(height);
        await Assert.That(line.OverhangAfter).IsEqualTo(-height);
        await Assert.That(line.PixelsPerDip).IsEqualTo(scale);
        await Assert.That(line.GetTextBounds(TerminalIndex, 1)[0].Rectangle).IsEqualTo(new(0, 0, 0, height));
    }

    /// <summary>Checks that fallback, physical and reset metrics cannot enter the Display fast path.</summary>
    /// <param name="kind">The unsupported family setup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PhysicalFamilyCase)]
    [Arguments("empty")]
    [Arguments("baseline")]
    [Arguments("spacing")]
    [Arguments(ResetMetricSetup)]
    public async Task DisplayTerminalRequiresBothExplicitCompositeMetrics(string kind)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Display);
        var family = kind == PhysicalFamilyCase ? new FontFamily("Arial") : new FontFamily();
        if (kind is "baseline" or ResetMetricSetup)
        {
            family.Baseline = CompositeBaseline;
        }

        if (kind is "spacing" or ResetMetricSetup)
        {
            family.LineSpacing = CompositeSpacing;
        }

        if (kind == ResetMetricSetup)
        {
            family.Baseline = 0;
        }

        var paragraph = new ParagraphProperties
        {
            Run = new RunProperties { Face = new(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal) },
        };
        var source = new TerminalSource();
        await Assert.That(() => formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null)).Throws<NotSupportedException>();

        // A locally installed physical family permits one source read before the composite check.
        var expectedRequests = 0;
        if (kind == PhysicalFamilyCase)
        {
            foreach (var candidate in Fonts.SystemFontFamilies)
            {
                if (string.Equals(candidate.Source, family.Source, StringComparison.OrdinalIgnoreCase))
                {
                    expectedRequests = 1;
                    break;
                }
            }
        }

        await Assert.That(source.RequestCount).IsEqualTo(expectedRequests);
    }

    /// <summary>Checks that source and index boundaries still throw and that an indented empty line is formatted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayTerminalRetainsSourceAndLayoutBoundaries()
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Display);
        await Assert.That(() => formatter.FormatLine(new TerminalSource(length: UnsupportedTerminalLength), TerminalIndex, ParagraphWidth, TerminalParagraph(), null)).Throws<NotSupportedException>();
        var source = new TerminalSource();
        await Assert.That(() => formatter.FormatLine(source, -1, ParagraphWidth, TerminalParagraph(), null)).Throws<NotSupportedException>();
        await Assert.That(source.RequestCount).IsEqualTo(0);
        var paragraph = new ParagraphProperties { Run = TerminalParagraph().Run, Indentation = 1 };
        using var indented = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null);
        await Assert.That(indented.Length).IsEqualTo(1);
    }

    /// <summary>Checks that rejected mutations preserve explicit metrics and Display eligibility.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayTerminalPreservesMetricsAfterRejectedMutations()
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Display);
        var paragraph = TerminalParagraph();
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(() => family.Baseline = double.NaN).Throws<ArgumentException>();
        await Assert.That(() => family.LineSpacing = -1).Throws<ArgumentException>();
        await Assert.That(family.Baseline).IsEqualTo(CompositeBaseline);
        await Assert.That(family.LineSpacing).IsEqualTo(CompositeSpacing);
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, ParagraphWidth, paragraph, null);
        const double ExpectedBaseline = 10;
        const double ExpectedHeight = 14;
        await Assert.That(line.Baseline).IsEqualTo(ExpectedBaseline);
        await Assert.That(line.Height).IsEqualTo(ExpectedHeight);
    }

    /// <summary>Checks that metrics quantized to zero do not acquire a positive Display minimum.</summary>
    /// <param name="mode">The formatter metric mode.</param>
    /// <param name="scale">The display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, 1.0)]
    [Arguments(TextFormattingMode.Ideal, 2.0)]
    [Arguments(TextFormattingMode.Display, 1.0)]
    [Arguments(TextFormattingMode.Display, 2.0)]
    public async Task TerminalZeroIdealMetricsRemainZero(TextFormattingMode mode, double scale)
    {
        using var formatter = TextFormatter.Create(mode);
        var family = new FontFamily { Baseline = SubIdealRatio, LineSpacing = SubIdealRatio };
        var paragraph = new ParagraphProperties
        {
            Run = new RunProperties { Face = new(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Size = SubIdealSize },
        };
        using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = scale }, TerminalIndex, ParagraphWidth, paragraph, null);
        await Assert.That(line.Baseline).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(0.0);
        await Assert.That(line.TextBaseline).IsEqualTo(0.0);
        await Assert.That(line.MarkerBaseline).IsEqualTo(0.0);
        await Assert.That(line.TextHeight).IsEqualTo(0.0);
        await Assert.That(line.MarkerHeight).IsEqualTo(0.0);
    }
}
