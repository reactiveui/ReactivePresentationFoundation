// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures paragraph width analysis and wrapped justified formatting.</summary>
public class FormatterParagraphBenchmarks
{
    /// <summary>The number of profiling repetitions.</summary>
    private const int ProfileRepetitions = 100_000;

    /// <summary>The profiling input size.</summary>
    private const int ProfileCharacters = 1000;

    /// <summary>The wrapping width.</summary>
    private const double ParagraphWidth = 240;

    /// <summary>The divisor selecting the forced line length.</summary>
    private const int LineDivisor = 2;

    /// <summary>The fractional character of expansion.</summary>
    private const double ExpansionFraction = 0.5;

    /// <summary>The text that is repeated to fill a line.</summary>
    private const string Words = "lorem ipsum dolor sit amet ";

    /// <summary>The formatter that formats the line.</summary>
    private TextFormatter? _formatter;

    /// <summary>The line used to warm the formatter.</summary>
    private TextLine? _line;

    /// <summary>The source of the text of the line, which the fresh lines of the benchmark format again.</summary>
    private TextSource? _source;

    /// <summary>The properties of the paragraph of the line.</summary>
    private TextParagraphProperties? _paragraph;

    /// <summary>The forced-break text source without expandable spaces.</summary>
    private TextSource? _emergencySource;

    /// <summary>The setup-bound internal formatter entry point.</summary>
    private Func<TextSource, int, int, double, TextParagraphProperties, TextLineBreak?, TextRunCache, TextLine>? _recreate;

    /// <summary>The forced line width.</summary>
    private double _emergencyWidth;

    /// <summary>Gets or sets the number of characters of the line.</summary>
    [Params(10, 100, 1000)]
    public int Characters { get; set; }

    /// <summary>Runs warmed operations long enough for independent trace collection.</summary>
    /// <returns>The accumulated widths.</returns>
    public static double Profile()
    {
        var workload = new FormatterParagraphBenchmarks { Characters = ProfileCharacters };
        workload.Setup();
        var combining = new FormatterHitDistanceBenchmarks { Input = "Combining" };
        var rtl = new FormatterHitDistanceBenchmarks { Input = "Rtl" };
        combining.Setup();
        rtl.Setup();
        var result = 0.0;
        for (var i = 0; i < ProfileRepetitions; i++)
        {
            result += workload.MinMaxWidth() + workload.JustifiedLine() + workload.EmergencyLine() + combining.HitDistances() + rtl.HitDistances();
        }

        workload.Cleanup();
        combining.Cleanup();
        rtl.Cleanup();
        return result;
    }

    /// <summary>Creates the input and warms the default text measurer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var run = new RunProperties();
        var builder = new StringBuilder(Characters);
        while (builder.Length < Characters)
        {
            _ = builder.Append(Words);
        }

        builder.Length = Characters;
        _formatter = TextFormatter.Create();
        _source = new TextOnlySource(builder.ToString(), run);
        _paragraph = new ParagraphProperties(run);
        _line = _formatter.FormatLine(_source, 0, ParagraphWidth, _paragraph, null);
        _emergencySource = new TextOnlySource(new string('A', Characters), run);
        var method = typeof(TextFormatter).GetMethod("RecreateLine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        _recreate = method.CreateDelegate<Func<TextSource, int, int, double, TextParagraphProperties, TextLineBreak?, TextRunCache, TextLine>>(_formatter);
        using var natural = _formatter.FormatLine(_emergencySource, 0, ParagraphWidth * Characters, _paragraph, null);
        _emergencyWidth = natural.Width * ((Characters / (double)LineDivisor) + ExpansionFraction) / Characters;
    }

    /// <summary>Releases the line and the formatter.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _line?.Dispose();
        _formatter?.Dispose();
    }

    /// <summary>Measures the complete minimum and maximum paragraph widths.</summary>
    /// <returns>The maximum width.</returns>
    [Benchmark]
    public double MinMaxWidth() => _formatter!.FormatMinMaxParagraphWidth(_source!, 0, _paragraph!).MaxWidth;

    /// <summary>Formats a wrapped and justified line.</summary>
    /// <returns>The line width.</returns>
    [Benchmark]
    public double JustifiedLine()
    {
        using var line = _formatter!.FormatLine(_source!, 0, ParagraphWidth, _paragraph!, null);
        return line.Width;
    }

    /// <summary>Measures emergency letter justification through the setup-bound internal entry point.</summary>
    /// <returns>The recreated line width.</returns>
    [Benchmark]
    public double EmergencyLine()
    {
        using var line = _recreate!(_emergencySource!, 0, Characters / LineDivisor, _emergencyWidth, _paragraph!, null, new());
        return line.Width;
    }

    /// <summary>Supplies the text of the line followed by the end of the paragraph.</summary>
    /// <param name="text">The text.</param>
    /// <param name="properties">The properties of the text.</param>
    private sealed class TextOnlySource(string text, TextRunProperties properties) : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => textSourceCharacterIndex < text.Length
            ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, properties)
            : new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>The properties of the text.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>The em size of the text.</summary>
        private const double EmSize = 12;

        /// <summary>The families of the benchmark text; the first one installed is used.</summary>
        private const string FontFamilies = "Segoe UI, Arial, Helvetica, DejaVu Sans, Liberation Sans";

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new(new FontFamily(FontFamilies), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        /// <inheritdoc/>
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => null!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }

    /// <summary>The properties of the paragraph.</summary>
    /// <param name="run">The default properties of the text.</param>
    private sealed class ParagraphProperties(TextRunProperties run) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Justify;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => false;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => run;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;

        /// <inheritdoc/>
        public override IList<TextTabProperties> Tabs => null!;
    }
}
