// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Hunspell options COMPOUNDSYLLABLE, SYLLABLENUM, COMPOUNDMORESUFFIXES and FULLSTRIP of affix files.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellSyllableTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>The word list of three words that can be parts of a compound word.</summary>
    private const string ThreeCompoundWords = "3\nfoo/X\nbar/X\nbaz/X\n";

    /// <summary>A compound word of four words whose last part has two syllables.</summary>
    private const string FourWords = "foobarbazfoo";

    /// <summary>A compound word of three words whose last part, <c>bazo</c>, has two syllables.</summary>
    private const string LongLastPart = "foobarbazo";

    /// <summary>The start of the affix files of the Hungarian tests: two words at most, or four syllables.</summary>
    private const string HungarianHeader = $"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 4 aeiou\nLANG hu_HU\n";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>
    /// A compound word with more words than <c>COMPOUNDWORDMAX</c> is accepted while the syllables of its last part, the vowels of <c>COMPOUNDSYLLABLE</c>, stay within the
    /// limit; the other parts are not counted. The expected errors are the output of <c>hunspell -l</c> 1.7.2.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundSyllableLetsMoreWordsPassWithinTheLimit()
    {
        const string text = "foobarbaz foobarbazfoo foobar bazbarfoo";
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\n", ThreeCompoundWords);
        var withoutSyllables = ErrorsOf(text);
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 1 aeiou\n", ThreeCompoundWords);
        var withLimitOfOne = ErrorsOf(text);
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 4 aeiou\n", ThreeCompoundWords);
        var withLimitOfFour = ErrorsOf(text);

        await Assert.That(withoutSyllables).IsEquivalentTo(["foobarbaz", FourWords, "bazbarfoo"]);
        await Assert.That(withLimitOfOne).IsEquivalentTo([FourWords, "bazbarfoo"]);
        await Assert.That(withLimitOfFour).IsEmpty();
    }

    /// <summary>For Hungarian (<c>LANG hu_HU</c>) the syllables of every part are counted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HungarianCountsTheSyllablesOfEveryPart()
    {
        Register(HungarianHeader, ThreeCompoundWords);

        await Assert.That(ErrorsOf("foobarbaz foobarbazfoo bazbarfoo")).IsEquivalentTo([FourWords]);
    }

    /// <summary>
    /// For Hungarian the vowels a suffix adds are not counted when the suffix allows no further affix, and are when it does; a last part whose stem has the flag <c>I</c>
    /// and not <c>J</c> counts one syllable less.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HungarianSuffixesAndStemFlagsChangeTheCount()
    {
        const string suffixedWords = "3\nfoo/X\nbar/X\nbaz/Xc\n";
        Register($"{HungarianHeader}SFX c Y 1\nSFX c 0 os .\n", suffixedWords);
        var finalSuffix = ErrorsOf("foobarbazos barbazos");
        Register($"{HungarianHeader}SFX c Y 1\nSFX c 0 os/Y .\nSFX Y Y 1\nSFX Y 0 t .\n", suffixedWords);
        var continuedSuffix = ErrorsOf("foobarbazos barbazos");
        Register(HungarianHeader, "3\nfoo/X\nbar/X\nbazo/X\n");
        var plainStem = ErrorsOf(LongLastPart);
        Register(HungarianHeader, "3\nfoo/X\nbar/X\nbazo/XI\n");
        var stemWithI = ErrorsOf(LongLastPart);
        Register(HungarianHeader, "3\nfoo/X\nbar/X\nbazo/XIJ\n");
        var stemWithIAndJ = ErrorsOf(LongLastPart);

        using (Assert.Multiple())
        {
            await Assert.That(finalSuffix).IsEmpty();
            await Assert.That(continuedSuffix).IsEquivalentTo(["foobarbazos"]);
            await Assert.That(plainStem).IsEquivalentTo([LongLastPart]);
            await Assert.That(stemWithI).IsEmpty();
            await Assert.That(stemWithIAndJ).IsEquivalentTo([LongLastPart]);
        }
    }

    /// <summary><c>SYLLABLENUM</c> makes a Hungarian suffix of the class <c>c</c> count two syllables more; it changes nothing for another language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyllableNumAddsSyllablesForHungarianSuffixes()
    {
        const string suffix = "SFX c Y 1\nSFX c 0 s .\n";
        const string words = "3\nfoo/X\nbar/X\nbaz/Xc\n";
        const string text = "foobarbazs barbazs foobarbaz";
        Register($"{HungarianHeader}{suffix}", words);
        var without = ErrorsOf(text);
        Register($"{HungarianHeader}SYLLABLENUM c\n{suffix}", words);
        var hungarian = ErrorsOf(text);
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 4 aeiou\nSYLLABLENUM c\n{suffix}", words);
        var other = ErrorsOf(text);

        await Assert.That(without).IsEmpty();
        await Assert.That(hungarian).IsEquivalentTo(["foobarbazs"]);
        await Assert.That(other).IsEmpty();
    }

    /// <summary>Without <c>COMPOUNDMORESUFFIXES</c> a part of a compound word has one suffix at most; with it a part may have two, as a word of its own may.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundMoreSuffixesAllowsTwoSuffixesOnAPart()
    {
        const string affix = "COMPOUNDFLAG X\nSFX A Y 1\nSFX A 0 s/B .\nSFX B Y 1\nSFX B 0 t .\n";
        const string words = "2\nfoo/X\nbar/XA\n";
        Register($"{Header}{affix}", words);
        var single = ErrorsOf("foobars barst foobarst");
        Register($"{Header}COMPOUNDMORESUFFIXES\n{affix}", words);
        var twofold = ErrorsOf("foobars barst foobarst");

        await Assert.That(single).IsEquivalentTo(["foobarst"]);
        await Assert.That(twofold).IsEmpty();
    }

    /// <summary>With <c>FULLSTRIP</c> an affix may strip the whole word, so a word that is only the added text derives from the stripped text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullStripLetsARuleReplaceTheWholeWord()
    {
        const string affix = "SFX A Y 1\nSFX A foo bar .\n";
        const string words = "1\nfoo/A\n";
        Register($"{Header}{affix}", words);
        var without = ErrorsOf("foo bar");
        Register($"{Header}FULLSTRIP\n{affix}", words);
        var with = ErrorsOf("foo bar baz");

        await Assert.That(without).IsEquivalentTo(["bar"]);
        await Assert.That(with).IsEquivalentTo(["baz"]);
    }

    /// <summary>Registers a dictionary for the language of the text boxes.</summary>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    private static void Register(string affix, string words) => SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);

    /// <summary>Finds the misspelled words of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The misspelled words.</returns>
    private static string[] ErrorsOf(string text) => SpellCheckTestDictionaries.ErrorsOfText(text);
}
