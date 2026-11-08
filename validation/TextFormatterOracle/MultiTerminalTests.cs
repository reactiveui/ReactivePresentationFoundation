// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Records native WPF behavior for multi-character terminal-only runs.</summary>
public sealed class MultiTerminalTests
{
    /// <summary>Line width.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>Starting position for cache probes.</summary>
    private const int CacheStart = 4;

    /// <summary>Probes metrics, spans, caret movement, and bounds on a terminal-only line.</summary>
    /// <param name="start">Starting source index.</param>
    /// <param name="length">Terminal run length.</param>
    /// <param name="cached">Whether to supply a cache.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(0, 2, false)]
    [Arguments(7, 2, false)]
    [Arguments(7, 2, true)]
    [Arguments(0, 5, false)]
    [Arguments(7, 5, false)]
    [Arguments(7, 5, true)]
    public async Task MultiTerminalProbe(int start, int length, bool cached)
    {
        var observations = new List<string>();
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        var source = new TerminalSource(length);
        using var line = cached
            ? formatter.FormatLine(source, start, ParagraphWidth, new ParagraphProperties(), null, new())
            : formatter.FormatLine(source, start, ParagraphWidth, new ParagraphProperties(), null);
        observations.Add($"type={line.GetType().FullName} length={line.Length} newline={line.NewlineLength} trailing={line.TrailingWhitespaceLength} dependent={line.DependentLength}");
        observations.Add(FormattableString.Invariant($"width={line.Width:R} widthTrailing={line.WidthIncludingTrailingWhitespace:R}"));
        observations.Add(FormattableString.Invariant($"height={line.Height:R} baseline={line.Baseline:R} start={line.Start:R}"));
        observations.Add(FormattableString.Invariant($"textHeight={line.TextHeight:R} markerHeight={line.MarkerHeight:R}"));
        observations.Add(FormattableString.Invariant($"textBaseline={line.TextBaseline:R} markerBaseline={line.MarkerBaseline:R}"));
        observations.Add(FormattableString.Invariant($"extent={line.Extent:R} leading={line.OverhangLeading:R} trailingOverhang={line.OverhangTrailing:R} after={line.OverhangAfter:R}"));
        observations.Add($"overflow={line.HasOverflowed} collapsed={line.HasCollapsed} truncated={line.IsTruncated}");
        Record(observations, "spans", () => DescribeSpans(line, source));
        foreach (var distance in new[] { -1.0, 0.0, 1.0, ParagraphWidth })
        {
            Record(observations, $"distance {distance}", () => Describe(line.GetCharacterHitFromDistance(distance)));
        }

        for (var first = Math.Max(0, start - 1); first <= start + length + 1; first++)
        {
            foreach (var trailing in new[] { 0, 1 })
            {
                var hit = new CharacterHit(first, trailing);
                Record(observations, $"hit {first},{trailing}", () => DescribeHit(line, hit));
            }
        }

        for (var first = Math.Max(0, start - 1); first <= start + length + 1; first++)
        {
            foreach (var count in new[] { -1, 0, 1, length })
            {
                Record(observations, $"bounds {first},{count}", () => DescribeBounds(line, first, count));
            }
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-terminal-{start}-{length}-{cached}.txt"), observations);
        await VerifyLine(line, source, start, length);
    }

    /// <summary>Records the full formatter path selected by an explicit line height.</summary>
    /// <param name="length">The terminal length.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(5)]
    public async Task MultiTerminalFullLineProbe(int length)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        var source = new TerminalSource(length);
        using var line = formatter.FormatLine(source, 0, ParagraphWidth, new ParagraphProperties(true), null);
        var observations = new List<string>
        {
            $"type={line.GetType().FullName} length={line.Length} newline={line.NewlineLength} trailing={line.TrailingWhitespaceLength} dependent={line.DependentLength}",
            FormattableString.Invariant($"width={line.Width:R} height={line.Height:R} baseline={line.Baseline:R}"),
        };
        Record(observations, "spans", () => DescribeSpans(line, source));
        Record(observations, "hit", () => DescribeHit(line, new(0, 0)));
        Record(observations, "bounds", () => DescribeBounds(line, 0, length));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-terminal-full-{length}.txt"), observations);
        await Assert.That(line.GetType().FullName).IsEqualTo("MS.Internal.TextFormatting.TextMetrics+FullTextLine");
        await Assert.That(line.Length).IsEqualTo(length);
        await Assert.That(line.NewlineLength).IsEqualTo(length);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(length);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.GetTextRunSpans().Count).IsEqualTo(1);
        await Assert.That(line.GetTextRunSpans()[0].Length).IsEqualTo(length);
        await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, source.Terminal)).IsTrue();
    }

    /// <summary>Records extreme requested bounds lengths on a short simple terminal line.</summary>
    /// <returns>A task representing the probe.</returns>
    [Test]
    public async Task ExtremeBoundsLengths()
    {
        const int Start = 7;
        const int Length = 5;
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(Length), Start, ParagraphWidth, new ParagraphProperties(), null);
        var results = new List<string>();
        foreach (var first in new[] { Start, Start + 1, Start + Length })
        {
            Record(results, $"max {first}", () => DescribeBounds(line, first, int.MaxValue));
            Record(results, $"min {first}", () => DescribeBounds(line, first, int.MinValue));
            var exception = await Assert.That(() => line.GetTextBounds(first, int.MaxValue)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(exception!.ParamName).IsEqualTo("cpFirst");
            var bounds = line.GetTextBounds(first, int.MinValue);
            await Assert.That(bounds.Count).IsEqualTo(1);
            await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
            await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
            await Assert.That(bounds[0].TextRunBounds).IsNull();
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "multi-extreme-bounds.txt"), results);
        await Assert.That(results.Count).IsEqualTo(Length + 1);
    }

    /// <summary>Records cached interior retrieval and min/max behavior for terminal runs.</summary>
    /// <param name="length">The terminal length.</param>
    /// <param name="lineEnd">Whether the initial run is an end of line.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(2, false)]
    [Arguments(5, false)]
    [Arguments(2, true)]
    [Arguments(5, true)]
    public async Task MultiTerminalCacheInteriorAndWidths(int length, bool lineEnd)
    {
        const int ExpectedResults = 6;
        using var formatter = TextFormatter.Create();
        var source = new CacheSource(length, lineEnd);
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        var results = new List<string>();
        Record(results, "initial", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        Record(results, "interior", () => DescribeCachedLine(formatter, source, cache, CacheStart + 1, properties));
        var other = new CacheSource(length, lineEnd);
        Record(results, "other-source", () => DescribeCachedLine(formatter, other, cache, CacheStart + 1, properties));
        var uncached = new CacheSource(length, lineEnd);
        Record(results, "width-uncached", () => DescribeWidth(formatter, uncached, null, properties));
        var cached = new CacheSource(length, lineEnd);
        var widthCache = new TextRunCache();
        Record(results, "width-first", () => DescribeWidth(formatter, cached, widthCache, properties));
        Record(results, "width-again", () => DescribeWidth(formatter, cached, widthCache, properties));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-cache-{length}-{lineEnd}.txt"), results);
        await Assert.That(results.Count).IsEqualTo(ExpectedResults);
        await Assert.That(results[0]).IsEqualTo($"initial: length={length} newline={length} span={length} same=True requests={CacheStart}");
        await Assert.That(results[1]).IsEqualTo($"interior: length={length - 1} newline={length - 1} span={length - 1} same=True requests={CacheStart}");
        await Assert.That(results[2]).IsEqualTo($"other-source: length={length - 1} newline={length - 1} span={length - 1} same=False requests=");
        await Assert.That(results[3]).IsEqualTo($"width-uncached: min=0 max=0 requests={CacheStart}");
        await Assert.That(results[4]).IsEqualTo($"width-first: min=0 max=0 requests={CacheStart}");
        await Assert.That(results[5]).IsEqualTo($"width-again: min=0 max=0 requests={CacheStart}");
    }

    /// <summary>Records boundary invalidation for adjacent runs with shared or distinct identity.</summary>
    /// <param name="lineEnd">Whether runs are ends of line.</param>
    /// <param name="shared">Whether callbacks return the same run instance.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MultiTerminalAdjacentChange(bool lineEnd, bool shared)
    {
        const int Length = 2;
        const int ExpectedResults = 5;
        const int DistinctRequests = 4;
        using var formatter = TextFormatter.Create();
        var source = new CacheSource(Length, lineEnd) { Shared = shared };
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        var results = new List<string>();
        Record(results, "first", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        Record(results, "second", () => DescribeCachedLine(formatter, source, cache, CacheStart + Length, properties));
        cache.Change(CacheStart + Length, 0, 0);
        Record(results, "after-change-first", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        Record(results, "after-change-second", () => DescribeCachedLine(formatter, source, cache, CacheStart + Length, properties));
        cache.Invalidate();
        Record(results, "after-invalidate", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-adjacent-{lineEnd}-{shared}.txt"), results);
        await Assert.That(results.Count).IsEqualTo(ExpectedResults);
        await Assert.That(source.Requests.Count).IsEqualTo(shared ? ExpectedResults : DistinctRequests);
        await Assert.That(results[2].EndsWith(shared ? "requests=4,6,4" : "requests=4,6", StringComparison.Ordinal)).IsTrue();
        await Assert.That(results[3].EndsWith(shared ? "requests=4,6,4,6" : "requests=4,6,6", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Records reentrant use of a cache during the source callback.</summary>
    /// <param name="lineEnd">Whether the run is an end of line.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultiTerminalReentrantCache(bool lineEnd)
    {
        const int Length = 2;
        const int ExpectedResults = 3;
        using var outer = TextFormatter.Create();
        using var inner = TextFormatter.Create();
        var source = new CacheSource(Length, lineEnd);
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        var results = new List<string>();
        source.OnFirstRequest = () => Record(results, "inner", () => DescribeCachedLine(inner, source, cache, CacheStart, properties));
        Record(results, "outer", () => DescribeCachedLine(outer, source, cache, CacheStart, properties));
        Record(results, "after", () => DescribeCachedLine(outer, source, cache, CacheStart, properties));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-reentrant-{lineEnd}.txt"), results);
        await Assert.That(results.Count).IsEqualTo(ExpectedResults);
        await Assert.That(source.Requests.Count).IsEqualTo(Length);
    }

    /// <summary>Records an outer fetch that overlaps a later reentrantly populated cache span.</summary>
    /// <param name="lineEnd">Whether runs are ends of line.</param>
    /// <param name="shared">Whether inner and outer callbacks return the same object.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MultiTerminalOverlappingFetch(bool lineEnd, bool shared)
    {
        const int Length = 5;
        const int Offset = 2;
        const int ExpectedResults = 5;
        using var outer = TextFormatter.Create();
        using var inner = TextFormatter.Create();
        var source = new CacheSource(Length, lineEnd) { AllTerminal = true };
        var innerSource = shared ? source : new CacheSource(Length, lineEnd) { AllTerminal = true };
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        var results = new List<string>();
        source.OnFirstRequest = () => Record(results, "inner", () => DescribeCachedLine(inner, innerSource, cache, CacheStart + Offset, properties));
        Record(results, "outer", () => DescribeCachedLine(outer, source, cache, CacheStart, properties));
        var probe = new CacheSource(Length, lineEnd) { AllTerminal = true };
        Record(results, "old-suffix", () => DescribeCachedLine(outer, probe, cache, CacheStart + Length, properties));
        Record(results, "overlap", () => DescribeCachedLine(outer, probe, cache, CacheStart + Offset, properties));
        Record(results, "outer-start", () => DescribeCachedLine(outer, probe, cache, CacheStart, properties));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-overlap-{lineEnd}-{shared}.txt"), results);
        await Assert.That(results.Count).IsEqualTo(ExpectedResults);
        await Assert.That(probe.Requests.Count).IsEqualTo(1);
        await Assert.That(probe.Requests[0]).IsEqualTo(CacheStart + Length);
        await Assert.That(results[2]).IsEqualTo("old-suffix: length=5 newline=5 span=5 same=True requests=9");
        await Assert.That(results[3]).IsEqualTo("overlap: length=3 newline=3 span=3 same=False requests=9");
        await Assert.That(results[4]).IsEqualTo("outer-start: length=5 newline=5 span=5 same=False requests=9");
    }

    /// <summary>Records invalidation at offsets surrounding a cached terminal span.</summary>
    /// <param name="lineEnd">Whether to use an end-of-line run.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultiTerminalChangeBoundaries(bool lineEnd)
    {
        const int Length = 5;
        const int AdditionalOffsets = 3;
        const int RefetchedCount = 2;
        using var formatter = TextFormatter.Create();
        var properties = new ParagraphProperties();
        var results = new List<string>();
        for (var index = CacheStart - 1; index <= CacheStart + Length + 1; index++)
        {
            var source = new CacheSource(Length, lineEnd);
            var cache = new TextRunCache();
            _ = DescribeCachedLine(formatter, source, cache, CacheStart, properties);
            cache.Change(index, 0, 0);
            Record(results, $"change={index}", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
            await Assert.That(source.Requests.Count).IsEqualTo(index < CacheStart + Length ? RefetchedCount : 1);
        }

        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-change-{lineEnd}.txt"), results);
        await Assert.That(results.Count).IsEqualTo(Length + AdditionalOffsets);
    }

    /// <summary>Records changes or invalidation during a source callback.</summary>
    /// <param name="lineEnd">Whether to use an end-of-line run.</param>
    /// <param name="invalidate">Whether to invalidate rather than change the cache.</param>
    /// <returns>A task representing the probe.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MultiTerminalReentrantMutation(bool lineEnd, bool invalidate)
    {
        const int Length = 5;
        const int RefetchedCount = 2;
        using var formatter = TextFormatter.Create();
        var source = new CacheSource(Length, lineEnd);
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        source.OnFirstRequest = invalidate ? cache.Invalidate : () => cache.Change(CacheStart, 0, 0);
        var results = new List<string>();
        Record(results, "first", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        Record(results, "second", () => DescribeCachedLine(formatter, source, cache, CacheStart, properties));
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, $"multi-mutation-{lineEnd}-{invalidate}.txt"), results);
        await Assert.That(source.Requests.Count).IsEqualTo(invalidate ? RefetchedCount : 1);
    }

    /// <summary>Formats a cached line and describes run length and callbacks.</summary>
    /// <param name="formatter">Formatter to use.</param>
    /// <param name="source">Source of the terminal.</param>
    /// <param name="cache">Run cache.</param>
    /// <param name="index">Starting source index.</param>
    /// <param name="properties">Paragraph properties.</param>
    /// <returns>The observation.</returns>
    private static string DescribeCachedLine(TextFormatter formatter, CacheSource source, TextRunCache cache, int index, TextParagraphProperties properties)
    {
        using var line = formatter.FormatLine(source, index, ParagraphWidth, properties, null, cache);
        var spans = line.GetTextRunSpans();
        return $"length={line.Length} newline={line.NewlineLength} span={spans[0].Length} same={ReferenceEquals(spans[0].Value, source.Run)} requests={string.Join(',', source.Requests)}";
    }

    /// <summary>Measures min/max width and records callbacks.</summary>
    /// <param name="formatter">Formatter to use.</param>
    /// <param name="source">Source of runs.</param>
    /// <param name="cache">Optional run cache.</param>
    /// <param name="properties">Paragraph properties.</param>
    /// <returns>The observation.</returns>
    private static string DescribeWidth(TextFormatter formatter, CacheSource source, TextRunCache? cache, TextParagraphProperties properties)
    {
        var width = cache is null
            ? formatter.FormatMinMaxParagraphWidth(source, CacheStart, properties)
            : formatter.FormatMinMaxParagraphWidth(source, CacheStart, properties, cache);
        return FormattableString.Invariant($"min={width.MinWidth:R} max={width.MaxWidth:R} requests={string.Join(',', source.Requests)}");
    }

    /// <summary>Verifies the observed terminal metrics and navigation.</summary>
    /// <param name="line">The formatted line.</param>
    /// <param name="source">The terminal source.</param>
    /// <param name="start">The starting source index.</param>
    /// <param name="length">The terminal length.</param>
    /// <returns>A task representing the assertions.</returns>
    private static async Task VerifyLine(TextLine line, TerminalSource source, int start, int length)
    {
        await Assert.That(line.GetType().FullName).IsEqualTo("MS.Internal.TextFormatting.SimpleTextLine");
        await Assert.That(line.Length).IsEqualTo(length);
        await Assert.That(line.NewlineLength).IsEqualTo(length);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(length);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(0.0);
        await Assert.That(line.GetTextRunSpans().Count).IsEqualTo(1);
        await Assert.That(line.GetTextRunSpans()[0].Length).IsEqualTo(length);
        await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, source.Terminal)).IsTrue();
        await Assert.That(line.GetCharacterHitFromDistance(ParagraphWidth)).IsEqualTo(new(start, 0));
        for (var index = start; index <= start + length; index++)
        {
            foreach (var trailing in new[] { 0, 1 })
            {
                var hit = new CharacterHit(index, trailing);
                await Assert.That(line.GetDistanceFromCharacterHit(hit)).IsEqualTo(0.0);
                await Assert.That(line.GetNextCaretCharacterHit(hit)).IsEqualTo(hit);
                await Assert.That(line.GetPreviousCaretCharacterHit(hit)).IsEqualTo(new(start, 0));
                await Assert.That(line.GetBackspaceCaretCharacterHit(hit)).IsEqualTo(new(start, 0));
            }
        }

        var invalid = await Assert.That(() => line.GetDistanceFromCharacterHit(new(start + length + 1, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(invalid!.ParamName).IsEqualTo("cpFirst");
        var bounds = line.GetTextBounds(start, length);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(bounds[0].TextRunBounds).IsNull();
        var empty = await Assert.That(() => line.GetTextBounds(start, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(empty!.ParamName).IsEqualTo("textLength");
    }

    /// <summary>Describes a character hit.</summary>
    /// <param name="hit">Character hit.</param>
    /// <returns>The description.</returns>
    private static string Describe(CharacterHit hit) => $"({hit.FirstCharacterIndex},{hit.TrailingLength})";

    /// <summary>Describes hit operations.</summary>
    /// <param name="line">Line to query.</param>
    /// <param name="hit">Character hit.</param>
    /// <returns>The description.</returns>
    private static string DescribeHit(TextLine line, CharacterHit hit) =>
        $"distance={line.GetDistanceFromCharacterHit(hit):R} next={Describe(line.GetNextCaretCharacterHit(hit))} " +
        $"previous={Describe(line.GetPreviousCaretCharacterHit(hit))} backspace={Describe(line.GetBackspaceCaretCharacterHit(hit))}";

    /// <summary>Describes run spans.</summary>
    /// <param name="line">Line to query.</param>
    /// <param name="source">Source of the terminal.</param>
    /// <returns>The description.</returns>
    private static string DescribeSpans(TextLine line, TerminalSource source)
    {
        var result = new List<string>();
        foreach (var span in line.GetTextRunSpans())
        {
            result.Add($"{span.Length}:{span.Value.GetType().Name}:{ReferenceEquals(span.Value, source.Terminal)}");
        }

        return string.Join(';', result);
    }

    /// <summary>Describes text bounds.</summary>
    /// <param name="line">Line to query.</param>
    /// <param name="first">First character index.</param>
    /// <param name="count">Signed character count.</param>
    /// <returns>The description.</returns>
    private static string DescribeBounds(TextLine line, int first, int count)
    {
        var result = new List<string>();
        foreach (var bound in line.GetTextBounds(first, count))
        {
            result.Add($"{bound.Rectangle}:{bound.FlowDirection}:runBoundsNull={bound.TextRunBounds is null}");
        }

        return string.Join(';', result);
    }

    /// <summary>Records a result or managed exception.</summary>
    /// <param name="observations">Destination for results.</param>
    /// <param name="label">Operation label.</param>
    /// <param name="operation">Operation to run.</param>
    private static void Record(List<string> observations, string label, Func<string> operation)
    {
        try
        {
            observations.Add($"{label}: {operation()}");
        }
        catch (Exception exception)
        {
            observations.Add($"{label}: {exception.GetType().Name} param={(exception as ArgumentException)?.ParamName}");
        }
    }

    /// <summary>Supplies a retained terminal run.</summary>
    /// <param name="length">The terminal length.</param>
    private sealed class TerminalSource(int length) : TextSource
    {
        /// <summary>Gets the run returned to WPF.</summary>
        internal TextEndOfParagraph Terminal { get; } = new(length);

        public override TextRun GetTextRun(int textSourceCharacterIndex) => Terminal;

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies bounded runs and records callbacks for cache probes.</summary>
    /// <param name="length">Length of each initial run.</param>
    /// <param name="lineEnd">Whether to use an end-of-line run.</param>
    private sealed class CacheSource(int length, bool lineEnd) : TextSource
    {
        /// <summary>Gets the retained run.</summary>
        internal TextRun Run { get; } = lineEnd ? new TextEndOfLine(length) : new TextEndOfParagraph(length);

        /// <summary>Gets requested source indices.</summary>
        internal List<int> Requests { get; } = [];

        /// <summary>Gets or sets a value indicating whether runs share identity.</summary>
        internal bool Shared { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether every callback returns a terminal run.</summary>
        internal bool AllTerminal { get; set; }

        /// <summary>Gets or sets the action for the first callback.</summary>
        internal Action? OnFirstRequest { get; set; }

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            var action = OnFirstRequest;
            OnFirstRequest = null;
            action?.Invoke();
            if (lineEnd && !AllTerminal && textSourceCharacterIndex != CacheStart && textSourceCharacterIndex != CacheStart + length)
            {
                return new TextEndOfParagraph(1);
            }

            if (Shared)
            {
                return Run;
            }

            return lineEnd ? new TextEndOfLine(length) : new TextEndOfParagraph(length);
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies fixture paragraph properties.</summary>
    /// <param name="full">Whether to request an explicit line height.</param>
    private sealed class ParagraphProperties(bool full = false) : TextParagraphProperties
    {
        /// <summary>Explicit line height that selects the full formatter.</summary>
        private const double ExplicitLineHeight = 14;

        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => full ? ExplicitLineHeight : 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Supplies fixture run properties.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Default fixture size.</summary>
        private const double FixtureSize = 12;

        public override Typeface Typeface { get; } = new("Arial");

        public override double FontRenderingEmSize => FixtureSize;

        public override double FontHintingEmSize => FixtureSize;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
