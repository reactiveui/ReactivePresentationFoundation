// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace TextTrimmingOracle;

/// <summary>Checks native collapsing boundaries after mixed Unicode text.</summary>
[STAThreadExecutor]
public sealed class UnicodeTrimmingTests
{
    /// <summary>Supplies standard BMP small kana, including phonetic extensions.</summary>
    /// <returns>The individual kana.</returns>
    public static IEnumerable<string> SmallKana() => SplitCharacters("ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶㇰㇱㇲㇳㇴㇵㇶㇷㇸㇹㇺㇻㇼㇽㇾㇿ");

    /// <summary>Supplies standard Japanese opening punctuation.</summary>
    /// <returns>The individual punctuation characters.</returns>
    public static IEnumerable<string> OpeningPunctuation() => SplitCharacters("（〔［｛〈《「『【〖〘〚‘“｟«");

    /// <summary>Supplies standard Japanese closing punctuation and nonstarters.</summary>
    /// <returns>The individual punctuation characters.</returns>
    public static IEnumerable<string> ClosingPunctuation() => SplitCharacters("）〕］｝〉》」』】〗〙〛’”｠»、。，．・：；？！ー々ゝゞヽヾ");

    /// <summary>Checks word collapsing with a width derived from the fitting prefix.</summary>
    /// <param name="text">The overflowing source.</param>
    /// <param name="fitting">The prefix used to establish the available width.</param>
    /// <param name="expected">The native visible prefix followed by the symbol.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("A 甲乙丙丁戊", "A 甲乙", "A 甲乙…")]
    [Arguments("甲乙ABCDEFGH", "甲乙AB", "甲乙…")]
    [Arguments("AB, CDEFGHI", "AB, CD", "AB, …")]
    [Arguments("AB\u200BCDEFGHI", "AB\u200BCD", "AB\u200B…")]
    [Arguments("Ae\u0301BCDEFG", "Ae\u0301", "Ae\u0301…")]
    [Arguments("A😀BCDEFG", "A😀", "A😀…")]
    [Arguments("A 𠀀𠀁𠀂𠀃𠀄", "A 𠀀𠀁", "A …")]
    [Arguments("𠀀𠀁ABCDEFGH", "𠀀𠀁AB", "𠀀𠀁AB…")]
    [Arguments("A あいうえおか", "A あい", "A あい…")]
    [Arguments("あいABCDEFGH", "あいAB", "あい…")]
    [Arguments("A アイウエオカ", "A アイ", "A アイ…")]
    [Arguments("アイABCDEFGH", "アイAB", "アイ…")]
    [Arguments("A 甲（乙丙丁戊", "A 甲（", "A 甲…")]
    [Arguments("A 甲）乙丙丁戊", "A 甲", "A …")]
    [Arguments("甲）ABCDEFGH", "甲）AB", "甲）…")]
    [Arguments("A （甲乙丙丁戊", "A （", "A …")]
    [Arguments("A 甲「乙丙丁戊", "A 甲「", "A 甲…")]
    [Arguments("甲」ABCDEFGH", "甲」AB", "甲」…")]
    [Arguments("アイーABCDEFGH", "アイーAB", "アイー…")]
    [Arguments("A アーイウエオ", "A ア", "A …")]
    [Arguments("A あぁいうえお", "A あ", "A …")]
    [Arguments("A 甲『乙丙丁戊", "A 甲『", "A 甲…")]
    [Arguments("甲』ABCDEFGH", "甲』AB", "甲』…")]
    [Arguments("A 甲【乙丙丁戊", "A 甲【", "A 甲…")]
    [Arguments("甲】ABCDEFGH", "甲】AB", "甲】…")]
    [Arguments("A 甲、乙丙丁戊", "A 甲", "A …")]
    [Arguments("甲、ABCDEFGH", "甲、AB", "甲、…")]
    [Arguments("A アッイウエオ", "A ア", "A …")]
    [Arguments("A あゃいうえお", "A あ", "A …")]
    [Arguments("A 甲 乙丙丁戊", "A 甲 乙", "A 甲 乙…")]
    [Arguments("甲乙 ABCDEFGH", "甲乙 AB", "甲乙 …")]
    [Arguments("A 甲\u3000乙丙丁戊", "A 甲\u3000乙", "A 甲 乙…")]
    public async Task WordEllipsisMixedUnicodeRetainsNativeBoundary(string text, string fitting, string expected)
    {
        const double size = 20;
        const double tolerance = 0.1;
        const double extent = 1000;
        var typeface = new Typeface("Consolas");
        var formatted = new FormattedText($"{fitting}…", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, Brushes.Black, 1);
        var width = formatted.WidthIncludingTrailingWhitespace + tolerance;
        var target = new TextBlock { Text = text, FontFamily = typeface.FontFamily, FontSize = size, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.WordEllipsis };
        target.Measure(new(width, extent));
        target.Arrange(new(0, 0, width, extent));
        target.UpdateLayout();
        await Assert.That(Characters(VisualTreeHelper.GetDrawing(target))).IsEqualTo(expected);
    }

    /// <summary>Checks each standard Japanese small kana as a forbidden following character.</summary>
    /// <param name="character">The small kana.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(SmallKana))]
    public Task SmallKanaPreventsPrecedingCut(string character) =>
        WordEllipsisMixedUnicodeRetainsNativeBoundary($"A ア{character}イウエオ", "A ア", "A …");

    /// <summary>Checks standard Japanese opening punctuation remains with the following character.</summary>
    /// <param name="character">The opening punctuation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(OpeningPunctuation))]
    public Task OpeningPunctuationPreventsFollowingCut(string character)
    {
        const string JoiningQuotes = "‘“«";
        var expected = JoiningQuotes.Contains(character, StringComparison.Ordinal) ? "A …" : "A 甲…";
        return WordEllipsisMixedUnicodeRetainsNativeBoundary($"A 甲{character}乙丙丁戊", $"A 甲{character}", expected);
    }

    /// <summary>Checks Japanese closing punctuation remains with its preceding character.</summary>
    /// <param name="character">The closing punctuation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ClosingPunctuation))]
    public async Task ClosingPunctuationPreventsPrecedingCut(string character)
    {
        await WordEllipsisMixedUnicodeRetainsNativeBoundary($"A 甲{character}乙丙丁戊", "A 甲", "A …");
        const string JoiningQuotes = "’”»";
        var expected = JoiningQuotes.Contains(character, StringComparison.Ordinal) ? $"甲{character}AB…" : $"甲{character}…";
        await WordEllipsisMixedUnicodeRetainsNativeBoundary($"甲{character}ABCDEFGH", $"甲{character}AB", expected);
    }

    /// <summary>Separates a BMP character table into individual test inputs.</summary>
    /// <param name="characters">The source table.</param>
    /// <returns>The individual characters.</returns>
    private static IEnumerable<string> SplitCharacters(string characters)
    {
        foreach (var character in characters)
        {
            yield return character.ToString();
        }
    }

    /// <summary>Reads source characters from the retained glyph runs.</summary>
    /// <param name="drawing">The native drawing.</param>
    /// <returns>The retained source characters.</returns>
    private static string Characters(Drawing? drawing)
    {
        if (drawing is GlyphRunDrawing glyph)
        {
            return new(glyph.GlyphRun.Characters?.ToArray() ?? []);
        }

        var result = new StringBuilder();
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                _ = result.Append(Characters(child));
            }
        }

        return result.ToString();
    }
}
