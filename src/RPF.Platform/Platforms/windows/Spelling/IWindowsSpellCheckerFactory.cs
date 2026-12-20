// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The Windows spell checking service (<c>ISpellCheckerFactory</c> and <c>IUserDictionariesRegistrar</c>). Each call returns the <c>HRESULT</c> of the service: a negative value is a failure,
/// which <see cref="WindowsSpellingService"/> retries as WPF does when the failure is transient (<see cref="WindowsSpellingRetry.IsTransient(int)"/>).
/// </summary>
internal interface IWindowsSpellCheckerFactory : IDisposable
{
    /// <summary>Checks whether the service has a speller for a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="supported">Whether the language is supported.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int IsSupported(string languageTag, out bool supported);

    /// <summary>Creates the speller of a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="checker">The checker, or null when the service creates none.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int CreateSpellChecker(string languageTag, out IWindowsSpellChecker? checker);

    /// <summary>Registers a user dictionary file for a language.</summary>
    /// <param name="dictionaryPath">The path of the file; it holds one word on each line and is encoded in UTF-16 with a byte order mark.</param>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int RegisterUserDictionary(string dictionaryPath, string languageTag);

    /// <summary>Takes a user dictionary file out again.</summary>
    /// <param name="dictionaryPath">The path of the file.</param>
    /// <param name="languageTag">The IETF language tag the file was registered for.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int UnregisterUserDictionary(string dictionaryPath, string languageTag);

    /// <summary>Releases the service object and creates it again, which WPF does between the attempts of a failing call (<c>SpellCheckerFactory.Reinitalize</c>).</summary>
    /// <returns>Whether the service object was created; when it was not, the factory has no service and its calls report nothing.</returns>
    bool Reinitialize();
}
