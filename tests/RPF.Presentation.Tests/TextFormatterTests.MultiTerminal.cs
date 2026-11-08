// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks multi-character terminal lines and effective cached suffix lengths.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Checks native-oracle terminal metrics, navigation and cache suffixes.</summary>
    /// <param name="length">The terminal run length.</param>
    /// <param name="paragraphEnd">Whether the run ends a paragraph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, false)]
    [Arguments(2, true)]
    [Arguments(5, false)]
    [Arguments(5, true)]
    public async Task MultiCharacterTerminalRetainsRunAndCachedSuffix(int length, bool paragraphEnd)
    {
        using var formatter = TextFormatter.Create();
        TextEndOfLine run = paragraphEnd ? new TextEndOfParagraph(length) : new TextEndOfLine(length);
        var source = new CallbackSource(() => run);
        var cache = new TextRunCache();
        var paragraph = TerminalParagraph();
        for (var offset = 0; offset < length; offset++)
        {
            using var line = formatter.FormatLine(source, TerminalIndex + offset, ParagraphWidth, paragraph, null, cache);
            var remaining = length - offset;
            await Assert.That(line.Length).IsEqualTo(remaining);
            await Assert.That(line.NewlineLength).IsEqualTo(remaining);
            await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(remaining);
            await Assert.That(line.GetTextRunSpans()[0].Length).IsEqualTo(remaining);
            await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, run)).IsTrue();
            await Assert.That(line.Width).IsEqualTo(0.0);
            var widths = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex + offset, paragraph, cache);
            await Assert.That(widths.MinWidth).IsEqualTo(0.0);
            await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
            await Assert.That(line.GetTextBounds(TerminalIndex + offset, remaining)[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
            for (var index = TerminalIndex + offset; index <= TerminalIndex + length; index++)
            {
                var hit = new CharacterHit(index, 1);
                await Assert.That(line.GetDistanceFromCharacterHit(hit)).IsEqualTo(0.0);
                await Assert.That(line.GetNextCaretCharacterHit(hit)).IsEqualTo(hit);
                await Assert.That(line.GetPreviousCaretCharacterHit(hit)).IsEqualTo(new(TerminalIndex + offset, 0));
                await Assert.That(line.GetBackspaceCaretCharacterHit(hit)).IsEqualTo(new(TerminalIndex + offset, 0));
            }

            await Assert.That(() => line.GetDistanceFromCharacterHit(new(TerminalIndex + length + 1, 0))).Throws<ArgumentOutOfRangeException>();
        }

        await Assert.That(source.Calls).IsEqualTo(1);
    }

    /// <summary>Checks that reference coalescing may extend a line beyond the original run length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoalescedTerminalSpanControlsLineLengthAndChangeBoundary()
    {
        using var formatter = TextFormatter.Create();
        const int RunLength = 2;
        var run = new TextEndOfParagraph(RunLength);
        var source = new CallbackSource(() => run);
        var cache = new TextRunCache();
        var paragraph = TerminalParagraph();
        _ = formatter.FormatMinMaxParagraphWidth(source, EarlierSourceIndex, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, GapChangeIndex, paragraph, cache);
        using var merged = formatter.FormatLine(source, EarlierSourceIndex, ParagraphWidth, paragraph, null, cache);
        using var suffix = formatter.FormatLine(source, EarlierSourceIndex + 1, ParagraphWidth, paragraph, null, cache);
        await Assert.That(merged.Length).IsEqualTo(RunLength + RunLength);
        await Assert.That(suffix.Length).IsEqualTo(RunLength + 1);
        await Assert.That(ReferenceEquals(merged.GetTextRunSpans()[0].Value, run)).IsTrue();
        await Assert.That(source.Calls).IsEqualTo(TwoCalls);
        cache.Change(GapChangeIndex, 0, 0);
        _ = formatter.FormatMinMaxParagraphWidth(source, EarlierSourceIndex, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
    }

    /// <summary>Checks the conservative end-index guard without retaining rejected source runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalEndIndexMustRemainRepresentable()
    {
        const int OverflowingLength = 2;
        using var formatter = TextFormatter.Create();
        var source = new CallbackSource(static () => new TextEndOfParagraph(OverflowingLength));
        var cache = new TextRunCache();
        var paragraph = TerminalParagraph();
        await Assert.That(() => formatter.FormatLine(source, int.MaxValue - 1, ParagraphWidth, paragraph, null, cache)).Throws<NotSupportedException>();
        source.Fetch = static () => new TextEndOfParagraph(1);
        using var line = formatter.FormatLine(source, int.MaxValue - 1, ParagraphWidth, paragraph, null, cache);
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.GetDistanceFromCharacterHit(new(int.MaxValue, 0))).IsEqualTo(0.0);
        var overflow = await Assert.That(() => line.GetTextBounds(int.MaxValue - 1, int.MaxValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(overflow!.ParamName).IsEqualTo("cpFirst");
        await Assert.That(line.GetTextBounds(int.MaxValue, -1)[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(line.GetTextBounds(int.MaxValue, int.MinValue)[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(source.Calls).IsEqualTo(TwoCalls);
    }

    /// <summary>Checks multi-character overlap populated during the outer source callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantMultiCharacterFetchDiscardsNestedOverlapTail()
    {
        const int Outer = 4;
        const int Inner = 6;
        const int RunLength = 5;
        const int Tail = 9;
        using var formatter = TextFormatter.Create();
        var cache = new TextRunCache();
        var paragraph = TerminalParagraph();
        var outerRun = new TextEndOfParagraph(RunLength);
        var innerRun = new TextEndOfParagraph(RunLength);
        var source = new CallbackSource(() => innerRun);
        source.Fetch = () =>
        {
            source.Fetch = () => innerRun;
            _ = formatter.FormatMinMaxParagraphWidth(source, Inner, paragraph, cache);
            return outerRun;
        };
        using var outer = formatter.FormatLine(source, Outer, ParagraphWidth, paragraph, null, cache);
        using var interior = formatter.FormatLine(source, Inner, ParagraphWidth, paragraph, null, cache);
        await Assert.That(interior.Length).IsEqualTo(Tail - Inner);
        await Assert.That(ReferenceEquals(interior.GetTextRunSpans()[0].Value, outerRun)).IsTrue();
        await Assert.That(source.Calls).IsEqualTo(TwoCalls);
        using var tail = formatter.FormatLine(source, Tail, ParagraphWidth, paragraph, null, cache);
        await Assert.That(tail.Length).IsEqualTo(RunLength);
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
    }

    /// <summary>Checks the native signed-count wraparound behavior without large allocations.</summary>
    /// <param name="offset">The requested position within the terminal line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(5)]
    public async Task TerminalBoundsPreserveNativeSignedCountValidation(int offset)
    {
        const int RunLength = 5;
        using var formatter = TextFormatter.Create();
        var source = new CallbackSource(static () => new TextEndOfParagraph(RunLength));
        using var line = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, TerminalParagraph(), null);
        var exception = await Assert.That(() => line.GetTextBounds(TerminalIndex + offset, int.MaxValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo("cpFirst");
        await Assert.That(line.GetTextBounds(TerminalIndex + offset, int.MinValue)[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
    }
}
