// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Spelling;

/// <summary>The Windows spell checking service (<c>ISpellCheckerFactory</c> and <c>IUserDictionariesRegistrar</c>).</summary>
internal interface IWindowsSpellCheckerFactory : IDisposable
{
    /// <summary>Checks whether the service has a speller for a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>Whether the language is supported.</returns>
    bool IsSupported(string languageTag);

    /// <summary>Creates the speller of a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The checker, or null when the service cannot create one.</returns>
    IWindowsSpellChecker? CreateSpellChecker(string languageTag);

    /// <summary>Registers a user dictionary file for a language.</summary>
    /// <param name="dictionaryPath">The path of the file; it holds one word on each line and is encoded in UTF-16 with a byte order mark.</param>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>Whether the service accepted the dictionary.</returns>
    bool RegisterUserDictionary(string dictionaryPath, string languageTag);

    /// <summary>Takes a user dictionary file out again.</summary>
    /// <param name="dictionaryPath">The path of the file.</param>
    /// <param name="languageTag">The IETF language tag the file was registered for.</param>
    void UnregisterUserDictionary(string dictionaryPath, string languageTag);
}
