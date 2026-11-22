// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>
/// Checks the spelling of words. The default implementation is the managed engine that reads Hunspell dictionaries; a speller
/// of the platform (the Windows spell checking service, <c>NSSpellChecker</c> on macOS) can be put behind this interface.
/// </summary>
internal interface ISpellingEngine
{
    /// <summary>Checks whether the engine can check the spelling of a language.</summary>
    /// <param name="languageTag">The IETF language tag, such as <c>en-US</c>.</param>
    /// <returns>Whether the language has a speller.</returns>
    bool CanCheck(string languageTag);

    /// <summary>Gets the characters that are part of words of a language in addition to the letters.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The characters, or an empty text.</returns>
    string GetWordCharacters(string languageTag);

    /// <summary>Checks a word.</summary>
    /// <param name="languageTag">The IETF language tag of the word.</param>
    /// <param name="word">The word.</param>
    /// <returns>Whether the word is spelled correctly, or the language has no speller.</returns>
    bool IsCorrect(string languageTag, string word);

    /// <summary>Finds words that a misspelled word may have been meant to be.</summary>
    /// <param name="languageTag">The IETF language tag of the word.</param>
    /// <param name="word">The misspelled word.</param>
    /// <returns>The suggestions, best first.</returns>
    IReadOnlyList<string> Suggest(string languageTag, string word);

    /// <summary>Makes the engine accept a word in every language.</summary>
    /// <param name="word">The word, which is compared without regard to case.</param>
    void IgnoreWord(string word);
}
