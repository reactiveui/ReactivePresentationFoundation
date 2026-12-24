// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Media.TextFormatting;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Checks hyphenation of lines through the lexical service of the paragraph properties and the pattern store.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The key of the tests that register hyphenation patterns, which are global.</summary>
    private const string HyphenationKey = "hyphenation";

    /// <summary>The word the hyphenation tests break.</summary>
    private const string LiangWord = "hyphenation";

    /// <summary>The word of the pattern file that has an exception.</summary>
    private const string ExceptionWord = "projector";

    /// <summary>The width of a line that holds the head of the word up to the second break and its hyphen, in letters.</summary>
    private const double WideHyphenLine = 7.5;

    /// <summary>The width of a line that holds only the first part of the word and a hyphen, in letters.</summary>
    private const double NarrowHyphenLine = 6.5;

    /// <summary>The width of a line shorter than the word hyphen, in letters.</summary>
    private const double ShortWordLine = 4.5;

    /// <summary>The width of a line that holds the exception word up to its hyphen, in letters.</summary>
    private const double ExceptionLine = 8.5;

    /// <summary>The number of characters before the second hyphenation opportunity of the word.</summary>
    private const int StemLength = 6;

    /// <summary>The number of letters of the stem and its hyphen.</summary>
    private const int StemWithHyphen = 7;

    /// <summary>The number of characters after the stem.</summary>
    private const int RestOfWord = 5;

    /// <summary>The number of characters before the first hyphenation opportunity of the word.</summary>
    private const int PrefixLength = 2;

    /// <summary>The number of letters of the prefix and its hyphen.</summary>
    private const int PrefixWithHyphen = 3;

    /// <summary>The number of characters a line of the word that is not hyphenated holds.</summary>
    private const int EmergencyLength = 7;

    /// <summary>The number of characters of a line that holds four letters of a short word.</summary>
    private const int ShortWordLength = 4;

    /// <summary>The number of characters before the hyphen of the exception word.</summary>
    private const int ExceptionLength = 7;

    /// <summary>The culture the hyphenation tests register patterns for.</summary>
    private static readonly CultureInfo HyphenationCulture = new("en-AU");

    /// <summary>Gets the patterns of the example in the paper of Liang that describes the algorithm, for the word hyphenation, and an exception word.</summary>
    private static ReadOnlySpan<byte> LiangPatterns => "% patterns of the example of Liang\n\\patterns{\nhy3ph he2n hena4 hen5at 1na n2at 1tio 2io o2n\n}\n\\hyphenation{\nproject-or\n}\n"u8;

    /// <summary>Hyphenation breaks a word where the patterns say, keeps the letters on both sides and ends the line with a hyphen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task AHyphenatedLineEndsWithAHyphenInsideTheWord()
    {
        RegisterLiangPatterns();
        try
        {
            var letter = LineAdvance("A");
            var source = new ScriptSource().Add(LiangWord, new LineRun { Locale = HyphenationCulture }).End();
            var paragraph = new LineParagraph();
            UseHyphenation(paragraph);
            using var line = FormatTextLine(source, 0, letter * WideHyphenLine, paragraph);
            await Assert.That(line.Length).IsEqualTo(StemLength);
            await Assert.That(line.Width).IsEqualTo(letter * StemWithHyphen).Within(LineTolerance);
            await Assert.That(line.DependentLength).IsEqualTo(RestOfWord);
            await Assert.That(line.HasOverflowed).IsFalse();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>A hyphen that does not fit moves the break to an earlier opportunity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task AHyphenThatDoesNotFitMovesTheBreakEarlier()
    {
        RegisterLiangPatterns();
        try
        {
            var letter = LineAdvance("A");
            var source = new ScriptSource().Add(LiangWord, new LineRun { Locale = HyphenationCulture }).End();
            var paragraph = new LineParagraph();
            UseHyphenation(paragraph);
            using var line = FormatTextLine(source, 0, letter * NarrowHyphenLine, paragraph);
            await Assert.That(line.Length).IsEqualTo(PrefixLength);
            await Assert.That(line.Width).IsEqualTo(letter * PrefixWithHyphen).Within(LineTolerance);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Without registered patterns, or for a culture that has none, a long word breaks as it did without hyphenation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task WordsOfACultureWithoutPatternsAreNotHyphenated()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add(LiangWord, new LineRun { Locale = HyphenationCulture }).End();
        var paragraph = new LineParagraph();
        UseHyphenation(paragraph);
        using var line = FormatTextLine(source, 0, letter * WideHyphenLine, paragraph);
        await Assert.That(line.Length).IsEqualTo(EmergencyLength);
        await Assert.That(line.DependentLength).IsEqualTo(1);
        await Assert.That(line.IsTruncated).IsTrue();
    }

    /// <summary>A word of fewer than seven characters is not hyphenated, as the line services of WPF leave it alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task ShortWordsAreNotHyphenated()
    {
        RegisterLiangPatterns();
        try
        {
            var letter = LineAdvance("A");
            var source = new ScriptSource().Add("hyphen", new LineRun { Locale = HyphenationCulture }).End();
            var paragraph = new LineParagraph();
            UseHyphenation(paragraph);
            using var line = FormatTextLine(source, 0, letter * ShortWordLine, paragraph);
            await Assert.That(line.Length).IsEqualTo(ShortWordLength);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>A pattern file registers for a culture and its sub cultures, and a culture can be removed again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task RegisteredPatternsServeSubCulturesAndCanBeRemoved()
    {
        var neutral = new CultureInfo("en");
        await using (var stream = new MemoryStream(LiangPatterns.ToArray()))
        {
            HyphenationPatterns.Register(neutral, stream);
        }

        try
        {
            var service = CreateHyphenator();
            var method = service.GetType().GetMethod("IsCultureSupported", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var supported = (bool)method.Invoke(service, [HyphenationCulture])!;
            var removed = HyphenationPatterns.Unregister(neutral);
            var supportedAfter = (bool)method.Invoke(service, [HyphenationCulture])!;
            await Assert.That(supported).IsTrue();
            await Assert.That(removed).IsTrue();
            await Assert.That(supportedAfter).IsFalse();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(neutral);
        }
    }

    /// <summary>An exception word of the pattern file breaks only where it is written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(HyphenationKey)]
    public async Task ExceptionWordsBreakWhereTheyAreWritten()
    {
        RegisterLiangPatterns();
        try
        {
            var letter = LineAdvance("A");
            var source = new ScriptSource().Add(ExceptionWord, new LineRun { Locale = HyphenationCulture }).End();
            var paragraph = new LineParagraph();
            UseHyphenation(paragraph);
            using var line = FormatTextLine(source, 0, letter * ExceptionLine, paragraph);
            await Assert.That(line.Length).IsEqualTo(ExceptionLength);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Registers the pattern file of the example for the test culture.</summary>
    private static void RegisterLiangPatterns()
    {
        using var stream = new MemoryStream(LiangPatterns.ToArray());
        HyphenationPatterns.Register(HyphenationCulture, stream);
    }

    /// <summary>Creates the portable hyphenator, which WPF keeps internal.</summary>
    /// <returns>The hyphenator.</returns>
    private static object CreateHyphenator()
    {
        var type = typeof(TextFormatter).Assembly.GetType("System.Windows.Media.TextFormatting.PatternHyphenator")!;
        return type.GetProperty("Instance", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
    }

    /// <summary>Gives paragraph properties the portable hyphenator through the internal property of WPF.</summary>
    /// <param name="paragraph">The properties.</param>
    private static void UseHyphenation(TextParagraphProperties paragraph) =>
        typeof(TextParagraphProperties).GetProperty("Hyphenator", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(paragraph, CreateHyphenator());
}
