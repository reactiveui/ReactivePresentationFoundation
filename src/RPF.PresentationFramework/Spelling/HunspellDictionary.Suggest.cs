// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>Finds suggestions for misspelled words.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>Gets the words of the list with their flags.</summary>
    internal IReadOnlyDictionary<string, int[]> Stems => _stems;

    /// <summary>Gets a value indicating whether the dictionary can make compound words, with compound flags or <c>COMPOUNDRULE</c>.</summary>
    internal bool HasCompounding => _affixes.HasCompoundFlags || _affixes.CompoundRules.Count > 0;

    /// <summary>Finds words that a misspelled word may have been meant to be.</summary>
    /// <param name="word">The misspelled word.</param>
    /// <param name="maxCount">The most suggestions to return.</param>
    /// <returns>The suggestions, best first.</returns>
    internal IReadOnlyList<string> Suggest(string word, int maxCount) => new HunspellSuggester(this, _affixes, _affixes.ConvertInput(word)).Suggest(maxCount);

    /// <summary>Checks whether a word of the list may be suggested for another word.</summary>
    /// <param name="flags">The flags of the word.</param>
    /// <returns>Whether the word is correct on its own and is not marked as one to leave out of suggestions.</returns>
    internal bool IsSuggestible(int[] flags) => IsUsable(flags, true, true) && !HasFlag(flags, _affixes.NoSuggestFlag);

    /// <summary>Checks whether a word of the list may be suggested by n-gram similarity.</summary>
    /// <param name="flags">The flags of the word.</param>
    /// <returns>Whether the word may be suggested and has no flag that leaves it out of n-gram suggestions.</returns>
    internal bool IsNgramSuggestible(int[] flags) => IsSuggestible(flags) && !HasFlag(flags, _affixes.NoNgramSuggestFlag);

    /// <summary>Checks whether a word is marked as one to leave out of suggestions.</summary>
    /// <param name="text">The word.</param>
    /// <returns>Whether the word is in the list with the flag.</returns>
    internal bool IsNeverSuggested(string text) => _stems.TryGetValue(text, out var flags) && HasFlag(flags, _affixes.NoSuggestFlag);
}
