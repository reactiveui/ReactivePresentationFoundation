// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>
/// The spell checker of the operating system for one text control, such as the Windows spell checking service or <c>NSSpellChecker</c>. The platform host installs a
/// factory of it in <see cref="PresentationRuntime.SpellCheckBackendFactory"/>; a language the backend cannot check falls back to the managed Hunspell engine.
/// A backend is used on the thread of the control only.
/// </summary>
public interface ISpellCheckBackend : IDisposable
{
    /// <summary>Checks whether the platform has a speller for a language.</summary>
    /// <param name="languageTag">The IETF language tag, such as <c>en-US</c>.</param>
    /// <returns>Whether the language can be checked.</returns>
    bool CanCheck(string languageTag);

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

    /// <summary>Makes the speller accept a word for as long as the backend lives.</summary>
    /// <param name="word">The word.</param>
    void IgnoreWord(string word);

    /// <summary>Adds the words of a custom dictionary to the speller.</summary>
    /// <param name="languageTag">The IETF language tag the words are limited to, or an empty text when they apply to every language.</param>
    /// <param name="words">The words.</param>
    /// <returns>A handle whose disposal takes the words out again.</returns>
    IDisposable AddCustomDictionary(string languageTag, IReadOnlyCollection<string> words);
}
