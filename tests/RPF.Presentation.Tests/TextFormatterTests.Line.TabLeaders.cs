// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the leader characters that fill a tab.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The number of ems of the tab stop of the leader tests.</summary>
    private const int LeaderStopLetters = 8;

    /// <summary>The leader character of the leader tests.</summary>
    private const char LeaderCharacter = '.';

    /// <summary>A tab with a leader draws the leader over the tab, and the glyph run enumeration lists the single leader character as the line services do.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATabLeaderIsDrawnOverTheTab()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("A\tB", new LineRun()).End();
        var stops = new List<TextTabProperties> { new(TextTabAlignment.Left, letter * LeaderStopLetters, LeaderCharacter, 0) };
        using var withLeader = FormatTextLine(source, 0, WideParagraph, new LineParagraph { Stops = stops });
        var plain = new List<TextTabProperties> { new(TextTabAlignment.Left, letter * LeaderStopLetters, 0, 0) };
        using var withoutLeader = FormatTextLine(source, 0, WideParagraph, new LineParagraph { Stops = plain });
        var drawn = RecordGeometries(withLeader);
        var drawnWithout = RecordGeometries(withoutLeader);
        var runs = new List<IndexedGlyphRun>(withLeader.GetIndexedGlyphRuns());
        var leader = runs.Find(static run => run.GlyphRun.Characters.Count == 1 && run.GlyphRun.Characters[0] == LeaderCharacter);
        await Assert.That(drawn.Count).IsEqualTo(drawnWithout.Count + 1);
        await Assert.That(leader).IsNotNull();
        await Assert.That(leader!.TextSourceLength).IsEqualTo(1);
        await Assert.That(withLeader.Width).IsEqualTo(withoutLeader.Width).Within(LineTolerance);
    }
}
