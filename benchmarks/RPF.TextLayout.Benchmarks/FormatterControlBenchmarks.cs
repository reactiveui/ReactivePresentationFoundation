// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures ordinary public line formatting with discretionary and joining controls.</summary>
public class FormatterControlBenchmarks
{
    /// <summary>The paragraph width, avoiding line wrapping.</summary>
    private const double ParagraphWidth = 1000;

    /// <summary>The narrow joining control workload.</summary>
    private const string EmergencyJoiner = "EmergencyJoiner";

    /// <summary>The width that forces an emergency break after the word joiner.</summary>
    private const double NarrowWidth = 15;

    /// <summary>The repetitions used for independent trace capture.</summary>
    private const int ProfileRepetitions = 500_000;

    /// <summary>The first character following a combining cluster.</summary>
    private const int FollowingCluster = 2;

    /// <summary>The prepared formatter.</summary>
    private TextFormatter? _formatter;

    /// <summary>The warmed line.</summary>
    private TextLine? _line;

    /// <summary>The prepared text source.</summary>
    private TextSource? _source;

    /// <summary>The prepared paragraph properties.</summary>
    private TextParagraphProperties? _paragraph;

    /// <summary>Gets or sets the input kind.</summary>
    [Params("SoftHyphen", "SoftHyphenSpaces", "WordJoiner", EmergencyJoiner, "Zwj")]
    public string Input { get; set; } = "SoftHyphen";

    /// <summary>Runs the control workloads for independent CPU and allocation capture.</summary>
    /// <returns>The observable sum of widths and distances.</returns>
    public static double Profile()
    {
        var soft = new FormatterControlBenchmarks { Input = "SoftHyphenSpaces" };
        var joiner = new FormatterControlBenchmarks { Input = EmergencyJoiner };
        var zwj = new FormatterControlBenchmarks { Input = "Zwj" };
        var rtl = new FormatterHitDistanceBenchmarks { Input = "Rtl" };
        var hit = new FormatterHitDistanceBenchmarks { Input = "Zwj" };
        soft.Setup();
        joiner.Setup();
        zwj.Setup();
        rtl.Setup();
        hit.Setup();
        var result = 0.0;
        for (var i = 0; i < ProfileRepetitions; i++)
        {
            result += soft.FormatLine() + joiner.FormatLine() + zwj.FormatLine() + rtl.HitDistances() + hit.HitDistances();
        }

        soft.Cleanup();
        joiner.Cleanup();
        zwj.Cleanup();
        rtl.Cleanup();
        hit.Cleanup();
        return result;
    }

    /// <summary>Prepares and warms ordinary line formatting.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var text = Input switch
        {
            "SoftHyphenSpaces" => "alpha\u00ad beta gamma\u00ad  delta",
            "SoftHyphen" => "alpha\u00adbeta gamma\u00addelta",
            "Zwj" => "A\u200dBC\u200dDE\u200dF",
            EmergencyJoiner => "aa\u2060iiiiiii",
            "WordJoiner" => "alpha\u2060beta gamma\u2060delta",
            _ => "ABCDEFGH",
        };
        var run = new RunProperties();
        _formatter = TextFormatter.Create();
        _source = new TextOnlySource(text, run);
        _paragraph = new ParagraphProperties(run, FlowDirection.LeftToRight);
        _line = _formatter.FormatLine(_source, 0, Input == EmergencyJoiner ? NarrowWidth : ParagraphWidth, _paragraph, null);
        _ = FormatLine();
    }

    /// <summary>Disposes the line and formatter.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _line?.Dispose();
        _formatter?.Dispose();
    }

    /// <summary>Formats and disposes an ordinary line.</summary>
    /// <returns>The formatted width.</returns>
    [Benchmark]
    public double FormatLine()
    {
        using var line = _formatter!.FormatLine(_source!, 0, Input == EmergencyJoiner ? NarrowWidth : ParagraphWidth, _paragraph!, null);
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
    /// <param name="direction">The paragraph direction.</param>
    private sealed class ParagraphProperties(TextRunProperties run, FlowDirection direction) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => direction;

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
