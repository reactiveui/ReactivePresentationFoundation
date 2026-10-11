// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks single-character line terminators and their shared run cache.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Checks retained identity, scale propagation and measurement/line cache interoperability.</summary>
    /// <param name="mode">The metric mode.</param>
    /// <param name="measureFirst">Whether measurement populates the cache before formatting.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, false)]
    [Arguments(TextFormattingMode.Ideal, true)]
    [Arguments(TextFormattingMode.Display, false)]
    [Arguments(TextFormattingMode.Display, true)]
    public async Task EndOfLineSharesCacheAcrossFormattingAndMeasurement(TextFormattingMode mode, bool measureFirst)
    {
        var properties = new RunProperties();
        var terminal = new TextEndOfLine(1, properties);
        var source = new CallbackSource(() => terminal) { PixelsPerDip = InitialScale };
        var replacement = new CallbackSource(static () => throw new InvalidOperationException()) { PixelsPerDip = UpdatedScale };
        var paragraph = TerminalParagraph();
        var cache = new TextRunCache();
        using var formatter = TextFormatter.Create(mode);
        if (measureFirst)
        {
            var measured = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache);
            await Assert.That(measured.MinWidth).IsEqualTo(0.0);
            await Assert.That(measured.MaxWidth).IsEqualTo(0.0);
        }
        else
        {
            using var initial = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
            await Assert.That(ReferenceEquals(initial.GetTextRunSpans()[0].Value, terminal)).IsTrue();
        }

        await Assert.That(properties.PixelsPerDip).IsEqualTo(InitialScale);
        using var line = formatter.FormatLine(replacement, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        var width = formatter.FormatMinMaxParagraphWidth(replacement, TerminalIndex, paragraph, cache);
        await Assert.That(width.MinWidth).IsEqualTo(0.0);
        await Assert.That(width.MaxWidth).IsEqualTo(0.0);
        await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, terminal)).IsTrue();
        await Assert.That(line.GetTextLineBreak()).IsNull();
        await Assert.That(line.PixelsPerDip).IsEqualTo(UpdatedScale);
        await Assert.That(properties.PixelsPerDip).IsEqualTo(UpdatedScale);
        await Assert.That(source.Calls).IsEqualTo(1);
        await Assert.That(replacement.Calls).IsEqualTo(0);
        cache.Change(TerminalIndex, 0, 0);
        await Assert.That(() => formatter.FormatLine(replacement, TerminalIndex, ParagraphWidth, paragraph, null, cache)).Throws<InvalidOperationException>();
        await Assert.That(replacement.Calls).IsEqualTo(1);
    }

    /// <summary>Checks reference-based coalescing for line terminators as for paragraph terminators.</summary>
    /// <param name="shared">Whether both positions return the same run.</param>
    /// <param name="expectedCalls">The required number of callbacks.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 3)]
    [Arguments(true, 4)]
    public async Task EndOfLineCacheCoalescesOnlyIdenticalRunReferences(bool shared, int expectedCalls)
    {
        var terminal = new TextEndOfLine(1);
        var source = new CallbackSource(() => shared ? terminal : new TextEndOfLine(1));
        var cache = new TextRunCache();
        using var formatter = TextFormatter.Create();
        var paragraph = TerminalParagraph();
        using var first = formatter.FormatLine(source, 0, ParagraphWidth, paragraph, null, cache);
        using var second = formatter.FormatLine(source, 1, ParagraphWidth, paragraph, null, cache);
        cache.Change(1, 0, 0);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 1, paragraph, cache);
        await Assert.That(source.Calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks that line terminators with an overflowing end index cannot populate the cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndOfLineWithUnsupportedLengthDoesNotPopulateCache()
    {
        var source = new CallbackSource(static () => new TextEndOfLine(UnsupportedTerminalLength));
        var cache = new TextRunCache();
        var paragraph = TerminalParagraph();
        using var formatter = TextFormatter.Create();
        await Assert.That(() => formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache)).Throws<NotSupportedException>();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache)).Throws<NotSupportedException>();
        var terminal = new TextEndOfLine(1);
        source.Fetch = () => terminal;
        using var line = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, terminal)).IsTrue();
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
    }
}
