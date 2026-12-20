// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The spell checker of one language of the Windows spell checking service (<c>ISpellChecker</c>). Each call returns the <c>HRESULT</c> of the service: a negative value is a failure,
/// which <see cref="WindowsSpeller"/> retries as WPF does when the failure is transient (<see cref="WindowsSpellingRetry.IsTransient(int)"/>).
/// </summary>
internal interface IWindowsSpellChecker : IDisposable
{
    /// <summary>Checks a text and reports every error, including those that need an automatic correction (<c>ComprehensiveCheck</c>).</summary>
    /// <param name="text">The text.</param>
    /// <param name="errors">The list the errors are added to, in order; nothing is added when the text is clean.</param>
    /// <returns>The <c>HRESULT</c> of the call, or of the first failing read of an error.</returns>
    int ComprehensiveCheck(string text, List<WindowsSpellingError> errors);

    /// <summary>Finds words that a misspelled word may have been meant to be.</summary>
    /// <param name="word">The word.</param>
    /// <param name="suggestions">The list the suggestions are added to, best first.</param>
    /// <returns>The <c>HRESULT</c> of the call, or of the first failing read of a suggestion.</returns>
    int Suggest(string word, List<string> suggestions);

    /// <summary>Makes the checker accept a word for as long as the checker lives.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int Ignore(string word);
}
