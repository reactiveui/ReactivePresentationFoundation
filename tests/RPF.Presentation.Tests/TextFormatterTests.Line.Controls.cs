// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks invisible controls, discretionary breaks and cluster caret positions.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Invisible controls retain their source position without adding width.</summary>
    /// <param name="control">The embedded character.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\u00AD")]
    [Arguments("\u2060")]
    [Arguments("\uFEFF")]
    [Arguments("\u200B")]
    public async Task InvisibleControlHasItsOwnCaretStop(string control)
    {
        var source = new ScriptSource().Add($"A{control}B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 1))).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(1, 1));
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(control == "\u00AD" ? PairLength : PairLength + 1);
        await Assert.That(runs[^1].TextSourceCharacterIndex).IsEqualTo(PairLength);
    }

    /// <summary>A discretionary hyphen replaces the source character only when it fits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscretionaryHyphenUsesItsSourcePosition()
    {
        const string Prefix = "AB";
        var source = new ScriptSource().Add($"{Prefix}\u00ADAAAA", new LineRun()).End();
        using var expected = FormatTextLine(new ScriptSource().Add($"{Prefix}-", new LineRun()).End(), 0, WideParagraph, new());
        using var line = FormatTextLine(source, 0, expected.Width, new());
        await Assert.That(line.Length).IsEqualTo(Prefix.Length + 1);
        await Assert.That(line.Width).IsEqualTo(expected.Width).Within(LineTolerance);
        await Assert.That(line.IsTruncated).IsFalse();
        await Assert.That(line.GetDistanceFromCharacterHit(new(Prefix.Length, 1))).IsEqualTo(expected.Width).Within(LineTolerance);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs[^1].TextSourceCharacterIndex).IsEqualTo(Prefix.Length);
        using var narrow = FormatTextLine(source, 0, LineAdvance(Prefix), new());
        await Assert.That(narrow.Width).IsEqualTo(LineAdvance(Prefix)).Within(LineTolerance);
        await Assert.That(narrow.Length).IsEqualTo(line.Length);
        await Assert.That(narrow.IsTruncated).IsTrue();
    }

    /// <summary>A joiner shares the preceding letter's advance without consuming additional space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JoinerSharesTheLetterAdvance()
    {
        var source = new ScriptSource().Add("A\u200DB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var midpoint = LineAdvance("A") / PairLength;
        await Assert.That(line.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 1))).IsEqualTo(midpoint).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(midpoint).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 1))).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(1, 1));
    }

    /// <summary>Simple clusters divide their advance across repeated joiners and retain the next glyph run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedJoinersDivideOnlyTheirOwnCluster()
    {
        var source = new ScriptSource().Add("A\u200D\u200DB\u200DA", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(ThreeLetters);
        await Assert.That(runs[0].TextSourceLength).IsEqualTo(ThreeLetters);
        await Assert.That(runs[1].TextSourceLength).IsEqualTo(PairLength);
        await Assert.That(line.Width).IsEqualTo(LineAdvance("ABA")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(LineAdvance("A") / ThreeLetters).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(ThreeLetters, 1))).IsEqualTo(LineAdvance("A") + (LineAdvance("B") / PairLength)).Within(LineTolerance);
    }

    /// <summary>Near the fit threshold WPF examines the next cluster beyond the first overflowing letter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DependencyIncludesTheLookaheadMargin()
    {
        var source = new ScriptSource().Add("AAAA", new LineRun()).End();
        using var line = FormatTextLine(source, 0, LineAdvance("AA") - (1 / LineIdeal), new());
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.DependentLength).IsEqualTo(PairLength);
        await Assert.That(line.IsTruncated).IsTrue();
    }
}
