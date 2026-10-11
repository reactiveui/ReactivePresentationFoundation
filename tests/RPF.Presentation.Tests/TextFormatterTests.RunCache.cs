// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the terminal-only portable formatter run cache.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The later cached source position.</summary>
    private const int LaterSourceIndex = 7;

    /// <summary>The earlier cached source position.</summary>
    private const int EarlierSourceIndex = 2;

    /// <summary>The change position within an uncached gap.</summary>
    private const int GapChangeIndex = 4;

    /// <summary>The expected callback count for two fetches.</summary>
    private const int TwoCalls = 2;

    /// <summary>The expected callback count for three fetches.</summary>
    private const int ThreeCalls = 3;

    /// <summary>The expected callback count for four fetches.</summary>
    private const int FourCalls = 4;

    /// <summary>The terminator length that exceeds the supported end index.</summary>
    private const int UnsupportedTerminalLength = int.MaxValue;

    /// <summary>The initial source display scale.</summary>
    private const double InitialScale = 2;

    /// <summary>The second source display scale.</summary>
    private const double UpdatedScale = 3;

    /// <summary>Checks that a cache retains the actual run across sources, formatters and metric modes.</summary>
    /// <param name="paragraphTerminator">Whether the source terminates a paragraph instead of a line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CachedTerminatorIsSharedAcrossSourcesAndModesAndRefreshesRunScale(bool paragraphTerminator)
    {
        var properties = new RunProperties();
        var first = new CallbackSource(() => paragraphTerminator ? new TextEndOfParagraph(1, properties) : new TextEndOfLine(1, properties)) { PixelsPerDip = InitialScale };
        var second = new CallbackSource(static () => throw new InvalidOperationException()) { PixelsPerDip = UpdatedScale };
        var cache = new TextRunCache();
        using var ideal = TextFormatter.Create(TextFormattingMode.Ideal);
        using var display = TextFormatter.Create(TextFormattingMode.Display);
        var paragraph = new ParagraphProperties();
        var width = ideal.FormatMinMaxParagraphWidth(first, LaterSourceIndex, paragraph, cache);
        await Assert.That(properties.PixelsPerDip).IsEqualTo(InitialScale);
        await Assert.That(display.FormatMinMaxParagraphWidth(second, LaterSourceIndex, paragraph, cache)).IsEqualTo(width);
        await Assert.That(width.MinWidth).IsEqualTo(0.0);
        await Assert.That(width.MaxWidth).IsEqualTo(0.0);
        await Assert.That(properties.PixelsPerDip).IsEqualTo(UpdatedScale);
        await Assert.That(first.Calls).IsEqualTo(1);
        await Assert.That(second.Calls).IsEqualTo(0);
        cache.Invalidate();
        await Assert.That(() => ideal.FormatMinMaxParagraphWidth(second, LaterSourceIndex, paragraph, cache)).Throws<InvalidOperationException>();
        await Assert.That(second.Calls).IsEqualTo(1);
    }

    /// <summary>Checks the WPF change boundary without interpreting insertion or removal counts.</summary>
    /// <param name="index">The notified change position.</param>
    /// <param name="expectedCalls">The number of required fetches.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1, 1)]
    [Arguments(0, 2)]
    [Arguments(6, 2)]
    [Arguments(7, 2)]
    [Arguments(8, 1)]
    public async Task CacheChangeInvalidatesFromContainingSpan(int index, int expectedCalls)
    {
        using var formatter = TextFormatter.Create();
        var source = new CallbackSource(static () => new TextEndOfParagraph(1));
        var paragraph = new ParagraphProperties();
        var cache = new TextRunCache();
        _ = formatter.FormatMinMaxParagraphWidth(source, LaterSourceIndex, paragraph, cache);
        cache.Change(index, int.MinValue, int.MaxValue);
        _ = formatter.FormatMinMaxParagraphWidth(source, LaterSourceIndex, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks independent positions and WPF reference-based coalescing of adjacent terminators.</summary>
    /// <param name="shared">Whether adjacent positions return the same run instance.</param>
    /// <param name="expectedCalls">The expected number of source callbacks after changing the second position.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 3)]
    [Arguments(true, 4)]
    public async Task AdjacentCachedPositionsCoalesceOnlyForIdenticalRunReferences(bool shared, int expectedCalls)
    {
        var run = new TextEndOfParagraph(1);
        var source = new CallbackSource(() => shared ? run : new TextEndOfParagraph(1));
        var cache = new TextRunCache();
        var paragraph = new ParagraphProperties();
        using var formatter = TextFormatter.Create();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache);
        cache.Change(1, 0, 0);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks that changes in gaps preserve earlier runs and invalidate later runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangeInGapPreservesEarlierCachedTerminator()
    {
        using var formatter = TextFormatter.Create();
        var source = new CallbackSource(static () => new TextEndOfParagraph(1));
        var paragraph = new ParagraphProperties();
        var cache = new TextRunCache();
        _ = formatter.FormatMinMaxParagraphWidth(source, EarlierSourceIndex, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, LaterSourceIndex, paragraph, cache);
        cache.Change(GapChangeIndex, 0, 0);
        _ = formatter.FormatMinMaxParagraphWidth(source, EarlierSourceIndex, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(TwoCalls);
        _ = formatter.FormatMinMaxParagraphWidth(source, LaterSourceIndex, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
    }

    /// <summary>Checks that failed and unsupported source callbacks cannot populate the terminal cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedRunsAndSourceExceptionsAreNotCached()
    {
        var source = new CallbackSource(static () => new TextEndOfParagraph(UnsupportedTerminalLength));
        var paragraph = new ParagraphProperties();
        var cache = new TextRunCache();
        using var formatter = TextFormatter.Create();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache)).Throws<NotSupportedException>();
        source.Fetch = static () => throw new InvalidOperationException();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache)).Throws<InvalidOperationException>();
        source.Fetch = static () => new TextEndOfParagraph(UnsupportedTerminalLength);
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache)).Throws<NotSupportedException>();
        source.Fetch = static () => new TextEndOfParagraph(1);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(FourCalls);
    }

    /// <summary>Checks that paragraph guards still run before cache hits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CacheHitDoesNotBypassParagraphAndScaleGuards()
    {
        var source = new CallbackSource(static () => new TextEndOfParagraph(1));
        var cache = new TextRunCache();
        using var formatter = TextFormatter.Create();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties(), cache);
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties { Alignment = (TextAlignment)(-1) }, cache)).Throws<NotSupportedException>();
        source.PixelsPerDip = 0;
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties(), cache)).Throws<NotSupportedException>();
        await Assert.That(source.Calls).IsEqualTo(1);
    }

    /// <summary>Checks cache lifetime when the source mutates its own cache while fetching a run.</summary>
    /// <param name="invalidate">Whether to detach storage instead of notifying a change.</param>
    /// <param name="expectedCalls">The required fetch count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 2)]
    public async Task ReentrantSourceMutationRespectsStorageLifetime(bool invalidate, int expectedCalls)
    {
        var cache = new TextRunCache();
        var source = new CallbackSource(() =>
        {
            if (invalidate)
            {
                cache.Invalidate();
            }
            else
            {
                cache.Change(0, 0, 0);
            }

            return new TextEndOfParagraph(1);
        });
        using var formatter = TextFormatter.Create();
        var paragraph = new ParagraphProperties();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks that an outer fetch clears the remaining overlapping span populated by a nested fetch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantSourceFetchClearsOverlappedSpanTail()
    {
        using var formatter = TextFormatter.Create();
        var cache = new TextRunCache();
        var paragraph = new ParagraphProperties();
        var shared = new TextEndOfParagraph(1);
        var source = new CallbackSource(() => shared);
        source.Fetch = () =>
        {
            source.Fetch = () => shared;
            _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
            _ = formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache);
            return new TextEndOfParagraph(1);
        };
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
        _ = formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(FourCalls);
    }

    /// <summary>A mutable source whose callbacks can exercise cache lifetime and failure behavior.</summary>
    /// <param name="fetch">The source callback.</param>
    private sealed class CallbackSource(Func<TextRun> fetch) : TextSource
    {
        /// <summary>Gets or sets the run callback.</summary>
        public Func<TextRun> Fetch { get; set; } = fetch;

        /// <summary>Gets the source callback count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Calls++;
            return Fetch();
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
