// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Spelling;

/// <summary>The spell checker of one language of the Windows spell checking service (<c>ISpellChecker</c>).</summary>
internal interface IWindowsSpellChecker : IDisposable
{
    /// <summary>Checks a text and reports every error, including those that need an automatic correction (<c>ComprehensiveCheck</c>).</summary>
    /// <param name="text">The text.</param>
    /// <returns>The errors, in order; an empty list when the text is clean.</returns>
    IReadOnlyList<WindowsSpellingError> ComprehensiveCheck(string text);

    /// <summary>Finds words that a misspelled word may have been meant to be.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The suggestions, best first.</returns>
    IReadOnlyList<string> Suggest(string word);

    /// <summary>Makes the checker accept a word for as long as the checker lives.</summary>
    /// <param name="word">The word.</param>
    void Ignore(string word);
}
