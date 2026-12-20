// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the order of the edit suggestions of the Hunspell engine, the compound word suggestions and <c>MAXCPDSUGS</c>. The expected suggestions are the output of
/// <c>hunspell -a</c> 1.7.2 for the same affix file and word list.
/// </summary>
[NotInParallel]
public sealed class SpellCheckHunspellCompoundSuggestionTests
{
    /// <summary>
    /// The start of the affix files of the compound tests, without n-gram suggestions. Hunspell uses the <c>KEY</c> of a QWERTY keyboard when there is none; the engine
    /// does not, so it is given.
    /// </summary>
    private const string CompoundHeader = "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzxjq\nKEY qwertyuiop|asdfghjkl|zxcvbnm\nCOMPOUNDFLAG X\nMAXNGRAMSUGS 0\n";

    /// <summary>The start of the affix files of the compound tests that keep n-gram suggestions.</summary>
    private const string CompoundWithNgrams = "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzxjq\nCOMPOUNDFLAG X\n";

    /// <summary>Words that are one edit of different kinds away from the second part of <c>houseabct</c>.</summary>
    private const string EditedParts = "8\nhouse/X\nbact/X\nabt/X\nabect/X\nabcs/X\nabxt/X\nbcat/X\nabctt/X\n";

    /// <summary>A misspelled compound word.</summary>
    private const string MisspelledCompound = "houseabct";

    /// <summary>A compound word of two words of the lists.</summary>
    private const string HouseBoat = "houseboat";

    /// <summary>The compound word <see cref="HouseBoat"/> with its last letter replaced.</summary>
    private const string HouseBoaq = "houseboaq";

    /// <summary>The compound suggestion of the first swap.</summary>
    private const string HouseBact = "housebact";

    /// <summary>The compound suggestion of the first substitution.</summary>
    private const string HouseAbxt = "houseabxt";

    /// <summary>The compound suggestion of the first removal.</summary>
    private const string HouseAbt = "houseabt";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>
    /// The edits are tried in the order of Hunspell: swaps, long swaps, keyboard neighbours, removals, insertions, moves and substitutions, each found word in the order of
    /// the edit, not of its distance.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditsAreSuggestedInTheOrderOfHunspell()
    {
        Register(
            "SET UTF-8\nTRY s\nMAXNGRAMSUGS 0\nKEY qwertyuiop|asdfghjkl|zxcvbnm\n",
            "8\nabcdes\nbcadef\nabcdefs\nbcdef\nabcde\ncbadef\nbacdef\nabcdrf\n");

        await Assert.That(SuggestionsOf("abcdef")).IsEquivalentTo(["bacdef", "cbadef", "abcdrf", "abcde", "bcdef", "abcdefs", "bcadef", "abcdes"], CollectionOrdering.Matching);
    }

    /// <summary>A doubled pair of letters after the first two is reduced to one pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubledPairsAreReduced()
    {
        Register("SET UTF-8\nTRY q\nKEY q\nMAXNGRAMSUGS 0\n", "2\nxab\nyy\n");

        await Assert.That(SuggestionsOf("xabab")).IsEquivalentTo(["xab"]);
    }

    /// <summary>
    /// A word that only a compound word fixes gets its compound suggestions from a second pass of the same edits, which accepts compound words only; with
    /// <c>MAXCPDSUGS</c> high enough every one of them is kept, in the order of the edits.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundWordsAreSuggestedInTheOrderOfTheEdits()
    {
        Register($"{CompoundHeader}MAXCPDSUGS 100\n", EditedParts);

        await Assert.That(SuggestionsOf(MisspelledCompound))
            .IsEquivalentTo([HouseBact, HouseAbxt, HouseAbt, "houseabect", "houseabctt", "housebcat", "houseabcs"], CollectionOrdering.Matching);
    }

    /// <summary><c>MAXCPDSUGS</c> limits the compound suggestions, three by default and when the value is negative; zero turns them off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaxCompoundSuggestionsLimitsTheCompoundWords()
    {
        Register(CompoundHeader, EditedParts);
        var defaults = SuggestionsOf(MisspelledCompound);
        Register($"{CompoundHeader}MAXCPDSUGS 1\n", EditedParts);
        var one = SuggestionsOf(MisspelledCompound);
        Register($"{CompoundHeader}MAXCPDSUGS 0\n", EditedParts);
        var none = SuggestionsOf(MisspelledCompound);
        Register($"{CompoundHeader}MAXCPDSUGS -1\n", EditedParts);
        var negative = SuggestionsOf(MisspelledCompound);

        using (Assert.Multiple())
        {
            await Assert.That(defaults).IsEquivalentTo([HouseBact, HouseAbxt, HouseAbt], CollectionOrdering.Matching);
            await Assert.That(one).IsEquivalentTo([HouseBact]);
            await Assert.That(none).IsEmpty();
            await Assert.That(negative).IsEquivalentTo([HouseBact, HouseAbxt, HouseAbt], CollectionOrdering.Matching);
        }
    }

    /// <summary>The words of the list that an edit makes come before the compound words, whatever the edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimpleWordsComeBeforeCompoundWords()
    {
        Register(CompoundWithNgrams, "4\nhouse/X\nboat/X\nhouseboot\nhousebot\n");

        await Assert.That(SuggestionsOf("housebaot")).IsEquivalentTo(["housebot", "houseboot", HouseBoat], CollectionOrdering.Matching);
    }

    /// <summary>A compound suggestion leaves out the n-gram suggestions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundSuggestionsLeaveOutSimilarWords()
    {
        Register(CompoundWithNgrams, "4\nhouse/X\nboat/X\nhousebeat\nhouseboxes\n");

        await Assert.That(SuggestionsOf(HouseBoaq)).IsEquivalentTo([HouseBoat]);
    }

    /// <summary>A suggestion of a <c>REP</c> rule leaves out the compound suggestions and the similar words; without the rule, the compound words follow the words of the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementSuggestionsLeaveOutCompoundWords()
    {
        const string words = "4\nhouse/X\nboat/X\nhouseboaz\nboar/X\n";
        Register($"{CompoundWithNgrams}REP 1\nREP q z\n", words);
        var replaced = SuggestionsOf(HouseBoaq);
        Register(CompoundWithNgrams, words);
        var edited = SuggestionsOf(HouseBoaq);

        await Assert.That(replaced).IsEquivalentTo(["houseboaz"]);
        await Assert.That(edited).IsEquivalentTo(["houseboaz", "houseboar", HouseBoat], CollectionOrdering.Matching);
    }

    /// <summary>A capitalisation variant may be a compound word, although the edits of the first pass may not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapitalisationVariantsMayBeCompoundWords()
    {
        Register(CompoundWithNgrams, "2\nhouse/X\nboat/X\n");

        await Assert.That(SuggestionsOf("hOuseboat")[0]).IsEqualTo(HouseBoat);
    }

    /// <summary>In the compound pass a word is split into two compound words, within <c>COMPOUNDWORDMAX</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundWordsAreSplitIntoTwoCompoundWords()
    {
        Register("SET UTF-8\nTRY x\nKEY z\nCOMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\nMAXNGRAMSUGS 0\n", "4\nhouse/X\nboat/X\nlake/X\npond\n");

        await Assert.That(SuggestionsOf("houseboatlakehouse")).IsEquivalentTo(["houseboat lakehouse"]);
        await Assert.That(SuggestionsOf("boathousepond")).IsEmpty();
    }

    /// <summary>Registers a dictionary for the language of the text boxes.</summary>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    private static void Register(string affix, string words) => SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);

    /// <summary>Gets the suggestions for a misspelled word.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The suggestions.</returns>
    private static string[] SuggestionsOf(string word) => SpellCheckTestDictionaries.SuggestionsOfText(word);
}
