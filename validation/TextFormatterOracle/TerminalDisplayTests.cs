// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Records genuine WPF terminal Display metrics and observable drawing metadata.</summary>
public sealed class TerminalDisplayTests
{
    /// <summary>Installed physical font fixture.</summary>
    private const string FixtureFamily = "Arial";

    /// <summary>Deterministic composite baseline ratio.</summary>
    private const double CompositeBaseline = 0.713;

    /// <summary>Deterministic composite spacing ratio.</summary>
    private const double CompositeSpacing = 1.137;

    /// <summary>Nonzero source index.</summary>
    private const int SourceIndex = 7;

    /// <summary>Finite paragraph width.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>Fractional horizontal drawing origin.</summary>
    private const double OriginX = 2.125;

    /// <summary>Fractional vertical drawing origin.</summary>
    private const double OriginY = 3.375;

    /// <summary>Runs a terminal-only matrix with explicit physical and composite family metrics.</summary>
    /// <param name="composite">Whether to use an anonymous composite family.</param>
    /// <param name="size">Rendering size in DIPs.</param>
    /// <param name="dpi">Pixels per DIP.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 1.1, 1.0)]
    [Arguments(false, 1.1, 1.25)]
    [Arguments(false, 1.1, 1.5)]
    [Arguments(false, 1.1, 2.0)]
    [Arguments(false, 13.123, 1.0)]
    [Arguments(false, 13.123, 1.25)]
    [Arguments(false, 13.123, 1.5)]
    [Arguments(false, 13.123, 2.0)]
    [Arguments(false, 17.375, 1.0)]
    [Arguments(false, 17.375, 1.25)]
    [Arguments(false, 17.375, 1.5)]
    [Arguments(false, 17.375, 2.0)]
    [Arguments(true, 1.1, 1.0)]
    [Arguments(true, 1.1, 1.25)]
    [Arguments(true, 1.1, 1.5)]
    [Arguments(true, 1.1, 2.0)]
    [Arguments(true, 13.123, 1.0)]
    [Arguments(true, 13.123, 1.25)]
    [Arguments(true, 13.123, 1.5)]
    [Arguments(true, 13.123, 2.0)]
    [Arguments(true, 17.375, 1.0)]
    [Arguments(true, 17.375, 1.25)]
    [Arguments(true, 17.375, 1.5)]
    [Arguments(true, 17.375, 2.0)]
    public async Task TerminalDisplayMetricsAndDrawingMatrix(bool composite, double size, double dpi)
    {
        var output = new List<string>();
        var family = composite ? new FontFamily { Baseline = CompositeBaseline, LineSpacing = CompositeSpacing } : new FontFamily(FixtureFamily);
        if (composite)
        {
            family.FamilyMaps.Add(new FontFamilyMap { Target = FixtureFamily });
        }

        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            var source = new TerminalSource { PixelsPerDip = dpi };
            using var line = formatter.FormatLine(source, SourceIndex, ParagraphWidth, new ParagraphProperties(family, size), null);
            await Assert.That(line.Length).IsEqualTo(1);
            await Assert.That(line.Width).IsEqualTo(0.0);
            await Assert.That(line.PixelsPerDip).IsEqualTo(dpi);
            await VerifyFamilyMetrics(line, family, size, dpi, mode, composite);
            output.Add(FormattableString.Invariant($"METRIC composite={composite} mode={mode} em={size:R} dpi={dpi:R}"));
            output.Add(FormattableString.Invariant($"familyBaseline={family.Baseline:R} familySpacing={family.LineSpacing:R} baseline={line.Baseline:R} height={line.Height:R}"));
            output.Add(FormattableString.Invariant($"textBaseline={line.TextBaseline:R} textHeight={line.TextHeight:R}"));
            output.Add(FormattableString.Invariant($"markerBaseline={line.MarkerBaseline:R} markerHeight={line.MarkerHeight:R} overhangAfter={line.OverhangAfter:R}"));
            foreach (var axes in new[] { InvertAxes.None, InvertAxes.Horizontal, InvertAxes.Vertical, InvertAxes.Both })
            {
                var drawing = new DrawingGroup();
                using (var context = drawing.Open())
                {
                    line.Draw(context, new(OriginX, OriginY), axes);
                }

                output.Add(FormattableString.Invariant($"DRAW axes={axes} {Describe(drawing)}"));
                await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
            }
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, FormattableString.Invariant($"terminal-display-{composite}-{size}-{dpi}.txt")), output);
    }

    /// <summary>Records safe tiny positive em sizes and composite metric setter validation.</summary>
    /// <param name="size">Positive rendering size in DIPs.</param>
    /// <param name="dpi">Positive pixels per DIP.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0001, 1.0)]
    [Arguments(0.0001, 2.0)]
    [Arguments(0.001, 1.0)]
    [Arguments(0.001, 2.0)]
    [Arguments(0.003, 1.0)]
    [Arguments(0.003, 2.0)]
    [Arguments(0.01, 0.5)]
    [Arguments(0.01, 1.0)]
    [Arguments(0.01, 2.0)]
    public async Task TinyCompositeMetrics(double size, double dpi)
    {
        var output = new List<string>();
        var family = new FontFamily { Baseline = CompositeBaseline, LineSpacing = CompositeSpacing };
        family.FamilyMaps.Add(new FontFamilyMap { Target = FixtureFamily });
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = dpi }, SourceIndex, ParagraphWidth, new ParagraphProperties(family, size), null);
            await Assert.That(line.Length).IsEqualTo(1);
            await VerifyFamilyMetrics(line, family, size, dpi, mode, true);
            output.Add(FormattableString.Invariant($"TINY mode={mode} em={size:R} dpi={dpi:R} baseline={line.Baseline:R} height={line.Height:R}"));
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, FormattableString.Invariant($"terminal-tiny-{size}-{dpi}.txt")), output);
    }

    /// <summary>Records sub-unit composite ratios when ideal metric rounding would produce zero.</summary>
    /// <param name="dpi">Pixels per DIP.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1.0)]
    [Arguments(2.0)]
    public async Task SubUnitCompositeMetrics(double dpi)
    {
        const double smallRatio = 0.1;
        const double tinyEm = 0.0001;
        var family = new FontFamily { Baseline = smallRatio, LineSpacing = smallRatio };
        family.FamilyMaps.Add(new FontFamilyMap { Target = FixtureFamily });
        var output = new List<string>();
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = dpi }, SourceIndex, ParagraphWidth, new ParagraphProperties(family, tinyEm), null);
            await Assert.That(line.Length).IsEqualTo(1);
            await Assert.That(line.Baseline).IsEqualTo(0.0);
            await Assert.That(line.Height).IsEqualTo(0.0);
            output.Add(FormattableString.Invariant($"SUBUNIT ratio={smallRatio:R} em={tinyEm:R} mode={mode} dpi={dpi:R} baseline={line.Baseline:R} height={line.Height:R}"));
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, FormattableString.Invariant($"terminal-subunit-{dpi}.txt")), output);
    }

    /// <summary>Checks composite metric validation and automatic baseline fallback.</summary>
    /// <param name="metric">Requested family metric ratio.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-0.1)]
    public async Task CompositeMetricValidation(double metric)
    {
        var family = new FontFamily();
        ArgumentException? baseline = null;
        if (metric == 0)
        {
            family.Baseline = metric;
            await Assert.That(family.Baseline).IsGreaterThan(0.0);
        }
        else
        {
            baseline = await Assert.That(() => family.Baseline = metric).Throws<ArgumentException>();
        }

        var spacing = await Assert.That(() => family.LineSpacing = metric).Throws<ArgumentException>();

        await File.WriteAllLinesAsync(
            Path.Combine(AppContext.BaseDirectory, FormattableString.Invariant($"terminal-metric-validation-{metric}.txt")),
            [FormattableString.Invariant($"metric={metric:R} baseline={baseline?.GetType().Name}:{baseline?.ParamName} spacing={spacing?.GetType().Name}:{spacing?.ParamName}")]);
    }

    /// <summary>Checks ideal-unit quantization, followed by pixel rounding for composite Display metrics.</summary>
    /// <param name="line">Native terminal line.</param>
    /// <param name="family">Explicit font family.</param>
    /// <param name="size">Rendering size in DIPs.</param>
    /// <param name="dpi">Pixels per DIP.</param>
    /// <param name="mode">Formatting mode.</param>
    /// <param name="composite">Whether the family has deterministic composite metrics.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task VerifyFamilyMetrics(TextLine line, FontFamily family, double size, double dpi, TextFormattingMode mode, bool composite)
    {
        const double idealUnitsPerDip = 300;
        var idealSize = Math.Max(1, Math.Round(size * idealUnitsPerDip)) * (1.0 / idealUnitsPerDip);
        var baseline = Math.Round(family.Baseline * idealSize * idealUnitsPerDip) * (1.0 / idealUnitsPerDip);
        var height = Math.Round(family.LineSpacing * idealSize * idealUnitsPerDip) * (1.0 / idealUnitsPerDip);
        if (mode == TextFormattingMode.Display)
        {
            baseline = baseline == 0 ? 0 : Math.Max(1.0 / idealUnitsPerDip, Math.Round(baseline * dpi) / dpi);
            height = height == 0 ? 0 : Math.Max(1.0 / idealUnitsPerDip, Math.Round(height * dpi) / dpi);
        }

        if (composite || mode == TextFormattingMode.Ideal)
        {
            await Assert.That(line.Baseline).IsEqualTo(baseline);
            await Assert.That(line.Height).IsEqualTo(height);
        }

        await Assert.That(line.TextBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.MarkerBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.TextHeight).IsEqualTo(line.Height);
        await Assert.That(line.MarkerHeight).IsEqualTo(line.Height);
        await Assert.That(line.OverhangAfter).IsEqualTo(-line.Height);
    }

    /// <summary>Describes observable empty drawing group metadata recursively.</summary>
    /// <param name="group">Recorded drawing group.</param>
    /// <returns>Observable group metadata.</returns>
    private static string Describe(DrawingGroup group)
    {
        var nested = new List<string>();
        foreach (var child in group.Children)
        {
            if (child is DrawingGroup childGroup)
            {
                nested.Add(Describe(childGroup));
            }
        }

        return FormattableString.Invariant($"children={group.Children.Count} transform={group.Transform} x=[{DescribeGuides(group.GuidelineSet?.GuidelinesX)}] ")
            + FormattableString.Invariant($"y=[{DescribeGuides(group.GuidelineSet?.GuidelinesY)}] nested=[{string.Join(";", nested)}]");
    }

    /// <summary>Formats guideline coordinates.</summary>
    /// <param name="guides">Optional guideline collection.</param>
    /// <returns>Invariant coordinates.</returns>
    private static string DescribeGuides(DoubleCollection? guides)
    {
        if (guides is null)
        {
            return "null";
        }

        var values = new List<string>();
        foreach (var guide in guides)
        {
            values.Add(guide.ToString("R", CultureInfo.InvariantCulture));
        }

        return string.Join(",", values);
    }

    /// <summary>Supplies one terminal run and explicit source DPI.</summary>
    private sealed class TerminalSource : TextSource
    {
        public override TextRun GetTextRun(int textSourceCharacterIndex) => new TextEndOfParagraph(1);

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies default layout and explicit family metrics.</summary>
    /// <param name="family">Physical or composite family.</param>
    /// <param name="size">Rendering size in DIPs.</param>
    private sealed class ParagraphProperties(FontFamily family, double size) : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties(family, size);

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Supplies explicit physical or composite family and fractional rendering size.</summary>
    /// <param name="family">Physical or composite family.</param>
    /// <param name="size">Rendering size in DIPs.</param>
    private sealed class RunProperties(FontFamily family, double size) : TextRunProperties
    {
        public override Typeface Typeface { get; } = new(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        public override double FontRenderingEmSize => size;

        public override double FontHintingEmSize => size;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
