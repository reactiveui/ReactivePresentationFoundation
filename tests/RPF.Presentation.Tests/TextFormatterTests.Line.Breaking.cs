// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the pair rules of the line breaking algorithm through the smallest width of a paragraph, which is the width of its widest unbreakable unit.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The smallest width of a text follows the pair rules of the line breaking algorithm. Every character takes the width of a letter, so the width counts characters.</summary>
    /// <param name="text">The text.</param>
    /// <param name="characters">The number of characters of the widest unbreakable unit, without trailing spaces.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("AA!BB", 3)]
    [Arguments("AA,BB", 5)]
    [Arguments("AA/BB", 3)]
    [Arguments("AA(BB", 5)]
    [Arguments("AA)BB", 5)]
    [Arguments("(AA) BB", 4)]
    [Arguments("A-B", 2)]
    [Arguments("A-1", 3)]
    [Arguments("$AA", 3)]
    [Arguments("AA%", 3)]
    [Arguments("1,000.50%", 9)]
    [Arguments("AA\"BB", 5)]
    [Arguments("AA\x2014BB", 2)]
    [Arguments("\x4E00\x2060\x4E00", 3)]
    [Arguments("\x4E00\x3002\x4E00", 2)]
    [Arguments("\x4E00\x300C\x4E00", 2)]
    [Arguments("\xAC00\xAC01", 1)]
    [Arguments("A\x2026\x41", 2)]
    [Arguments("AA\x00A0BB", 5)]
    [Arguments("AA.\x4E00", 3)]
    [Arguments("A \x300C", 1)]
    public async Task SmallestWidthFollowsTheLineBreakingPairRules(string text, int characters)
    {
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(text, new LineRun()).End(), 0, new LineParagraph());
        var letter = LineAdvance("A");
        await Assert.That(widths.MinWidth).IsEqualTo(letter * characters).Within(LineTolerance);
    }

    /// <summary>A line breaks after a solidus, so the text that follows moves to the next line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappingBreaksAfterTheSolidus()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("AA/BBB", new LineRun()).End();
        using var first = FormatTextLine(source, 0, letter * (PairLength + PairLength), new());
        await Assert.That(first.Length).IsEqualTo(PairLength + 1);
    }
}
