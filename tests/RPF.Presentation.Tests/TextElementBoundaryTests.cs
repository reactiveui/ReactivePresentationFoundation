// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that rounding an offset to a text element boundary gives what parsing the whole text gives, including the offsets outside the text.</summary>
public sealed class TextElementBoundaryTests
{
    /// <summary>The flags that find the internal method.</summary>
    private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The number of random texts.</summary>
    private const int RandomTexts = 400;

    /// <summary>The longest random text.</summary>
    private const int LongestText = 24;

    /// <summary>The multiplier of the linear congruential sequence.</summary>
    private const uint Multiplier = 1_664_525U;

    /// <summary>The increment of the linear congruential sequence.</summary>
    private const uint Increment = 1_013_904_223U;

    /// <summary>The seed of the random texts.</summary>
    private const uint Seed = 20_260_101;

    /// <summary>The units that the random texts are made of: letters, line ends, marks that combine, joiners, surrogate halves, symbols and jamo.</summary>
    private static readonly string[] Pieces =
    [
        "a", "b", " ", "\r", "\n", "\r\n", "\t", "é", "é", "́", "‍", "😀", "\uD83D", "\uDE00", "👨‍👩‍👧",
        "🇩🇪", "🇫", "ᄀ", "ᅡ", "ᆨ", "क्षि", "؀", "©", "️", "กำ", "­", "ẍ̲",
    ];

    /// <summary>Rounding gives the result of parsing the whole text for every offset, in both directions, of fixed and of random texts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundingMatchesParsingTheWholeText()
    {
        var find = typeof(RichTextBox).Assembly.GetType("System.Windows.Controls.TextElementBoundary", throwOnError: true)!.GetMethod("Find", AnyStatic)!;
        var state = Seed;
        var texts = new List<string> { string.Empty, "a", "ab\r\ncd", "éé", "😀😀", string.Concat(Pieces) };
        for (var index = 0; index < RandomTexts; index++)
        {
            var count = 1 + Next(ref state, LongestText - 1);
            var pieces = new string[count];
            for (var piece = 0; piece < count; piece++)
            {
                pieces[piece] = Pieces[Next(ref state, Pieces.Length)];
            }

            texts.Add(string.Concat(pieces));
        }

        var mismatches = new List<string>();
        foreach (var text in texts)
        {
            for (var position = -1; position <= text.Length + 1; position++)
            {
                foreach (var forward in new[] { true, false })
                {
                    var expected = Reference(text, position, forward);
                    var actual = (int)find.Invoke(null, [text, position, forward])!;
                    if (actual != expected)
                    {
                        mismatches.Add($"UTF-16 {Convert.ToHexString(System.Text.Encoding.Unicode.GetBytes(text))} at {position} forward {forward}: {actual} instead of {expected}");
                    }
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    /// <summary>Draws the next number of a linear congruential sequence, which repeats on every run.</summary>
    /// <param name="state">The state of the sequence.</param>
    /// <param name="bound">The exclusive upper bound.</param>
    /// <returns>A number from zero up to the bound.</returns>
    private static int Next(ref uint state, int bound)
    {
        state = unchecked((state * Multiplier) + Increment);
        return (int)((state >> 8) % (uint)bound);
    }

    /// <summary>Rounds an offset by parsing the whole text, as the editor did before it looked only near the offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <param name="forward">Whether to round forward.</param>
    /// <returns>The rounded offset.</returns>
    private static int Reference(string text, int position, bool forward)
    {
        if (position == text.Length)
        {
            return position;
        }

        var previous = 0;
        foreach (var boundary in StringInfo.ParseCombiningCharacters(text))
        {
            if (boundary == position)
            {
                return position;
            }

            if (boundary > position)
            {
                return forward ? boundary : previous;
            }

            previous = boundary;
        }

        return forward ? text.Length : previous;
    }
}
