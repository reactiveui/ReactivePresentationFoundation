// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>
/// The spell checker of a text control over <c>NSSpellChecker</c>. Each control has its own spell document, so ignored words and custom dictionary words stay with the control
/// and are forgotten when it closes. A word is correct when the spell checker finds no misspelling in it.
/// </summary>
internal sealed partial class MacSpellCheckBackend : ISpellCheckBackend
{
    /// <summary>The spell checker.</summary>
    private readonly IMacSpellChecker _checker;

    /// <summary>The spell document of the control.</summary>
    private readonly long _document;

    /// <summary>The language of the spell checker for each language tag that was asked for; null records that there is none.</summary>
    private readonly Dictionary<string, string?> _languages = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The words the user chose to ignore.</summary>
    private readonly List<string> _ignored = [];

    /// <summary>The custom dictionaries whose words are held in the spell document.</summary>
    private readonly List<CustomDictionary> _dictionaries = [];

    /// <summary>Whether the backend was disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="MacSpellCheckBackend"/> class.</summary>
    /// <param name="checker">The spell checker.</param>
    internal MacSpellCheckBackend(IMacSpellChecker checker)
    {
        _checker = checker;
        _document = checker.OpenDocument();
    }

    /// <inheritdoc/>
    public bool CanCheck(string languageTag) => LanguageOf(languageTag) is not null;

    /// <inheritdoc/>
    public bool IsCorrect(string languageTag, string word)
    {
        var language = LanguageOf(languageTag);
        return language is null || !_checker.CheckSpelling(word, language, (nint)_document).IsMisspelling;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Suggest(string languageTag, string word)
    {
        var language = LanguageOf(languageTag);
        return language is null ? [] : _checker.Guesses(word, language, (nint)_document);
    }

    /// <inheritdoc/>
    public void IgnoreWord(string word)
    {
        if (_isDisposed)
        {
            return;
        }

        _ignored.Add(word);
        _checker.IgnoreWord(word, (nint)_document);
    }

    /// <inheritdoc/>
    public IDisposable AddCustomDictionary(string languageTag, IReadOnlyCollection<string> words)
    {
        var dictionary = new CustomDictionary(this, languageTag, words);

        // The spell document accepts words in every language, so a dictionary that is limited to a language stays with the engine of the control, which checks it by language.
        if (_isDisposed || languageTag.Length > 0)
        {
            return dictionary;
        }

        _dictionaries.Add(dictionary);
        PushIgnoredWords();
        return dictionary;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _dictionaries.Clear();
        _ignored.Clear();
        _checker.CloseDocument((nint)_document);
    }

    /// <summary>Finds the language of the spell checker for a language tag, and asks the spell checker once for each tag.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The language, or null when the spell checker has none for the tag.</returns>
    private string? LanguageOf(string languageTag)
    {
        if (_isDisposed)
        {
            return null;
        }

        if (_languages.TryGetValue(languageTag, out var known))
        {
            return known;
        }

        var language = MacSpellLanguages.Resolve(languageTag, _checker.AvailableLanguages);
        _languages[languageTag] = language;
        return language;
    }

    /// <summary>Gives the spell document the words of the custom dictionaries and the words the user ignored.</summary>
    private void PushIgnoredWords()
    {
        List<string> words = [with(_ignored.Count)];
        words.AddRange(_ignored);
        foreach (var dictionary in _dictionaries)
        {
            words.AddRange(dictionary.Words);
        }

        _checker.SetIgnoredWords(words, (nint)_document);
    }
}
