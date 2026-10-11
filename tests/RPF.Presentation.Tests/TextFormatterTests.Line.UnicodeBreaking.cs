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
    [Arguments("A \x201DB", 2)]
    [Arguments("A\x201CB", 3)]
    [Arguments("\x4E00\x201C\x4E00", 3)]
    [Arguments("\x4E00\x201D\x4E00", 3)]
    public async Task SmallestWidthFollowsTheRemainingLineBreakingRules(string text, int characters)
    {
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(text, new LineRun()).End(), 0, new LineParagraph());
        var letter = LineAdvance("A");
        await Assert.That(widths.MinWidth).IsEqualTo(letter * characters).Within(LineTolerance);
    }

    /// <summary>
    /// The forms of LB28a keep an aksara with its virama and the aksara after it; two aksaras may break even when the second is followed by a joining
    /// virama (VI; only a final virama, VF, holds them together). Devanagari letters are letters in the Unicode data file, so they never break.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="together">Whether the text is one unbreakable unit.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\x0915\x0915", true)]
    [Arguments("\x0915\x094D\x0915", true)]
    [Arguments("\x1B05\x1B05", false)]
    [Arguments("\x1B05\x1B44\x1B05", true)]
    [Arguments("\x25CC\x1B44\x1B2C", true)]
    [Arguments("\U00011003\x1B05", true)]
    [Arguments("\x1BC0\x1BC0\x1BF2", true)]
    [Arguments("\x1B05\x1B05\x1B44", false)]
    public async Task SmallestWidthKeepsAksarasTogetherAsLb28aSays(string text, bool together)
    {
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(text, new LineRun()).End(), 0, new LineParagraph());
        if (together)
        {
            await Assert.That(widths.MinWidth).IsEqualTo(widths.MaxWidth).Within(LineTolerance);
        }
        else
        {
            await Assert.That(widths.MinWidth).IsLessThan(widths.MaxWidth - LineTolerance);
        }
    }

    /// <summary>LB15a and LB15b keep an initial quotation mark with the text after its spaces and a final one with the text before them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="unit">The widest unbreakable unit without trailing spaces, with a letter for every quotation mark (they take the width of a letter).</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\x201C B", "A B")]
    [Arguments("A \x201C B", "A B")]
    [Arguments("A \x201D B", "A A")]
    public async Task SmallestWidthKeepsQuotationMarksWithTheirSpaces(string text, string unit)
    {
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(text, new LineRun()).End(), 0, new LineParagraph());
        await Assert.That(widths.MinWidth).IsEqualTo(LineAdvance(unit)).Within(LineTolerance);
    }

    /// <summary>The minimum and the maximum cover every line of a paragraph, not only the first: the minimum is the widest unbreakable unit of any line and the maximum the widest line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxCoversEveryLineOfTheParagraph()
    {
        using var formatter = TextFormatter.Create();
        var source = new ScriptSource().Add("AA\nAAAA BB\nA", new LineRun()).End();
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph());
        await Assert.That(widths.MinWidth).IsEqualTo(LineAdvance("AAAA")).Within(LineTolerance);
        await Assert.That(widths.MaxWidth).IsEqualTo(LineAdvance("AAAA BB")).Within(LineTolerance);
    }
}
