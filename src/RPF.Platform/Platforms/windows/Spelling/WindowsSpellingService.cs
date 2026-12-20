// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/SpellCheckerFactory/SpellCheckerFactory.cs.
namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The Windows spell checking service with the retries of WPF's <c>SpellCheckerFactory</c>: <c>IsSupported</c>, <c>CreateSpellChecker</c>, <c>RegisterUserDictionary</c> and
/// <c>UnregisterUserDictionary</c> are tried up to three times, and the service object is created again before each further attempt. A call that still fails reports nothing.
/// </summary>
internal sealed class WindowsSpellingService : IDisposable
{
    /// <summary>The service.</summary>
    private readonly IWindowsSpellCheckerFactory _factory;

    /// <summary>Initializes a new instance of the <see cref="WindowsSpellingService"/> class.</summary>
    /// <param name="factory">The service; the instance disposes it.</param>
    internal WindowsSpellingService(IWindowsSpellCheckerFactory factory) => _factory = factory;

    /// <inheritdoc/>
    public void Dispose() => _factory.Dispose();

    /// <summary>Checks whether the service has a speller for a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>Whether the language is supported; false when the call fails.</returns>
    internal bool IsSupported(string languageTag)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            var result = _factory.IsSupported(languageTag, out var supported);
            if (result >= 0)
            {
                return supported;
            }

            if (!CanRetry(result, attempt))
            {
                break;
            }
        }

        return false;
    }

    /// <summary>Creates the speller of a language.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="retry">
    /// Whether to retry a transient failure. WPF creates the first speller of a language without retries (<c>shouldSuppressCOMExceptions: false</c>) and the speller
    /// that replaces a failing one with them.
    /// </param>
    /// <returns>The checker, or null when the service creates none.</returns>
    internal IWindowsSpellChecker? CreateSpellChecker(string languageTag, bool retry)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            var result = _factory.CreateSpellChecker(languageTag, out var checker);
            if (result >= 0)
            {
                return checker;
            }

            checker?.Dispose();
            if (!retry || !CanRetry(result, attempt))
            {
                break;
            }
        }

        return null;
    }

    /// <summary>Registers a user dictionary file for a language.</summary>
    /// <param name="dictionaryPath">The path of the file.</param>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>Whether the service accepted the dictionary.</returns>
    internal bool RegisterUserDictionary(string dictionaryPath, string languageTag)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            var result = _factory.RegisterUserDictionary(dictionaryPath, languageTag);
            if (result >= 0)
            {
                return true;
            }

            if (!CanRetry(result, attempt))
            {
                break;
            }
        }

        return false;
    }

    /// <summary>Takes a user dictionary file out again.</summary>
    /// <param name="dictionaryPath">The path of the file.</param>
    /// <param name="languageTag">The IETF language tag the file was registered for.</param>
    internal void UnregisterUserDictionary(string dictionaryPath, string languageTag)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            var result = _factory.UnregisterUserDictionary(dictionaryPath, languageTag);
            if (result >= 0 || !CanRetry(result, attempt))
            {
                return;
            }
        }
    }

    /// <summary>Decides whether a failed attempt is followed by another, and creates the service object again for it.</summary>
    /// <param name="result">The <c>HRESULT</c> of the failed attempt.</param>
    /// <param name="attempt">The number of the failed attempt, from 1.</param>
    /// <returns>Whether the failure is transient, an attempt is left and the service object was created again.</returns>
    private bool CanRetry(int result, int attempt) =>
        WindowsSpellingRetry.IsTransient(result) && attempt < WindowsSpellingRetry.Attempts && _factory.Reinitialize();
}
