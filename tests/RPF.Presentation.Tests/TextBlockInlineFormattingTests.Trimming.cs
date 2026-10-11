// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks collapsing through production formatted drawing commands.</summary>
public sealed partial class TextBlockInlineFormattingTests
{
    /// <summary>Checks prefix selection, word fallback and narrow collapsing widths.</summary>
    /// <param name="content">The source content.</param>
    /// <param name="trimming">The collapsing policy.</param>
    /// <param name="width">The allocated width.</param>
    /// <param name="expected">The visible content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ABCDEFGH", TextTrimming.CharacterEllipsis, 50, "ABCD…")]
    [Arguments("ABCDEFGH", TextTrimming.WordEllipsis, 50, "ABCD…")]
    [Arguments("ABC DEFG", TextTrimming.CharacterEllipsis, 60, "ABC D…")]
    [Arguments("ABC DEFG", TextTrimming.WordEllipsis, 60, "ABC…")]
    [Arguments("AB-CD-EFGH", TextTrimming.WordEllipsis, 50, "AB-…")]
    [Arguments("AB.CD.EFGH", TextTrimming.WordEllipsis, 50, "AB.C…")]
    [Arguments("AB/CDEFGH", TextTrimming.WordEllipsis, 50, "AB/…")]
    [Arguments("AB—CDEFGH", TextTrimming.WordEllipsis, 50, "AB—…")]
    [Arguments("AB\u00A0CDEFGH", TextTrimming.WordEllipsis, 50, "AB\u00A0C…")]
    [Arguments("AB\u202FCDEFGH", TextTrimming.WordEllipsis, 50, "AB\u202FC…")]
    [Arguments("A 甲乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲乙…")]
    [Arguments("甲乙ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲乙…")]
    [Arguments("AB, CDEFGHI", TextTrimming.WordEllipsis, 70, "AB,…")]
    [Arguments("AB\u200BCDEFGHI", TextTrimming.WordEllipsis, 70, "AB\u200B…")]
    [Arguments("Ae\u0301BCDEFG", TextTrimming.WordEllipsis, 30, "Ae\u0301…")]
    [Arguments("A😀BCDEFG", TextTrimming.WordEllipsis, 30, "A😀…")]
    [Arguments("A 𠀀𠀁𠀂𠀃𠀄", TextTrimming.WordEllipsis, 50, "A…")]
    [Arguments("𠀀𠀁ABCDEFGH", TextTrimming.WordEllipsis, 50, "𠀀𠀁AB…")]
    [Arguments("A あいうえおか", TextTrimming.WordEllipsis, 50, "A あい…")]
    [Arguments("あいABCDEFGH", TextTrimming.WordEllipsis, 50, "あい…")]
    [Arguments("A アイウエオカ", TextTrimming.WordEllipsis, 50, "A アイ…")]
    [Arguments("アイABCDEFGH", TextTrimming.WordEllipsis, 50, "アイ…")]
    [Arguments("A 甲（乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("A 甲）乙丙丁戊", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("甲）ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲）…")]
    [Arguments("A （甲乙丙丁戊", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A 甲「乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("甲」ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲」…")]
    [Arguments("アイーABCDEFGH", TextTrimming.WordEllipsis, 60, "アイー…")]
    [Arguments("A アーイウエオ", TextTrimming.WordEllipsis, 40, "A…")]
    public Task TrimmingSelectsVisiblePrefix(string content, TextTrimming trimming, double width, string expected) =>
        TrimmingSelectsVisiblePrefixForAdditionalBoundaries(content, trimming, width, expected);

    /// <summary>Checks prefix selection for additional word boundaries and narrow widths.</summary>
    /// <param name="content">The source content.</param>
    /// <param name="trimming">The collapsing policy.</param>
    /// <param name="width">The allocated width.</param>
    /// <param name="expected">The visible content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("A あぁいうえお", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A 甲『乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("甲』ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲』…")]
    [Arguments("A 甲【乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("甲】ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲】…")]
    [Arguments("A 甲、乙丙丁戊", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("甲、ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲、…")]
    [Arguments("A アッイウエオ", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A あゃいうえお", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A 甲 乙丙丁戊", TextTrimming.WordEllipsis, 60, "A 甲 乙…")]
    [Arguments("甲乙 ABCDEFGH", TextTrimming.WordEllipsis, 60, "甲乙…")]
    [Arguments("A 甲〈乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("A 甲〖乙丙丁戊", TextTrimming.WordEllipsis, 50, "A 甲…")]
    [Arguments("A 甲〉乙丙丁戊", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("甲〗ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲〗…")]
    [Arguments("甲。ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲。…")]
    [Arguments("甲々ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲々…")]
    [Arguments("A アヵイウエオ", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A アㇰイウエオ", TextTrimming.WordEllipsis, 40, "A…")]
    [Arguments("A 甲‘乙丙丁戊", TextTrimming.WordEllipsis, 50, "A…")]
    [Arguments("A 甲“乙丙丁戊", TextTrimming.WordEllipsis, 50, "A…")]
    [Arguments("A 甲«乙丙丁戊", TextTrimming.WordEllipsis, 50, "A…")]
    [Arguments("甲’ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲’AB…")]
    [Arguments("甲”ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲”AB…")]
    [Arguments("甲»ABCDEFGH", TextTrimming.WordEllipsis, 50, "甲»AB…")]
    [Arguments("ABCDEFGH", TextTrimming.CharacterEllipsis, 0, "…")]
    [Arguments("ABCDEFGH", TextTrimming.WordEllipsis, 5, "…")]
    [Arguments("ABC", TextTrimming.CharacterEllipsis, 30, "ABC")]
    [Arguments("AB  ", TextTrimming.CharacterEllipsis, 30, "AB  ")]
    [Arguments("ABCDEFGH", TextTrimming.None, 50, "ABCDEFGH")]
    public async Task TrimmingSelectsVisiblePrefixForAdditionalBoundaries(string content, TextTrimming trimming, double width, string expected)
    {
        var target = new TextBlock { Text = content, FontSize = SmallSize, TextTrimming = trimming };
        Layout(target, width);
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo(expected);
        await Assert.That(target.Text).IsEqualTo(content);
    }

    /// <summary>Preserves complete text elements across physical inline boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmingPreservesGraphemesAcrossRunBoundaries()
    {
        const double Width = 40;
        var target = new TextBlock { FontSize = SmallSize, TextTrimming = TextTrimming.CharacterEllipsis };
        target.Inlines.Add(new Run("Ae"));
        target.Inlines.Add(new Run("\u0301😀BC"));
        Layout(target, Width);
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo("Ae\u0301😀…");
    }

    /// <summary>Uses host symbol formatting while retaining the original tall baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmingSymbolUsesHostFontAndBrush()
    {
        const double Width = 50;
        const int SymbolIndex = 1;
        var target = new TextBlock { FontSize = SmallSize, Foreground = Brushes.Blue, TextTrimming = TextTrimming.CharacterEllipsis };
        target.Inlines.Add(new Run("ABCDEFGH") { FontSize = LargeSize, Foreground = Brushes.Red });
        Layout(target, Width);
        var commands = Draw(target);
        await Assert.That(ConcatenateText(commands)).IsEqualTo("AB…");
        await Assert.That(commands[0].Text.FontSize).IsEqualTo(LargeSize);
        await Assert.That(commands[SymbolIndex].Text.FontSize).IsEqualTo(SmallSize);
        await Assert.That(commands[SymbolIndex].Text.Foreground).IsEqualTo(Brushes.Blue);
        await Assert.That(commands[SymbolIndex].Origin.Y + commands[SymbolIndex].Text.Baseline)
            .IsEqualTo(commands[0].Origin.Y + commands[0].Text.Baseline);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeSize);
    }

    /// <summary>Collapses the remaining wrapped paragraph on its last displayed line.</summary>
    /// <param name="wrapping">The wrapping policy.</param>
    /// <param name="height">The parent height.</param>
    /// <param name="expected">The displayed content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextWrapping.Wrap, 10, "ABC…")]
    [Arguments(TextWrapping.Wrap, 20, "ABCDEFG…")]
    [Arguments(TextWrapping.WrapWithOverflow, 10, "ABC…")]
    [Arguments(TextWrapping.Wrap, 0, "ABC…")]
    public async Task TrimmingCollapsesLastVisibleWrappedLine(TextWrapping wrapping, double height, string expected)
    {
        const double Width = 50;
        const string Content = "ABC DEFG HIJK";
        var target = new TextBlock { Text = Content, FontSize = SmallSize, TextWrapping = wrapping, TextTrimming = TextTrimming.CharacterEllipsis };
        target.Measure(new(Width, height));
        target.Arrange(new(0, 0, Width, height));
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo(expected);
    }

    /// <summary>Resets paragraph collapsing after the parent height increases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmingRemeasuresAfterConstraintAndPolicyChanges()
    {
        const double Width = 50;
        var target = new TextBlock { Text = "ABC DEFG HIJK", FontSize = SmallSize, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis };
        target.Measure(new(Width, SmallSize));
        target.Arrange(new(0, 0, Width, SmallSize));
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo("ABC…");
        Layout(target, Width);
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo("ABCDEFGHIJK");
        target.TextWrapping = TextWrapping.NoWrap;
        target.TextTrimming = TextTrimming.None;
        Layout(target, Width);
        await Assert.That(ConcatenateText(Draw(target))).IsEqualTo(target.Text);
    }
}
