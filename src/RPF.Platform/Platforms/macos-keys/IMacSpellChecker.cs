// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The part of <c>NSSpellChecker</c> that the spell checking of text controls uses, so that the rules over it are tested without Cocoa.</summary>
internal interface IMacSpellChecker
{
    /// <summary>Gets the languages the spell checker has dictionaries for (<c>availableLanguages</c>).</summary>
    IReadOnlyList<string> AvailableLanguages { get; }

    /// <summary>Opens a spell document, which keeps the ignored words of one text control (<c>uniqueSpellDocumentTag</c>).</summary>
    /// <returns>The tag of the document.</returns>
    nint OpenDocument();

    /// <summary>Closes a spell document and forgets its ignored words (<c>closeSpellDocumentWithTag:</c>).</summary>
    /// <param name="tag">The tag of the document.</param>
    void CloseDocument(nint tag);

    /// <summary>Finds the first misspelling of a text (<c>checkSpellingOfString:startingAt:language:wrap:inSpellDocumentWithTag:wordCount:</c>).</summary>
    /// <param name="text">The text.</param>
    /// <param name="language">The language of the spell checker, as <see cref="AvailableLanguages"/> names it.</param>
    /// <param name="tag">The tag of the document.</param>
    /// <returns>The range of the misspelling, or a range at <see cref="MacSpellRange.NotFound"/>.</returns>
    MacSpellRange CheckSpelling(string text, string language, nint tag);

    /// <summary>Finds words that a misspelled word may have been meant to be (<c>guessesForWordRange:inString:language:inSpellDocumentWithTag:</c>).</summary>
    /// <param name="word">The word.</param>
    /// <param name="language">The language of the spell checker.</param>
    /// <param name="tag">The tag of the document.</param>
    /// <returns>The guesses, best first; an empty list when there are none.</returns>
    IReadOnlyList<string> Guesses(string word, string language, nint tag);

    /// <summary>Makes the spell checker accept a word in a document (<c>ignoreWord:inSpellDocumentWithTag:</c>).</summary>
    /// <param name="word">The word.</param>
    /// <param name="tag">The tag of the document.</param>
    void IgnoreWord(string word, nint tag);

    /// <summary>Replaces the words that the spell checker accepts in a document (<c>setIgnoredWords:inSpellDocumentWithTag:</c>).</summary>
    /// <param name="words">The words.</param>
    /// <param name="tag">The tag of the document.</param>
    void SetIgnoredWords(IReadOnlyList<string> words, nint tag);
}
