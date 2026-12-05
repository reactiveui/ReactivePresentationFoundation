// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the pair and sequence rules LB4 to LB31 of Unicode Standard Annex 14 at the level where a break between two code points is decided
/// (every code point is a cluster, no fonts are involved) against lines of <c>LineBreakTest.txt</c> of Unicode 15.1.0, and the class tables
/// that are generated from the Unicode 15.1.0 data files. The whole file was run once (see the validation catalog); these are the permanent checks.
/// </summary>
public sealed partial class LineBreakConformanceTests
{
    /// <summary>The mark of a position where a line may not end.</summary>
    private const string NoBreakMark = "×";

    /// <summary>The mark of a position where a line may end.</summary>
    private const string BreakMark = "÷";

    /// <summary>One line of the conformance file for each rule from LB4 to LB14: the lines break as the file says.</summary>
    /// <param name="rule">The number of the rule in the comments of the file.</param>
    /// <param name="line">The line without its comment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("4.0", "× 000B ÷ 1B05 ÷")]
    [Arguments("5.01", "× 000D × 000A ÷")]
    [Arguments("5.02", "× 000D ÷ 1B05 ÷")]
    [Arguments("5.03", "× 000A ÷ 1B05 ÷")]
    [Arguments("5.04", "× 0085 ÷ 1B05 ÷")]
    [Arguments("6.0", "× 1B05 × 000B ÷")]
    [Arguments("7.01", "× 1B05 × 0020 ÷")]
    [Arguments("7.02", "× 1B05 × 200B ÷")]
    [Arguments("8.0", "× 200B ÷ 1B05 ÷")]
    [Arguments("8.1", "× 200D × 1B05 ÷")]
    [Arguments("9.0", "× 1B05 × 0001 ÷")]
    [Arguments("11.01", "× 1B05 × 2060 ÷")]
    [Arguments("11.02", "× 2060 × 1B05 ÷")]
    [Arguments("12.0", "× 00A0 × 1B05 ÷")]
    [Arguments("12.1", "× 1B05 × 00A0 ÷")]
    [Arguments("12.2", "× 1B05 × 0308 × 00A0 ÷")]
    [Arguments("12.3", "× 0001 × 00A0 ÷")]
    [Arguments("13.01", "× 1B05 × 0021 ÷")]
    [Arguments("13.02", "× 1B05 × 007D ÷")]
    [Arguments("13.03", "× 1B05 × 0308 × 007D ÷")]
    [Arguments("13.04", "× 0001 × 007D ÷")]
    [Arguments("14.0", "× 2329 × 1B05 ÷")]
    public async Task RulesLb4ToLb14BreakAsTheConformanceFileSays(string rule, string line)
    {
        await Assert.That(FindMismatch(rule, line)).IsEqualTo(string.Empty);
    }

    /// <summary>One line of the conformance file for each rule from LB15 to LB24: the lines break as the file says.</summary>
    /// <param name="rule">The number of the rule in the comments of the file.</param>
    /// <param name="line">The line without its comment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("15.11", "× 00AB × 1B05 ÷")]
    [Arguments("15.21", "× 1B05 × 00BB ÷")]
    [Arguments("16.0", "× 007D × 17D6 ÷")]
    [Arguments("17.0", "× 2014 × 2014 ÷")]
    [Arguments("18.0", "× 0020 ÷ 1B05 ÷")]
    [Arguments("19.01", "× 1B05 × 0022 ÷")]
    [Arguments("19.02", "× 0022 × 1B05 ÷")]
    [Arguments("20.01", "× 1B05 ÷ FFFC ÷")]
    [Arguments("20.02", "× FFFC ÷ 1B05 ÷")]
    [Arguments("21.1", "× 05D0 × 002D × 05D0 ÷")]
    [Arguments("21.01", "× 1B05 × 0009 ÷")]
    [Arguments("21.02", "× 1B05 × 002D ÷")]
    [Arguments("21.2", "× 002F × 05D0 ÷")]
    [Arguments("21.03", "× 1B05 × 17D6 ÷")]
    [Arguments("21.04", "× 00B4 × 1B05 ÷")]
    [Arguments("22.0", "× 1B05 × 2024 ÷")]
    [Arguments("23.02", "× 0023 × 0030 ÷")]
    [Arguments("23.03", "× 0030 × 0023 ÷")]
    [Arguments("23.12", "× 0024 × 1B50 ÷")]
    [Arguments("23.13", "× 1B50 × 0025 ÷")]
    [Arguments("24.02", "× 0025 × 0023 ÷")]
    [Arguments("24.03", "× 0023 × 0025 ÷")]
    public async Task RulesLb15ToLb24BreakAsTheConformanceFileSays(string rule, string line)
    {
        await Assert.That(FindMismatch(rule, line)).IsEqualTo(string.Empty);
    }

    /// <summary>One line of the conformance file for each rule from LB25 to LB31: the lines break as the file says.</summary>
    /// <param name="rule">The number of the rule in the comments of the file.</param>
    /// <param name="line">The line without its comment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("25.01", "× 0025 × 0030 ÷")]
    [Arguments("25.02", "× 002D × 0030 ÷")]
    [Arguments("25.03", "× 0030 × 002C ÷")]
    [Arguments("25.04", "× 0030 × 007D ÷")]
    [Arguments("25.05", "× 0030 × 0025 ÷")]
    [Arguments("26.01", "× 1100 × AC00 ÷")]
    [Arguments("26.02", "× AC00 × 11A8 ÷")]
    [Arguments("26.03", "× AC01 × 11A8 ÷")]
    [Arguments("27.01", "× AC00 × 0025 ÷")]
    [Arguments("27.02", "× 0024 × AC00 ÷")]
    [Arguments("28.0", "× 0023 × 0023 ÷")]
    [Arguments("28.11", "× 11003 × 1B05 ÷")]
    [Arguments("28.12", "× 1B05 × 1BF2 ÷")]
    [Arguments("28.13", "× 25CC × 1B44 × 1B2C ÷")]
    [Arguments("28.14", "× 1BD7 × 1BEC ÷ 1BD2 × 1BEA × 1BC9 × 1BF3 ÷ 1BC2 × 1BE7 × 1BC9 × 1BF3 ÷")]
    [Arguments("29.0", "× 002C × 0023 ÷")]
    [Arguments("30.01", "× 0023 × 0028 ÷")]
    [Arguments("30.02", "× 0029 × 0023 ÷")]
    [Arguments("30.11", "× 1F1E6 × 1F1E6 ÷")]
    [Arguments("30.12", "× 1F1F7 × 1F1FA × 200B ÷ 1F1F8 × 1F1EA ÷")]
    [Arguments("30.13", "× 1F1F7 × 1F1FA ÷ 1F1F8 ÷")]
    [Arguments("30.21", "× 261D × 1F3FB ÷")]
    [Arguments("30.22", "× 1F02C × 1F3FF ÷")]
    [Arguments("999.0", "× 1B05 ÷ 1B05 ÷")]
    public async Task RulesLb25ToLb31BreakAsTheConformanceFileSays(string rule, string line)
    {
        await Assert.That(FindMismatch(rule, line)).IsEqualTo(string.Empty);
    }

    /// <summary>The lines that failed before the class tables came from the data files and the rules followed the file now break as it says.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryLineThatFailedBeforeBreaksAsTheFileSays()
    {
        List<string> mismatches = [];
        for (var index = 0; index < FailedBefore.Length; index++)
        {
            var mismatch = FindMismatch("failed before", FailedBefore[index]);
            if (mismatch.Length != 0)
            {
                mismatches.Add(mismatch);
            }
        }

        await Assert.That(string.Join('\n', mismatches)).IsEqualTo(string.Empty);
    }

    /// <summary>The line break class of a code point comes from the data file, with the resolution of rule LB1.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="expected">The name of the class.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x0009, nameof(LineBreakClass.Tab))]
    [Arguments(0x0085, nameof(LineBreakClass.Newline))]
    [Arguments(0x00A1, nameof(LineBreakClass.Opening))]
    [Arguments(0x0378, nameof(LineBreakClass.Other))]
    [Arguments(0x0E01, nameof(LineBreakClass.Other))]
    [Arguments(0x0E31, nameof(LineBreakClass.CombiningMark))]
    [Arguments(0x1B05, nameof(LineBreakClass.Aksara))]
    [Arguments(0x1B44, nameof(LineBreakClass.Virama))]
    [Arguments(0x1BF2, nameof(LineBreakClass.ViramaFinal))]
    [Arguments(0x11003, nameof(LineBreakClass.AksaraPrebase))]
    [Arguments(0x1BC0, nameof(LineBreakClass.AksaraStart))]
    [Arguments(0x094D, nameof(LineBreakClass.CombiningMark))]
    [Arguments(0x25CC, nameof(LineBreakClass.DottedCircle))]
    [Arguments(0x3041, nameof(LineBreakClass.Nonstarter))]
    [Arguments(0x2000, nameof(LineBreakClass.BreakAfter))]
    [Arguments(0x20C1, nameof(LineBreakClass.Prefix))]
    [Arguments(0x2A6E0, nameof(LineBreakClass.Ideograph))]
    [Arguments(0x3FFFD, nameof(LineBreakClass.Ideograph))]
    [Arguments(0x1F02C, nameof(LineBreakClass.Ideograph))]
    [Arguments(0x1F1E6, nameof(LineBreakClass.RegionalIndicator))]
    [Arguments(0x10FFFF, nameof(LineBreakClass.Other))]
    public async Task ClassComesFromTheDataFile(int codePoint, string expected)
    {
        await Assert.That(LineBreakClasses.GetClass(codePoint).ToString()).IsEqualTo(expected);
    }

    /// <summary>The properties that rules LB15a, LB15b, LB19, LB30 and LB30b need come from the data files.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertiesOfRulesComeFromTheDataFiles()
    {
        await Assert.That(LineBreakClasses.IsWide(0x3000)).IsTrue();
        await Assert.That(LineBreakClasses.IsWide(0xFF61)).IsTrue();
        await Assert.That(LineBreakClasses.IsWide(0x20000)).IsTrue();
        await Assert.That(LineBreakClasses.IsWide(0x0041)).IsFalse();
        await Assert.That(LineBreakClasses.IsInitialQuote(0x201C)).IsTrue();
        await Assert.That(LineBreakClasses.IsInitialQuote(0x201D)).IsFalse();
        await Assert.That(LineBreakClasses.IsFinalQuote(0x201D)).IsTrue();
        await Assert.That(LineBreakClasses.IsFinalQuote(0x00BB)).IsTrue();
        await Assert.That(LineBreakClasses.IsUnassignedPictographic(0x1F02C)).IsTrue();
        await Assert.That(LineBreakClasses.IsUnassignedPictographic(0x1F1E6)).IsFalse();
        await Assert.That(LineBreakClasses.IsUnassignedPictographic(0x00A9)).IsFalse();
    }

    /// <summary>The spaces of the class break after still hang at the end of a line, and no-break spaces do not.</summary>
    /// <param name="text">The text of one cluster.</param>
    /// <param name="hangs">Whether the cluster hangs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(" ", true)]
    [Arguments("\t", true)]
    [Arguments("　", true)]
    [Arguments(" ", true)]
    [Arguments(" ", false)]
    [Arguments(" ", false)]
    [Arguments("A", false)]
    [Arguments("-", false)]
    public async Task SpaceSeparatorsOfTheBreakAfterClassHang(string text, bool hangs)
    {
        await Assert.That(BreakInfo.ForCluster(text, 0, text.Length).Hanging).IsEqualTo(hangs);
    }

    /// <summary>A combining mark that follows a base allows no break before it, whatever the class of the base allows (rule LB9).</summary>
    /// <param name="line">The line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("× 4E00 × 0308 ÷ 4E00 ÷")]
    [Arguments("× 0041 × 0308 × 0041 ÷")]
    [Arguments("× 0020 ÷ 0308 ÷ 4E00 ÷")]
    public async Task CombiningMarkStaysWithItsBase(string line)
    {
        await Assert.That(FindMismatch("LB9", line)).IsEqualTo(string.Empty);
    }

    /// <summary>Compares the break positions of a line of the conformance file with the decisions of the line breaking rules.</summary>
    /// <param name="label">What the line stands for, for the message.</param>
    /// <param name="line">The line without its comment.</param>
    /// <returns>An empty string when every inner position agrees, otherwise a description of the first that does not.</returns>
    private static string FindMismatch(string label, string line)
    {
        List<int> codePoints = [];
        List<bool> expected = [];
        foreach (var token in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token is NoBreakMark or BreakMark)
            {
                expected.Add(token == BreakMark);
            }
            else
            {
                codePoints.Add(int.Parse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
            }
        }

        var actual = FindBreaks(codePoints);
        for (var index = 1; index < codePoints.Count; index++)
        {
            if (actual[index] != expected[index])
            {
                return $"{label}: {line}: expected {(expected[index] ? BreakMark : NoBreakMark)} at position {index}";
            }
        }

        return string.Empty;
    }

    /// <summary>Decides every position between two code points, each of which is a cluster.</summary>
    /// <param name="codePoints">The code points.</param>
    /// <returns>For every code point whether a line may end before it (the first is always false).</returns>
    private static bool[] FindBreaks(List<int> codePoints)
    {
        var text = new StringBuilder();
        var starts = new int[codePoints.Count + 1];
        for (var index = 0; index < codePoints.Count; index++)
        {
            starts[index] = text.Length;
            _ = text.Append(char.ConvertFromUtf32(codePoints[index]));
        }

        starts[codePoints.Count] = text.Length;
        var value = text.ToString();
        var result = new bool[codePoints.Count];
        BreakInfo previous = default;
        for (var index = 0; index < codePoints.Count; index++)
        {
            var current = BreakInfo.ForCluster(value, starts[index], starts[index + 1]).Follow(previous, index > 0);
            result[index] = index > 0 && BreakInfo.Decide(previous, current) != BreakDecision.No;
            previous = current;
        }

        return result;
    }
}
