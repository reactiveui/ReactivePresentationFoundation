// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Native WPF paragraph measurement for terminal-only content.</summary>
public sealed class TerminalMinMaxPropertiesTests
{
    /// <summary>Nonzero starting character index.</summary>
    private const int Start = 7;

    /// <summary>Long terminal run length.</summary>
    private const int LongLength = 5;

    /// <summary>Number of measurements.</summary>
    private const int TwoCalls = 2;

    /// <summary>Indent variation selector.</summary>
    private const int IndentVariation = 0;

    /// <summary>Paragraph indent variation selector.</summary>
    private const int ParagraphIndentVariation = 1;

    /// <summary>Line height variation selector.</summary>
    private const int HeightVariation = 2;

    /// <summary>Decorations variation selector.</summary>
    private const int DecorationsVariation = 3;

    /// <summary>Marker variation selector.</summary>
    private const int MarkerVariation = 4;

    /// <summary>Collapsible variation selector.</summary>
    private const int CollapsibleVariation = 5;

    /// <summary>Non-first-line variation selector.</summary>
    private const int NotFirstVariation = 6;

    /// <summary>Non-default indentation.</summary>
    private const double IndentValue = 12;

    /// <summary>Non-default line height.</summary>
    private const double HeightValue = 20;

    /// <summary>Negative indent for marker measurements.</summary>
    private const double NegativeIndent = -12;

    /// <summary>Width measured when a marker and the large indent are combined.</summary>
    private const double MarkerWidth = 16;

    /// <summary>Tests layout and property combinations with and without a shared run cache.</summary>
    /// <param name="mode">The formatting mode.</param>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <param name="wrapping">The wrapping mode.</param>
    /// <param name="flow">The paragraph flow direction.</param>
    /// <param name="endOfLine">Whether the terminal run is an end of line.</param>
    /// <param name="length">The terminal run length.</param>
    /// <param name="cached">Whether to share a run cache between measurements.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task TerminalMeasurementAcrossParagraphProperties(
        [Matrix(TextFormattingMode.Ideal, TextFormattingMode.Display)] TextFormattingMode mode,
        [Matrix(TextAlignment.Left, TextAlignment.Right, TextAlignment.Center, TextAlignment.Justify)] TextAlignment alignment,
        [Matrix(TextWrapping.NoWrap, TextWrapping.WrapWithOverflow, TextWrapping.Wrap)] TextWrapping wrapping,
        [Matrix(FlowDirection.LeftToRight, FlowDirection.RightToLeft)] FlowDirection flow,
        [Matrix(false, true)] bool endOfLine,
        [Matrix(1, LongLength)] int length,
        [Matrix(false, true)] bool cached)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource(endOfLine, length);
        var properties = new ParagraphProperties(alignment, wrapping, flow);
        var cache = new TextRunCache();
        var first = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        var second = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        await Assert.That(first.MinWidth).IsEqualTo(0.0);
        await Assert.That(first.MaxWidth).IsEqualTo(0.0);
        await Assert.That(second.MinWidth).IsEqualTo(first.MinWidth);
        await Assert.That(second.MaxWidth).IsEqualTo(first.MaxWidth);
        await Assert.That(source.Requests.Count).IsEqualTo(cached ? 1 : TwoCalls);
        await Assert.That(source.Requests.TrueForAll(static index => index == Start)).IsTrue();
        await Assert.That(source.PrecedingRequests.Count).IsEqualTo(flow == FlowDirection.RightToLeft ? TwoCalls : 0);
        await Assert.That(source.PrecedingRequests.TrueForAll(static index => index == Start)).IsTrue();
        await Assert.That(source.EffectRequests).IsEqualTo(0);
    }

    /// <summary>Measures terminal content with individual non-default paragraph properties.</summary>
    /// <param name="mode">The formatting mode.</param>
    /// <param name="endOfLine">Whether the terminal run is an end of line.</param>
    /// <param name="length">The terminal run length.</param>
    /// <param name="cached">Whether to share a run cache between measurements.</param>
    /// <param name="variation">The optional property to vary.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task TerminalMeasurementWithOptionalParagraphProperties(
        [Matrix(TextFormattingMode.Ideal, TextFormattingMode.Display)] TextFormattingMode mode,
        [Matrix(false, true)] bool endOfLine,
        [Matrix(1, LongLength)] int length,
        [Matrix(false, true)] bool cached,
        [Matrix(IndentVariation, ParagraphIndentVariation, HeightVariation, DecorationsVariation, CollapsibleVariation, NotFirstVariation)] int variation)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource(endOfLine, length);
        var markerSource = new TerminalSource(false, 1);
        var properties = CreateOptionalProperties(variation, markerSource);
        var cache = new TextRunCache();
        var first = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        var second = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        await Assert.That(first.MinWidth).IsEqualTo(variation == IndentVariation ? IndentValue : 0.0);
        await Assert.That(first.MaxWidth).IsEqualTo(variation == IndentVariation ? IndentValue : 0.0);
        await Assert.That(second.MinWidth).IsEqualTo(first.MinWidth);
        await Assert.That(second.MaxWidth).IsEqualTo(first.MaxWidth);
        await Assert.That(source.Requests.Count).IsEqualTo(cached ? 1 : TwoCalls);
        await Assert.That(source.Requests.TrueForAll(static index => index == Start)).IsTrue();
        await Assert.That(source.PrecedingRequests.Count).IsEqualTo(0);
        await Assert.That(source.EffectRequests).IsEqualTo(0);
        await Assert.That(markerSource.Requests.Count).IsEqualTo(0);
    }

    /// <summary>Measures a visible marker alongside terminal-only paragraph content.</summary>
    /// <param name="mode">The formatting mode.</param>
    /// <param name="flow">The paragraph flow direction.</param>
    /// <param name="endOfLine">Whether the terminal run is an end of line.</param>
    /// <param name="length">The terminal run length.</param>
    /// <param name="cached">Whether to share a run cache.</param>
    /// <param name="indent">The paragraph indent.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task TerminalMeasurementWithVisibleMarker(
        [Matrix(TextFormattingMode.Ideal, TextFormattingMode.Display)] TextFormattingMode mode,
        [Matrix(FlowDirection.LeftToRight, FlowDirection.RightToLeft)] FlowDirection flow,
        [Matrix(false, true)] bool endOfLine,
        [Matrix(1, LongLength)] int length,
        [Matrix(false, true)] bool cached,
        [Matrix(NegativeIndent, 0.0, 1.0, IndentValue)] double indent)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource(endOfLine, length);
        var markerSource = new VisibleMarkerSource();
        var properties = new ParagraphProperties(TextAlignment.Left, TextWrapping.Wrap, flow)
        {
            Indentation = indent,
            Marker = new MarkerProperties(markerSource),
        };
        var cache = new TextRunCache();
        var first = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        var second = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        var expected = indent.CompareTo(IndentValue) == 0 ? MarkerWidth : indent;
        await Assert.That(first.MinWidth).IsEqualTo(expected);
        await Assert.That(first.MaxWidth).IsEqualTo(expected);
        await Assert.That(second.MinWidth).IsEqualTo(expected);
        await Assert.That(second.MaxWidth).IsEqualTo(expected);
        await Assert.That(source.Requests.Count).IsEqualTo(cached ? 1 : TwoCalls);
        await Assert.That(source.Requests.TrueForAll(static index => index == Start)).IsTrue();
        await Assert.That(source.PrecedingRequests.Count).IsEqualTo(flow == FlowDirection.RightToLeft ? TwoCalls : 0);
        await Assert.That(source.PrecedingRequests.TrueForAll(static index => index == Start)).IsTrue();
        await Assert.That(source.EffectRequests).IsEqualTo(0);
        await Assert.That(markerSource.Requests.Count).IsEqualTo(TwoCalls * TwoCalls);
        await Assert.That(markerSource.Requests[0]).IsEqualTo(0);
        await Assert.That(markerSource.Requests[1]).IsEqualTo(1);
        await Assert.That(markerSource.Requests[TwoCalls]).IsEqualTo(0);
        await Assert.That(markerSource.Requests[TwoCalls + 1]).IsEqualTo(1);
        await Assert.That(markerSource.PrecedingRequests).IsEqualTo(0);
        await Assert.That(markerSource.EffectRequests).IsEqualTo(0);
    }

    /// <summary>Creates one optional property variation.</summary>
    /// <param name="variation">The selected property.</param>
    /// <param name="markerSource">The marker's text source.</param>
    /// <returns>The configured properties.</returns>
    private static ParagraphProperties CreateOptionalProperties(int variation, TextSource markerSource) => new(TextAlignment.Left, TextWrapping.Wrap, FlowDirection.LeftToRight)
    {
        Indentation = variation == IndentVariation ? IndentValue : 0,
        ParagraphIndentation = variation == ParagraphIndentVariation ? IndentValue : 0,
        Height = variation == HeightVariation ? HeightValue : 0,
        Decorations = variation == DecorationsVariation ? TextDecorations.Underline : null,
        Marker = variation == MarkerVariation ? new MarkerProperties(markerSource) : null,
        Collapsible = variation == CollapsibleVariation,
        IsFirst = variation != NotFirstVariation,
    };

    /// <summary>A source that returns terminal text runs and records callbacks.</summary>
    /// <param name="endOfLine">Whether to return an end of line.</param>
    /// <param name="length">The length of the terminal run.</param>
    private sealed class TerminalSource(bool endOfLine, int length) : TextSource
    {
        /// <summary>Gets the text run request indices.</summary>
        internal List<int> Requests { get; } = [];

        /// <summary>Gets the preceding text request indices.</summary>
        internal List<int> PrecedingRequests { get; } = [];

        /// <summary>Gets the text effect request count.</summary>
        internal int EffectRequests { get; private set; }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            return endOfLine ? new TextEndOfLine(length) : new TextEndOfParagraph(length);
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
        {
            PrecedingRequests.Add(textSourceCharacterIndexLimit);
            return new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));
        }

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
        {
            EffectRequests++;
            return textSourceCharacterIndex;
        }
    }

    /// <summary>Supplies one visible character followed by a terminal marker.</summary>
    private sealed class VisibleMarkerSource : TextSource
    {
        /// <summary>Gets requested offsets.</summary>
        internal List<int> Requests { get; } = [];

        /// <summary>Gets the preceding request count.</summary>
        internal int PrecedingRequests { get; private set; }

        /// <summary>Gets the effect request count.</summary>
        internal int EffectRequests { get; private set; }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            return textSourceCharacterIndex == 0 ? new TextCharacters("x", 0, 1, new RunProperties()) : new TextEndOfParagraph(1);
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
        {
            PrecedingRequests++;
            return new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));
        }

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
        {
            EffectRequests++;
            return textSourceCharacterIndex;
        }
    }

    /// <summary>Provides a marker source for optional paragraph properties.</summary>
    /// <param name="source">The marker text source.</param>
    private sealed class MarkerProperties(TextSource source) : TextMarkerProperties
    {
        /// <summary>Marker offset used by the oracle.</summary>
        private const double MarkerOffset = 4;

        /// <inheritdoc/>
        public override double Offset => MarkerOffset;

        /// <inheritdoc/>
        public override TextSource TextSource => source;
    }

    /// <summary>Provides configurable paragraph properties for the oracle.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="wrapping">The wrapping mode.</param>
    /// <param name="flow">The flow direction.</param>
    private sealed class ParagraphProperties(TextAlignment alignment, TextWrapping wrapping, FlowDirection flow) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => flow;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => alignment;

        /// <inheritdoc/>
        public override double LineHeight => Height;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => IsFirst;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => wrapping;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => Marker!;

        /// <inheritdoc/>
        public override double Indent => Indentation;

        /// <inheritdoc/>
        public override double ParagraphIndent => ParagraphIndentation;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations!;

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => Collapsible;

        /// <summary>Gets the indentation.</summary>
        internal double Indentation { get; init; }

        /// <summary>Gets the paragraph indentation.</summary>
        internal double ParagraphIndentation { get; init; }

        /// <summary>Gets the line height.</summary>
        internal double Height { get; init; }

        /// <summary>Gets the decorations.</summary>
        internal TextDecorationCollection? Decorations { get; init; }

        /// <summary>Gets the marker.</summary>
        internal TextMarkerProperties? Marker { get; init; }

        /// <summary>Gets a value indicating whether the paragraph is collapsible.</summary>
        internal bool Collapsible { get; init; }

        /// <summary>Gets a value indicating whether this is the first line.</summary>
        internal bool IsFirst { get; init; } = true;
    }

    /// <summary>Provides default run properties for the oracle.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Font size used by the oracle.</summary>
        private const double FontSize = 12;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Arial");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => FontSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => FontSize;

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
}
