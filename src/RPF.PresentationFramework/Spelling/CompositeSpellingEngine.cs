// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Controls;

namespace RPF.Presentation.Spelling;

/// <summary>The engine of a text control: the Hunspell dictionaries of the languages, the custom dictionaries of the control, and the words the user chose to ignore.</summary>
internal sealed class CompositeSpellingEngine : ISpellingEngine
{
    /// <summary>The most words the cache keeps before it starts again.</summary>
    private const int MaxCachedWords = 50_000;

    /// <summary>The most suggestions the engine gives.</summary>
    private const int MaxSuggestions = 10;

    /// <summary>The results of checking, by language and word.</summary>
    private readonly Dictionary<(string Language, string Word), bool> _cache = [];

    /// <summary>The dictionaries by language, for the version of the store they were found in.</summary>
    private readonly Dictionary<string, IReadOnlyList<HunspellDictionary>> _dictionaries = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The words that are ignored.</summary>
    private readonly HashSet<string> _ignored = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The custom dictionaries.</summary>
    private IReadOnlyList<LexiconWordSet> _lexicons = [];

    /// <summary>The reform whose spelling is checked.</summary>
    private SpellingReform _reform;

    /// <summary>The version of the store the cached results are for.</summary>
    private long _version = -1;

    /// <summary>Gets or sets the reform whose spelling is checked.</summary>
    internal SpellingReform Reform
    {
        get => _reform;
        set
        {
            _reform = value;
            Reset();
        }
    }

    /// <inheritdoc/>
    public bool CanCheck(string languageTag) => DictionariesOf(languageTag).Count > 0;

    /// <inheritdoc/>
    public string GetWordCharacters(string languageTag)
    {
        var dictionaries = DictionariesOf(languageTag);
        return dictionaries.Count > 0 ? dictionaries[0].WordCharacters : string.Empty;
    }

    /// <inheritdoc/>
    public bool IsCorrect(string languageTag, string word)
    {
        var dictionaries = DictionariesOf(languageTag);
        if (dictionaries.Count == 0 || _ignored.Contains(word))
        {
            return true;
        }

        if (_cache.TryGetValue((languageTag, word), out var known))
        {
            return known;
        }

        if (_cache.Count >= MaxCachedWords)
        {
            _cache.Clear();
        }

        var correct = IsInLexicons(languageTag, word) || IsInDictionaries(dictionaries, word);
        _cache[(languageTag, word)] = correct;
        return correct;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Suggest(string languageTag, string word)
    {
        var dictionaries = DictionariesOf(languageTag);
        return dictionaries.Count == 0 ? [] : dictionaries[0].Suggest(word, MaxSuggestions);
    }

    /// <inheritdoc/>
    public void IgnoreWord(string word)
    {
        _ = _ignored.Add(word);
        _cache.Clear();
    }

    /// <summary>Replaces the custom dictionaries.</summary>
    /// <param name="lexicons">The dictionaries.</param>
    internal void SetLexicons(IReadOnlyList<LexiconWordSet> lexicons)
    {
        _lexicons = lexicons;
        _cache.Clear();
    }

    /// <summary>Checks whether a dictionary accepts a word.</summary>
    /// <param name="dictionaries">The dictionaries.</param>
    /// <param name="word">The word.</param>
    /// <returns>Whether any dictionary accepts the word.</returns>
    private static bool IsInDictionaries(IReadOnlyList<HunspellDictionary> dictionaries, string word)
    {
        foreach (var dictionary in dictionaries)
        {
            if (dictionary.IsCorrect(word))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a custom dictionary of the language has a word.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="word">The word.</param>
    /// <returns>Whether a dictionary accepts the word.</returns>
    private bool IsInLexicons(string languageTag, string word)
    {
        foreach (var lexicon in _lexicons)
        {
            if (lexicon.AppliesTo(languageTag) && lexicon.Contains(word))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the dictionaries of a language, and drops what was cached when the set of dictionaries changed.</summary>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The dictionaries.</returns>
    private IReadOnlyList<HunspellDictionary> DictionariesOf(string languageTag)
    {
        if (_version != SpellDictionaryStore.Version)
        {
            Reset();
        }

        ref var dictionaries = ref CollectionsMarshal.GetValueRefOrAddDefault(_dictionaries, languageTag, out var exists);
        if (!exists)
        {
            dictionaries = SpellDictionaryStore.Resolve(languageTag, _reform);
        }

        return dictionaries!;
    }

    /// <summary>Forgets the dictionaries and the results that were found with them.</summary>
    private void Reset()
    {
        _version = SpellDictionaryStore.Version;
        _dictionaries.Clear();
        _cache.Clear();
    }
}
