// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/WinRTSpellerInterop.cs.
using RPF.Presentation;

namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The spell checker of a text control over the Windows spell checking service. As in WPF, a word is clean when the service reports no error that needs an action,
/// the suggestions are those of the service (or the replacement of an automatic correction), and a custom dictionary is registered as a temporary UTF-16 <c>.dic</c> file that is
/// unregistered and deleted again when the dictionary is taken out.
/// </summary>
internal sealed partial class WindowsSpellCheckBackend : ISpellCheckBackend
{
    /// <summary>The extension of a user dictionary file of the service.</summary>
    private const string DictionaryExtension = ".dic";

    /// <summary>The checkers by language; a null checker records that the language has none.</summary>
    private readonly Dictionary<string, IWindowsSpellChecker?> _checkers = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The words that are ignored, which a checker created later has to ignore too.</summary>
    private readonly List<string> _ignored = [];

    /// <summary>The custom dictionaries that are registered.</summary>
    private readonly List<UserDictionary> _dictionaries = [];

    /// <summary>The service.</summary>
    private readonly IWindowsSpellCheckerFactory _factory;

    /// <summary>The folder that holds the dictionary files.</summary>
    private readonly string _directory;

    /// <summary>Whether the backend was disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="WindowsSpellCheckBackend"/> class.</summary>
    /// <param name="factory">The service; the backend disposes it.</param>
    /// <param name="directory">The folder that holds the temporary dictionary files.</param>
    internal WindowsSpellCheckBackend(IWindowsSpellCheckerFactory factory, string directory)
    {
        _factory = factory;
        _directory = directory;
    }

    /// <inheritdoc/>
    public bool CanCheck(string languageTag) => CheckerOf(languageTag) is not null;

    /// <inheritdoc/>
    public bool IsCorrect(string languageTag, string word)
    {
        var checker = CheckerOf(languageTag);
        return checker is null || IsClean(checker.ComprehensiveCheck(word));
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Suggest(string languageTag, string word)
    {
        var checker = CheckerOf(languageTag);
        return checker is null ? [] : SuggestionsOf(checker, word, checker.ComprehensiveCheck(word));
    }

    /// <inheritdoc/>
    public void IgnoreWord(string word)
    {
        if (_isDisposed)
        {
            return;
        }

        _ignored.Add(word);
        foreach (var checker in _checkers.Values)
        {
            checker?.Ignore(word);
        }
    }

    /// <inheritdoc/>
    public IDisposable AddCustomDictionary(string languageTag, IReadOnlyCollection<string> words)
    {
        var dictionary = new UserDictionary(this, languageTag, DictionaryPath(), words);
        if (_isDisposed || !dictionary.Write())
        {
            return dictionary;
        }

        _dictionaries.Add(dictionary);
        if (languageTag.Length > 0)
        {
            dictionary.Register(languageTag);
            return dictionary;
        }

        // A dictionary that is not limited to a language is registered for every language that has a checker, and for the languages that get one later.
        foreach (var language in _checkers.Keys)
        {
            dictionary.Register(language);
        }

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
        for (var index = _dictionaries.Count - 1; index >= 0; index--)
        {
            _dictionaries[index].Dispose();
        }

        foreach (var checker in _checkers.Values)
        {
            checker?.Dispose();
        }

        _checkers.Clear();
        _factory.Dispose();
    }

    /// <summary>Checks whether the errors of a text need no action, which makes the text clean.</summary>
    /// <param name="errors">The errors the service reported.</param>
    /// <returns>Whether every error needs no action.</returns>
    internal static bool IsClean(IReadOnlyList<WindowsSpellingError> errors)
    {
        for (var index = 0; index < errors.Count; index++)
        {
            if (errors[index].Action != WindowsSpellingErrorAction.None)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Collects the suggestions for the errors of a word: the suggestions of the service for an error, and the replacement of an automatic correction.</summary>
    /// <param name="checker">The checker of the language.</param>
    /// <param name="word">The word.</param>
    /// <param name="errors">The errors of the word.</param>
    /// <returns>The suggestions without repeats, in the order of the errors.</returns>
    private static List<string> SuggestionsOf(IWindowsSpellChecker checker, string word, IReadOnlyList<WindowsSpellingError> errors)
    {
        List<string> result = [];
        for (var index = 0; index < errors.Count; index++)
        {
            var error = errors[index];
            if (error.Action == WindowsSpellingErrorAction.GetSuggestions)
            {
                AddDistinct(result, checker.Suggest(word));
            }
            else if (error.Action == WindowsSpellingErrorAction.Replace && error.Replacement.Length > 0 && !result.Contains(error.Replacement))
            {
                result.Add(error.Replacement);
            }
        }

        return result;
    }

    /// <summary>Adds the suggestions that a list does not hold yet.</summary>
    /// <param name="target">The list.</param>
    /// <param name="suggestions">The suggestions.</param>
    private static void AddDistinct(List<string> target, IReadOnlyList<string> suggestions)
    {
        for (var index = 0; index < suggestions.Count; index++)
        {
            if (!target.Contains(suggestions[index]))
            {
                target.Add(suggestions[index]);
            }
        }
    }

    /// <summary>Finds the checker of a language, and creates it the first time.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The checker, or null when the service has none for the language.</returns>
    private IWindowsSpellChecker? CheckerOf(string languageTag)
    {
        if (_isDisposed || languageTag.Length == 0)
        {
            return null;
        }

        if (_checkers.TryGetValue(languageTag, out var known))
        {
            return known;
        }

        var checker = _factory.IsSupported(languageTag) ? _factory.CreateSpellChecker(languageTag) : null;
        _checkers[languageTag] = checker;
        if (checker is null)
        {
            return null;
        }

        for (var index = 0; index < _ignored.Count; index++)
        {
            checker.Ignore(_ignored[index]);
        }

        for (var index = 0; index < _dictionaries.Count; index++)
        {
            if (_dictionaries[index].LanguageTag.Length == 0)
            {
                _dictionaries[index].Register(languageTag);
            }
        }

        return checker;
    }

    /// <summary>Makes the path of a new temporary dictionary file.</summary>
    /// <returns>A path that no file uses.</returns>
    private string DictionaryPath() => Path.Combine(_directory, Guid.NewGuid().ToString("N") + DictionaryExtension);
}
