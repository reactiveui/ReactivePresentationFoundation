// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the n-gram suggestions of the Hunspell engine and the options that limit them.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellNgramTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>A misspelled word that is three or more edits away from every word of the lists.</summary>
    private const string Misspelled = "nationalxxxy";

    /// <summary>The words of the list that are similar to the misspelled word.</summary>
    private const string SimilarWords = "6\nnationally\nnationalism\nnationalist\nnationalize\nrationale\nunrelated\n";

    /// <summary>The number of suggestions that are kept when the affix file does not limit them.</summary>
    private const int DefaultCount = 4;

    /// <summary>The number of suggestions that the limit of the test keeps.</summary>
    private const int LimitedCount = 2;

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>The words that share the most letter sequences are suggested, at most <c>MAXNGRAMSUGS</c> of them, the most similar first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimilarWordsAreSuggestedUpToTheLimit()
    {
        Register(Header, SimilarWords);
        var defaults = SuggestionsOf(Misspelled);
        Register($"{Header}MAXNGRAMSUGS {LimitedCount}\n", SimilarWords);
        var limited = SuggestionsOf(Misspelled);

        await Assert.That(defaults.Length).IsEqualTo(DefaultCount);
        await Assert.That(defaults).DoesNotContain("unrelated");
        await Assert.That(limited.Length).IsEqualTo(LimitedCount);
        await Assert.That(limited[0].StartsWith("national", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary><c>MAXNGRAMSUGS 0</c> turns the n-gram suggestions off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroTurnsNgramSuggestionsOff()
    {
        Register($"{Header}MAXNGRAMSUGS 0\n", SimilarWords);

        await Assert.That(SuggestionsOf(Misspelled)).IsEmpty();
    }

    /// <summary>The best word is suggested although it is not similar enough, unless <c>ONLYMAXDIFF</c> is set; <c>MAXDIFF 10</c> accepts every word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyMaxDiffDropsWordsThatAreNotSimilarEnough()
    {
        const string words = "1\nabcdefgh\n";
        const string misspelled = "hgfzzzzz";
        Register(Header, words);
        var kept = SuggestionsOf(misspelled);
        Register($"{Header}ONLYMAXDIFF\n", words);
        var dropped = SuggestionsOf(misspelled);
        Register($"{Header}ONLYMAXDIFF\nMAXDIFF 10\n", words);
        var accepted = SuggestionsOf(misspelled);

        await Assert.That(kept).IsEquivalentTo(["abcdefgh"]);
        await Assert.That(dropped).IsEmpty();
        await Assert.That(accepted).IsEquivalentTo(["abcdefgh"]);
    }

    /// <summary><c>MAXDIFF 0</c> with <c>ONLYMAXDIFF</c> keeps no word that is not similar enough.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyMaxDiffWithTheStrictestLimitDropsADissimilarWord()
    {
        Register($"{Header}ONLYMAXDIFF\nMAXDIFF 0\n", "1\nabcdefgh\n");

        await Assert.That(SuggestionsOf("hgfzzzzz")).IsEmpty();
    }

    /// <summary>Words with <c>NOSUGGEST</c> or <c>NONGRAMSUGGEST</c> are left out of the n-gram suggestions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlaggedWordsAreLeftOut()
    {
        Register($"{Header}NOSUGGEST Z\nNONGRAMSUGGEST G\n", "5\nnationally/Z\nnationalism/G\nnationalist\nnationalize\nrationale\n");

        var suggestions = SuggestionsOf(Misspelled);

        await Assert.That(suggestions).IsEquivalentTo(["nationalist", "nationalize", "rationale"]);
    }

    /// <summary>A word that the edit-based stages find is suggested first, and the n-gram words follow it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NgramWordsFollowTheEditBasedOnes()
    {
        Register(Header, "3\nnationally\nnationalism\nrationale\n");

        var suggestions = SuggestionsOf("nationaly");

        await Assert.That(suggestions[0]).IsEqualTo("nationally");
        await Assert.That(suggestions).Contains("nationalism");
    }

    /// <summary>Registers a dictionary for the language of the text boxes.</summary>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    private static void Register(string affix, string words) => SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);

    /// <summary>Gets the suggestions for a misspelled word.</summary>
    /// <param name="text">The word.</param>
    /// <returns>The suggestions.</returns>
    private static string[] SuggestionsOf(string text) => SpellCheckTestDictionaries.SuggestionsOfText(text);
}
