// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Compares one-character line and paragraph terminators in WPF.</summary>
public sealed class TerminalLineEndTests
{
    /// <summary>Nonzero source offset.</summary>
    private const int Start = 7;

    /// <summary>Paragraph width in DIPs.</summary>
    private const double Width = 100;

    /// <summary>Arial fixture line height.</summary>
    private const double Height = 13.8;

    /// <summary>Arial fixture baseline.</summary>
    private const double Baseline = 11.06;

    /// <summary>Caret index validation parameter.</summary>
    private const string CharacterIndexParameter = "cpFirst";

    /// <summary>Two requests without a shared cache.</summary>
    private const int RepeatedRequestCount = 2;

    /// <summary>Terminal caret distances.</summary>
    private static readonly double[] Distances = [-1, 0, 1, Width];

    /// <summary>Intersecting ranges, including backwards and clipped ranges.</summary>
    private static readonly (int First, int Length)[] BoundsRanges = [
        (Start - 1, 1), (Start - 1, 2), (Start, -1), (Start, 1), (Start, 2),
        (Start + 1, -1), (Start + 1, 1), (Start + 1, 2), (Start + 2, -1),
    ];

    /// <summary>Source indices outside the terminal endpoints.</summary>
    private static readonly int[] OutsideIndices = [Start - 1, Start + RepeatedRequestCount];

    /// <summary>Terminal caret hits.</summary>
    private static readonly CharacterHit[] Hits = [new(Start, 0), new(Start, 1), new(Start + 1, 0), new(Start + 1, 1)];

    /// <summary>Tests terminal metrics, spans, caret navigation, bounds, and reuse after disposal.</summary>
    /// <param name="endOfLine">Whether the first run ends a line instead of the paragraph.</param>
    /// <param name="cached">Whether a caller-owned cache is supplied.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FormatLineTerminalRunExposesTerminalLine(bool endOfLine, bool cached)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        var source = new TerminalSource(endOfLine);
        var properties = new ParagraphProperties();
        var cache = new TextRunCache();
        var line = cached ? formatter.FormatLine(source, Start, Width, properties, null, cache) : formatter.FormatLine(source, Start, Width, properties, null);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Requests[0]).IsEqualTo(Start);
        await Assert.That(source.PrecedingRequests.Count).IsEqualTo(0);
        await Assert.That(source.EffectRequests.Count).IsEqualTo(0);
        await AssertMetrics(line);
        await Assert.That(line.GetTextLineBreak()).IsNull();
        await Assert.That(line.GetTextCollapsedRanges()).IsNull();
        await Assert.That(line.GetIndexedGlyphRuns().Count).IsEqualTo(0);
        var spans = line.GetTextRunSpans();
        await Assert.That(spans.Count).IsEqualTo(1);
        await Assert.That(spans[0].Length).IsEqualTo(1);
        await Assert.That(ReferenceEquals(spans[0].Value, source.First)).IsTrue();
        foreach (var distance in Distances)
        {
            await Assert.That(line.GetCharacterHitFromDistance(distance)).IsEqualTo(new(Start, 0));
        }

        foreach (var hit in Hits)
        {
            await Assert.That(line.GetDistanceFromCharacterHit(hit)).IsEqualTo(0.0);
            await Assert.That(line.GetNextCaretCharacterHit(hit)).IsEqualTo(hit);
            await Assert.That(line.GetPreviousCaretCharacterHit(hit)).IsEqualTo(new(Start, 0));
            await Assert.That(line.GetBackspaceCaretCharacterHit(hit)).IsEqualTo(new(Start, 0));
        }

        var bounds = line.GetTextBounds(Start, 1);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(bounds[0].TextRunBounds).IsNull();
        line.Dispose();
        line.Dispose();
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.GetTextRunSpans().Count).IsEqualTo(1);
        using var repeated = cached ? formatter.FormatLine(source, Start, Width, properties, null, cache) : formatter.FormatLine(source, Start, Width, properties, null);
        await Assert.That(repeated.Length).IsEqualTo(1);
        await Assert.That(repeated.Height).IsEqualTo(Height);
        await Assert.That(source.Requests.Count).IsEqualTo(cached ? 1 : RepeatedRequestCount);
        using var following = cached ? formatter.FormatLine(source, Start + 1, Width, properties, null, cache) : formatter.FormatLine(source, Start + 1, Width, properties, null);
        await Assert.That(following.Length).IsEqualTo(1);
        await Assert.That(source.Requests[^1]).IsEqualTo(Start + 1);
        formatter.Dispose();
        formatter.Dispose();
    }

    /// <summary>Checks terminal caret and bounds validation at and outside both endpoints.</summary>
    /// <param name="endOfLine">Whether the first run ends a line instead of a paragraph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TerminalCaretAndBoundsValidateEndpoints(bool endOfLine)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(endOfLine), Start, Width, new ParagraphProperties(), null);
        foreach (var index in OutsideIndices)
        {
            var hit = new CharacterHit(index, 0);
            var distance = await Assert.That(() => line.GetDistanceFromCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
            var next = await Assert.That(() => line.GetNextCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
            var previous = await Assert.That(() => line.GetPreviousCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
            var backspace = await Assert.That(() => line.GetBackspaceCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(distance!.ParamName).IsEqualTo(CharacterIndexParameter);
            await Assert.That(next!.ParamName).IsEqualTo(CharacterIndexParameter);
            await Assert.That(previous!.ParamName).IsEqualTo(CharacterIndexParameter);
            await Assert.That(backspace!.ParamName).IsEqualTo(CharacterIndexParameter);
        }

        foreach (var (first, length) in BoundsRanges)
        {
            var bounds = line.GetTextBounds(first, length);
            await Assert.That(bounds.Count).IsEqualTo(1);
            await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
            await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
            await Assert.That(bounds[0].TextRunBounds).IsNull();
        }

        var empty = await Assert.That(() => line.GetTextBounds(Start, 0)).Throws<ArgumentOutOfRangeException>();
        var outside = await Assert.That(() => line.GetTextBounds(Start + RepeatedRequestCount, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(empty!.ParamName).IsEqualTo("textLength");
        await Assert.That(outside!.ParamName).IsEqualTo(CharacterIndexParameter);
    }

    /// <summary>Tests terminal paragraph width and cache reuse for both ending types.</summary>
    /// <param name="endOfLine">Whether the first run ends a line instead of the paragraph.</param>
    /// <param name="cached">Whether a caller-owned cache is supplied.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FormatMinMaxParagraphWidthTerminalRunReportsZero(bool endOfLine, bool cached)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource(endOfLine);
        var properties = new ParagraphProperties();
        var cache = new TextRunCache();
        var first = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        await Assert.That(first.MinWidth).IsEqualTo(0.0);
        await Assert.That(first.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Requests[0]).IsEqualTo(Start);
        await Assert.That(source.PrecedingRequests.Count).IsEqualTo(0);
        await Assert.That(source.EffectRequests.Count).IsEqualTo(0);
        var repeated = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, cache) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        await Assert.That(repeated.MinWidth).IsEqualTo(0.0);
        await Assert.That(repeated.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Requests.Count).IsEqualTo(cached ? 1 : RepeatedRequestCount);
    }

    /// <summary>Checks whether paragraph measurement reads visible text after a terminal marker.</summary>
    /// <param name="endOfLine">Whether the first marker ends a line rather than the paragraph.</param>
    /// <param name="cached">Whether a caller-owned cache is supplied.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MinMaxStopsBeforeTextFollowingTerminator(bool endOfLine, bool cached)
    {
        using var formatter = TextFormatter.Create();
        var source = new FollowingTextSource(endOfLine);
        var properties = new ParagraphProperties();
        var result = cached ? formatter.FormatMinMaxParagraphWidth(source, Start, properties, new()) : formatter.FormatMinMaxParagraphWidth(source, Start, properties);
        await Assert.That(result.MinWidth).IsEqualTo(0.0);
        await Assert.That(result.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Requests[0]).IsEqualTo(Start);
    }

    /// <summary>Checks each reported terminal line metric.</summary>
    /// <param name="line">The WPF line to inspect.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task AssertMetrics(TextLine line)
    {
        await Assert.That(line.PixelsPerDip).IsEqualTo(1.0);
        await Assert.That(line.HasOverflowed).IsFalse();
        await Assert.That(line.HasCollapsed).IsFalse();
        await Assert.That(line.IsTruncated).IsFalse();
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.NewlineLength).IsEqualTo(1);
        await Assert.That(line.Start).IsEqualTo(0.0);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(Height);
        await Assert.That(line.TextHeight).IsEqualTo(line.Height);
        await Assert.That(line.MarkerHeight).IsEqualTo(line.Height);
        await Assert.That(line.Baseline).IsEqualTo(Baseline);
        await Assert.That(line.TextBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.MarkerBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.Extent).IsEqualTo(0.0);
        await Assert.That(line.OverhangLeading).IsEqualTo(0.0);
        await Assert.That(line.OverhangTrailing).IsEqualTo(0.0);
        await Assert.That(line.OverhangAfter).IsEqualTo(-line.Height);
    }

    /// <summary>Records callbacks and supplies a selected terminal run.</summary>
    /// <param name="endOfLine">Selects the line terminator for the first run.</param>
    private sealed class TerminalSource(bool endOfLine) : TextSource
    {
        /// <summary>Gets the first terminal run.</summary>
        internal TextRun First { get; } = endOfLine ? new TextEndOfLine(1) : new TextEndOfParagraph(1);

        /// <summary>Gets text run requests.</summary>
        internal List<int> Requests { get; } = [];

        /// <summary>Gets preceding text requests.</summary>
        internal List<int> PrecedingRequests { get; } = [];

        /// <summary>Gets text effect index requests.</summary>
        internal List<int> EffectRequests { get; } = [];

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            return textSourceCharacterIndex == Start ? First : new TextEndOfParagraph(1);
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
        {
            PrecedingRequests.Add(textSourceCharacterIndexLimit);
            return new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));
        }

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
        {
            EffectRequests.Add(textSourceCharacterIndex);
            return textSourceCharacterIndex;
        }
    }

    /// <summary>Supplies a terminal followed by one visible character and a paragraph terminator.</summary>
    /// <param name="endOfLine">Selects the first terminal type.</param>
    private sealed class FollowingTextSource(bool endOfLine) : TextSource
    {
        /// <summary>Gets the source callback indices.</summary>
        internal List<int> Requests { get; } = [];

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            return textSourceCharacterIndex switch
            {
                Start => endOfLine ? new TextEndOfLine(1) : new TextEndOfParagraph(1),
                Start + 1 => new TextCharacters("a", 0, 1, new RunProperties()),
                _ => new TextEndOfParagraph(1),
            };
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Provides the paragraph fixture.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Provides the Arial run fixture.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Arial fixture font size.</summary>
        private const double Size = 12;

        public override Typeface Typeface { get; } = new("Arial");

        public override double FontRenderingEmSize => Size;

        public override double FontHintingEmSize => Size;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
