// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures warmed public hit-distance lookup for ordinary and cluster-sensitive text.</summary>
public class FormatterHitDistanceBenchmarks
{
    /// <summary>The paragraph width, avoiding line wrapping.</summary>
    private const double ParagraphWidth = 1000;

    /// <summary>The first character following a combining cluster.</summary>
    private const int FollowingCluster = 2;

    /// <summary>The prepared formatter.</summary>
    private TextFormatter? _formatter;

    /// <summary>The warmed line.</summary>
    private TextLine? _line;

    /// <summary>The character hits prepared outside measurement.</summary>
    private CharacterHit[] _hits = [];

    /// <summary>Gets or sets the input kind.</summary>
    [Params("Latin", "Combining", "Rtl", "Zwj")]
    public string Input { get; set; } = "Latin";

    /// <summary>Formats and warms the line and representative interior and terminal hits.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var text = Input switch
        {
            "Combining" => "A\u0301B\u0301C\u0301D\u0301",
            "Zwj" => "A\u200dBC\u200dDE\u200dF",
            "Rtl" => "\u05d0\u05d1\u05d2\u05d3\u05d4\u05d5\u05d6\u05d7",
            _ => "ABCDEFGH",
        };
        var run = new RunProperties();
        _formatter = TextFormatter.Create();
        _line = _formatter.FormatLine(new TextOnlySource(text, run), 0, ParagraphWidth, new ParagraphProperties(run, FlowDirection.LeftToRight), null);
        _hits = [new(0, 0), new(1, 0), new(FollowingCluster, 0), new(text.Length, 0), new(text.Length, 1)];
        _ = HitDistances();
    }

    /// <summary>Disposes the line and formatter.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _line?.Dispose();
        _formatter?.Dispose();
    }

    /// <summary>Reads interior-cluster and paragraph-terminator hit distances.</summary>
    /// <returns>The sum keeping all lookups observable.</returns>
    [Benchmark]
    public double HitDistances()
    {
        var result = 0.0;
        for (var i = 0; i < _hits.Length; i++)
        {
            result += _line!.GetDistanceFromCharacterHit(_hits[i]);
        }

        return result;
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
