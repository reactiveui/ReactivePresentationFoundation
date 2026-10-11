// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the limits of one line and the runs the formatter does not know.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The number of characters of text a line takes before it is cut.</summary>
    private const int LineCharacterLimit = 9600;

    /// <summary>The paragraph width of the tests that must not wrap.</summary>
    private const double UnboundedParagraph = 1_000_000;

    /// <summary>The number of characters a lazy source returns in one run.</summary>
    private const int LimitChunk = 1000;

    /// <summary>The length of a hidden run that is longer than any text.</summary>
    private const int HugeHidden = 5_000_000;

    /// <summary>The length of the text before the hidden run of the unknown kind.</summary>
    private const int PlainLength = 2;

    /// <summary>The length of a carriage return and line feed.</summary>
    private const int LineBreakLength = 2;

    /// <summary>The length of a short hidden run.</summary>
    private const int ShortHidden = 100;

    /// <summary>A run of a kind the formatter does not define is treated as hidden text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownRunKindIsHidden()
    {
        const int Hidden = PlainLength + 1;
        var source = new ScriptSource().Add("AB", new LineRun()).Add(new CustomRun(Hidden)).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Length).IsEqualTo(PlainLength + Hidden + EndLength);
        await Assert.That(line.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PlainLength + Hidden, 0))).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
    }

    /// <summary>A line takes 9600 characters of text and the rest goes to the next line.</summary>
    /// <param name="wrap">Whether the paragraph wraps.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task LineIsCutAfterTheLimit(bool wrap)
    {
        var paragraph = new LineParagraph { Wrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap };
        var source = new LimitSource(0, LineCharacterLimit + 1);
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        using var first = formatter.FormatLine(source, 0, UnboundedParagraph, paragraph, null);
        await Assert.That(first.Length).IsEqualTo(LineCharacterLimit);
        using var second = formatter.FormatLine(source, LineCharacterLimit, UnboundedParagraph, paragraph, null);
        await Assert.That(second.Length).IsEqualTo(1 + EndLength);
    }

    /// <summary>A line of exactly 9600 characters is not cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineOfExactlyTheLimitIsNotCut()
    {
        var source = new LimitSource(0, LineCharacterLimit);
        using var line = FormatLimit(source, 0, new());
        await Assert.That(line.Length).IsEqualTo(LineCharacterLimit + EndLength);
    }

    /// <summary>The end of the line after 9600 characters does not count as text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreakAfterTheLimitStaysOnTheLine()
    {
        var source = new ScriptSource().Add($"{new string('A', LineCharacterLimit)}\r\nB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, UnboundedParagraph, new());
        await Assert.That(line.Length).IsEqualTo(LineCharacterLimit + LineBreakLength);
    }

    /// <summary>Hidden text before the text does not count and does not make the line fail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenTextDoesNotCountTowardsTheLimit()
    {
        var source = new LimitSource(HugeHidden, LineCharacterLimit);
        using var line = FormatLimit(source, 0, new());
        await Assert.That(line.Length).IsEqualTo(HugeHidden + LineCharacterLimit + EndLength);
        var smaller = new LimitSource(ShortHidden, LineCharacterLimit + 1);
        using var cut = FormatLimit(smaller, 0, new());
        await Assert.That(cut.Length).IsEqualTo(ShortHidden + LineCharacterLimit);
    }

    /// <summary>Text the font has glyphs for draws from the origin of its line, and text that needs a glyph the font lacks does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NominalTextDrawsFromTheTopOfItsLine()
    {
        using var nominal = FormatTextLine(new ScriptSource().Add("AB", new LineRun()).End(), 0, WideParagraph, new());
        using var missing = FormatTextLine(new ScriptSource().Add("AF", new LineRun()).End(), 0, WideParagraph, new());
        var simple = new List<IndexedGlyphRun>(nominal.GetIndexedGlyphRuns()!);
        var other = new List<IndexedGlyphRun>(missing.GetIndexedGlyphRuns()!);
        await Assert.That(simple.Count).IsGreaterThan(0);
        await Assert.That(other.Count).IsGreaterThan(0);
        await Assert.That(simple[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(0.0);
        await Assert.That(other[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(missing.Baseline).Within(LineTolerance);
        await Assert.That(missing.Baseline).IsGreaterThan(0.0);
    }

    /// <summary>Formats a line of a limit source with a very wide paragraph.</summary>
    /// <param name="source">The source.</param>
    /// <param name="first">The first index.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <returns>The line.</returns>
    private static TextLine FormatLimit(LimitSource source, int first, LineParagraph paragraph)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        return formatter.FormatLine(source, first, UnboundedParagraph, paragraph, null);
    }

    /// <summary>A run that is not one of the run types of the formatter.</summary>
    private sealed class CustomRun : TextRun
    {
        /// <summary>The length of the run.</summary>
        private readonly int _length;

        /// <summary>Initializes a new instance of the <see cref="CustomRun"/> class.</summary>
        /// <param name="length">The length.</param>
        public CustomRun(int length) => _length = length;

        /// <inheritdoc/>
        public override CharacterBufferReference CharacterBufferReference => default;

        /// <inheritdoc/>
        public override int Length => _length;

        /// <inheritdoc/>
        public override TextRunProperties? Properties => null;
    }

    /// <summary>A source that returns a hidden run, then the text in chunks, then the end of the paragraph.</summary>
    /// <param name="hidden">The length of the hidden run.</param>
    /// <param name="text">The number of characters of text.</param>
    private sealed class LimitSource(int hidden, int text) : TextSource
    {
        /// <summary>The properties of the text.</summary>
        private readonly LineRun _properties = new();

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            if (textSourceCharacterIndex < hidden)
            {
                return new TextHidden(hidden - textSourceCharacterIndex);
            }

            var offset = textSourceCharacterIndex - hidden;
            if (offset >= text)
            {
                return new TextEndOfParagraph(1);
            }

            var count = Math.Min(LimitChunk, text - offset);
            return new TextCharacters(new string('A', count), 0, count, _properties);
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
