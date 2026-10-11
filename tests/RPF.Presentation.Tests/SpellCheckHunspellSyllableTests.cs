// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Hunspell options COMPOUNDSYLLABLE, COMPOUNDMORESUFFIXES and FULLSTRIP of affix files.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellSyllableTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>The word list of three words that can be parts of a compound word.</summary>
    private const string ThreeCompoundWords = "3\nfoo/X\nbar/X\nbaz/X\n";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>A compound word with more words than <c>COMPOUNDWORDMAX</c> is accepted while its syllables, the vowels of <c>COMPOUNDSYLLABLE</c>, stay within the limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundSyllableLetsMoreWordsPassWithinTheLimit()
    {
        const string text = "foobarbaz foobarbazfoo foobar";
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\n", ThreeCompoundWords);
        var withoutSyllables = ErrorsOf(text);
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 4 aeiou\n", ThreeCompoundWords);
        var withLimitOfFour = ErrorsOf(text);
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nCOMPOUNDSYLLABLE 6 aeiou\n", ThreeCompoundWords);
        var withLimitOfSix = ErrorsOf(text);

        await Assert.That(withoutSyllables).IsEquivalentTo(["foobarbaz", "foobarbazfoo"]);
        await Assert.That(withLimitOfFour).IsEquivalentTo(["foobarbazfoo"]);
        await Assert.That(withLimitOfSix).IsEmpty();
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
