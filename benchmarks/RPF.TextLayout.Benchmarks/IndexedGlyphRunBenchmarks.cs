// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Lists the indexed glyph runs of a formatted line, which decides first whether WPF would format the line as a simple text line from the layout features of its face.</summary>
[MemoryDiagnoser]
public class IndexedGlyphRunBenchmarks
{
    /// <summary>The width of the paragraph, which no line of the benchmark reaches.</summary>
    private const double ParagraphWidth = 100_000;

    /// <summary>The text that is repeated to fill a line.</summary>
    private const string Words = "lorem ipsum dolor sit amet ";

    /// <summary>The formatter that formats the line.</summary>
    private TextFormatter? _formatter;

    /// <summary>The line whose glyph runs the benchmark lists.</summary>
    private TextLine? _line;

    /// <summary>The source of the text of the line, which the fresh lines of the benchmark format again.</summary>
    private TextSource? _source;

    /// <summary>The properties of the paragraph of the line.</summary>
    private TextParagraphProperties? _paragraph;

    /// <summary>Gets or sets the number of characters of the line.</summary>
    [Params(10, 100, 1000)]
    public int Characters { get; set; }

    /// <summary>Registers the text backend and formats the line.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new SkiaTextMeasurer();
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
    }

    /// <summary>Releases the line and the formatter.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _line?.Dispose();
        _formatter?.Dispose();
    }

    /// <summary>Lists the glyph runs, which is the work of <c>TextLine.GetIndexedGlyphRuns</c>.</summary>
    /// <returns>The number of runs.</returns>
    [Benchmark]
    public int GetIndexedGlyphRuns() => ((IList<IndexedGlyphRun>)_line!.GetIndexedGlyphRuns()!).Count;

    /// <summary>Formats a line, which is the work that the next benchmark does besides listing the glyph runs of a line whose decision was not made yet.</summary>
    /// <returns>The number of characters of the line.</returns>
    [Benchmark]
    public int FormatLine()
    {
        using var line = _formatter!.FormatLine(_source!, 0, ParagraphWidth, _paragraph!, null);
        return line.Length;
    }

    /// <summary>Formats a line and lists its glyph runs once, so that the decision whether the line is a simple text line is made for every line.</summary>
    /// <returns>The number of runs.</returns>
    [Benchmark]
    public int FormatLineAndGetIndexedGlyphRuns()
    {
        using var line = _formatter!.FormatLine(_source!, 0, ParagraphWidth, _paragraph!, null);
        return ((IList<IndexedGlyphRun>)line.GetIndexedGlyphRuns()!).Count;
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
        public override TextAlignment TextAlignment => TextAlignment.Left;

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
