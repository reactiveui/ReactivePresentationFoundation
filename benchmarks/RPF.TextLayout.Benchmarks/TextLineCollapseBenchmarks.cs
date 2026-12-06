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

/// <summary>Collapses a formatted line to half of its width, for the paragraphs whose lines keep the state that lets them collapse without overflowing.</summary>
[MemoryDiagnoser]
public class TextLineCollapseBenchmarks
{
    /// <summary>The width of the paragraph, which no line of the benchmark reaches.</summary>
    private const double ParagraphWidth = 100_000;

    /// <summary>The index of the tab in the text of the tab leader paragraph.</summary>
    private const int TabIndex = 3;

    /// <summary>The fraction of the width of the line that the collapsed line may take.</summary>
    private const double Half = 0.5;

    /// <summary>The text that is repeated to fill a line.</summary>
    private const string Words = "lorem ipsum dolor sit amet ";

    /// <summary>The formatter that formats the line.</summary>
    private TextFormatter? _formatter;

    /// <summary>The line that the benchmark collapses.</summary>
    private TextLine? _line;

    /// <summary>The properties that collapse the line to half of its width.</summary>
    private TextCollapsingProperties? _collapsing;

    /// <summary>The kinds of paragraph that the benchmark collapses a line of.</summary>
    public enum ParagraphKind
    {
        /// <summary>A line that did not overflow and keeps no state, which is returned as it is.</summary>
        Simple,

        /// <summary>A paragraph that is always collapsible.</summary>
        AlwaysCollapsible,

        /// <summary>A paragraph with a tab stop that has a leader.</summary>
        TabLeader,
    }

    /// <summary>Gets or sets the kind of paragraph.</summary>
    [Params(ParagraphKind.Simple, ParagraphKind.AlwaysCollapsible, ParagraphKind.TabLeader)]
    public ParagraphKind Paragraph { get; set; }

    /// <summary>Gets or sets the number of characters of the line.</summary>
    [Params(10, 100, 1000)]
    public int Characters { get; set; }

    /// <summary>Registers the text backend, formats the line and prepares the collapsing properties.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new SkiaTextMeasurer();
        var run = new RunProperties();
        var paragraph = new ParagraphProperties(run, Paragraph == ParagraphKind.AlwaysCollapsible, Paragraph == ParagraphKind.TabLeader);
        _formatter = TextFormatter.Create();
        _line = _formatter.FormatLine(new TextOnlySource(CreateText(), run), 0, ParagraphWidth, paragraph, null);
        _collapsing = new TextTrailingCharacterEllipsis(_line.Width * Half, run);
    }

    /// <summary>Releases the line and the formatter.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _line?.Dispose();
        _formatter?.Dispose();
    }

    /// <summary>Collapses the line, which is the work of <c>TextLine.Collapse</c>.</summary>
    /// <returns>The width of the collapsed line.</returns>
    [Benchmark]
    public double Collapse()
    {
        var collapsed = _line!.Collapse(_collapsing!);
        var width = collapsed.Width;
        if (!ReferenceEquals(collapsed, _line))
        {
            collapsed.Dispose();
        }

        return width;
    }

    /// <summary>Creates the text of the line, with a tab near the start for the tab leader paragraph.</summary>
    /// <returns>The text.</returns>
    private string CreateText()
    {
        var builder = new StringBuilder(Characters);
        while (builder.Length < Characters)
        {
            _ = builder.Append(Words);
        }

        builder.Length = Characters;
        if (Paragraph == ParagraphKind.TabLeader)
        {
            builder[TabIndex] = '\t';
        }

        return builder.ToString();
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
        /// <summary>The families of the benchmark text; the first one installed is used.</summary>
        private const string FontFamilies = "Segoe UI, Arial, Helvetica, DejaVu Sans, Liberation Sans";

        /// <summary>The em size of the text.</summary>
        private const double EmSize = 12;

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
    /// <param name="collapsible">Whether the paragraph is always collapsible.</param>
    /// <param name="leader">Whether the paragraph has a tab stop with a leader.</param>
    private sealed class ParagraphProperties(TextRunProperties run, bool collapsible, bool leader) : TextParagraphProperties
    {
        /// <summary>The location of the tab stop.</summary>
        private const double TabLocation = 60;

        /// <summary>The character that fills the space before the tab stop.</summary>
        private const int LeaderCharacter = '.';

        /// <summary>The tab stops of the paragraph.</summary>
        private readonly IList<TextTabProperties>? _tabs = leader ? [new(TextTabAlignment.Left, TabLocation, LeaderCharacter, 0)] : null;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => collapsible;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => run;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;

        /// <inheritdoc/>
        public override IList<TextTabProperties> Tabs => _tabs!;
    }
}
