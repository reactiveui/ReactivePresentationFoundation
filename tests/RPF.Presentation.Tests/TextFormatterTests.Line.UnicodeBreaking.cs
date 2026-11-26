// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the classes and rules of Unicode Standard Annex 14 that the first pair rules did not cover.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The smallest width of a text follows the Hangul, emoji, regional indicator, object and quotation rules. Every character takes the width of a letter.</summary>
    /// <param name="text">The text.</param>
    /// <param name="characters">The number of characters of the widest unbreakable unit.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\x1100\x1161", 2)]
    [Arguments("\x1100\x1161\x11A8", 3)]
    [Arguments("\x1100\x1100", 2)]
    [Arguments("\x1161\x11A8", 2)]
    [Arguments("\x11A8\x1100", 1)]
    [Arguments("\x00A5\xAC00", 2)]
    [Arguments("\xAC00%", 2)]
    [Arguments("\xAC00\xAC01\xAC02", 1)]
    [Arguments("\U0001F1E9\U0001F1EA\U0001F1EB\U0001F1EC", 2)]
    [Arguments("\U0001F1E9\U0001F1EA\U0001F1EB", 2)]
    [Arguments("\x261D\U0001F3FB", 2)]
    [Arguments("\x261D\x261D", 1)]
    [Arguments("A\xFFFCB", 1)]
    [Arguments("\x00A5\x4E00", 2)]
    [Arguments("\x4E00%", 2)]
    [Arguments("\x00A5\x0041", 2)]
    [Arguments("A\x00A5", 2)]
    [Arguments("\x5E74\x00A5", 1)]
    [Arguments("A\x2060\x0042", 3)]
    [Arguments("A\x200B\x0042", 2)]
    [Arguments("\x201C\x0041\x201D", 3)]
    public async Task SmallestWidthFollowsTheRemainingLineBreakingRules(string text, int characters)
    {
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(text, new LineRun()).End(), 0, new LineParagraph());
        var letter = LineAdvance("A");
        await Assert.That(widths.MinWidth).IsEqualTo(letter * characters).Within(LineTolerance);
    }
}
