// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded terminal paragraph measurement independently of line alignment.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The two-character terminal length used for cached suffixes.</summary>
    private const int MinMaxShortTerminalLength = 2;

    /// <summary>The longer terminal length used for cached suffixes.</summary>
    private const int MinMaxLongTerminalLength = 5;

    /// <summary>Checks zero widths, cache suffixes and invalidation across the supported layout matrix.</summary>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <param name="wrapping">The paragraph wrapping.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextAlignment.Left, TextWrapping.Wrap)]
    [Arguments(TextAlignment.Left, TextWrapping.NoWrap)]
    [Arguments(TextAlignment.Left, TextWrapping.WrapWithOverflow)]
    [Arguments(TextAlignment.Right, TextWrapping.Wrap)]
    [Arguments(TextAlignment.Right, TextWrapping.NoWrap)]
    [Arguments(TextAlignment.Right, TextWrapping.WrapWithOverflow)]
    [Arguments(TextAlignment.Center, TextWrapping.Wrap)]
    [Arguments(TextAlignment.Center, TextWrapping.NoWrap)]
    [Arguments(TextAlignment.Center, TextWrapping.WrapWithOverflow)]
    public async Task TerminalMinMaxAcceptsAlignmentAndWrapping(TextAlignment alignment, TextWrapping wrapping)
    {
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            foreach (var paragraphEnd in new[] { false, true })
            {
                foreach (var length in new[] { 1, MinMaxShortTerminalLength, MinMaxLongTerminalLength })
                {
                    var source = new TerminalSource(paragraphEnd, length);
                    var cache = new TextRunCache();
                    var paragraph = new ParagraphProperties { Alignment = alignment, Wrapping = wrapping };
                    for (var offset = 0; offset < length; offset++)
                    {
                        var widths = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex + offset, paragraph, cache);
                        await Assert.That(widths.MinWidth).IsEqualTo(0.0);
                        await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
                    }

                    await Assert.That(source.RequestCount).IsEqualTo(1);
                    cache.Invalidate();
                    var fresh = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache);
                    await Assert.That(fresh.MaxWidth).IsEqualTo(0.0);
                    await Assert.That(source.RequestCount).IsEqualTo(TwoCalls);
                    var uncached = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph);
                    await Assert.That(uncached).IsEqualTo(fresh);
                    await Assert.That(source.RequestCount).IsEqualTo(ThreeCalls);
                }
            }
        }
    }

    /// <summary>Checks failed source callbacks and missing runs leave the new layout cache retryable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalMinMaxLayoutRetriesFailedSource()
    {
        using var formatter = TextFormatter.Create();
        var source = new CallbackSource(static () => throw new InvalidOperationException("source"));
        var cache = new TextRunCache();
        var paragraph = new ParagraphProperties { Alignment = TextAlignment.Center, Wrapping = TextWrapping.NoWrap };
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache)).Throws<InvalidOperationException>();
        source.Fetch = static () => null!;
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache)).Throws<ArgumentException>();
        source.Fetch = static () => new TextEndOfLine(MinMaxShortTerminalLength);
        var result = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache);
        source.Fetch = static () => throw new InvalidOperationException("cached");
        await Assert.That(formatter.FormatMinMaxParagraphWidth(source, TerminalIndex + 1, paragraph, cache)).IsEqualTo(result);
        await Assert.That(result.MinWidth).IsEqualTo(0.0);
        await Assert.That(result.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Calls).IsEqualTo(ThreeCalls);
    }

    /// <summary>Checks undefined enumeration values reject even a cached terminal before any source fetch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalMinMaxRejectsUndefinedLayoutBeforeSourceAccess()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var cache = new TextRunCache();
        _ = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, new ParagraphProperties(), cache);
        var unsupported = new[]
        {
            new ParagraphProperties { Alignment = (TextAlignment)(-1) },
            new ParagraphProperties { Wrapping = (TextWrapping)(-1) },
            new ParagraphProperties { Direction = (FlowDirection)(-1) },
        };
        foreach (var paragraph in unsupported)
        {
            await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache)).Throws<NotSupportedException>();
            await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, TerminalIndex + 1, paragraph)).Throws<NotSupportedException>();
        }

        await Assert.That(source.RequestCount).IsEqualTo(1);
    }

    /// <summary>Checks layouts that earlier measurement refused: only the indent shows in the width of an empty paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalMinMaxMeasuresIndentedAndRightToLeftParagraphs()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var empty = new[]
        {
            new ParagraphProperties { Alignment = TextAlignment.Justify },
            new ParagraphProperties { Direction = FlowDirection.RightToLeft },
            new ParagraphProperties { Height = 1 },
            new ParagraphProperties { ParagraphIndentation = 1 },
            new ParagraphProperties { Marker = new MarkerProperties() },
        };
        foreach (var paragraph in empty)
        {
            var widths = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph);
            await Assert.That(widths.MinWidth).IsEqualTo(0.0);
            await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
        }

        var indented = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, new ParagraphProperties { Indentation = 1 });
        await Assert.That(indented.MinWidth).IsEqualTo(1.0);
        await Assert.That(indented.MaxWidth).IsEqualTo(1.0);
    }

    /// <summary>Checks paragraph measurement retains previously accepted collapse and decoration settings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalMinMaxRetainsDecorationAndCollapseSettings()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var paragraphs = new[]
        {
            new ParagraphProperties { Collapsible = true },
            new ParagraphProperties { Decorations = new TextDecorationCollection { new TextDecoration() } },
            new ParagraphProperties { Run = new RunProperties { Decorations = new TextDecorationCollection { new TextDecoration() } } },
        };
        foreach (var paragraph in paragraphs)
        {
            var result = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph);
            await Assert.That(result.MinWidth).IsEqualTo(0.0);
            await Assert.That(result.MaxWidth).IsEqualTo(0.0);
        }

        await Assert.That(source.RequestCount).IsEqualTo(ThreeCalls);
    }
}
