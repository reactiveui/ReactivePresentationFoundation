// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using RPF.Text;

namespace RPF.SpellCheck.Benchmarks;

/// <summary>
/// A generated compound dictionary registered through <see cref="SpellCheckDictionaries"/>, with the check and the suggestions of the Hunspell dictionary the spell checker uses for it.
/// The internal dictionary is found once by reflection; the measured calls are plain delegate calls.
/// </summary>
internal sealed class CompoundSpellingWorkload : IDisposable
{
    /// <summary>The language of the dictionary.</summary>
    private const string Language = "en-US";

    /// <summary>The most suggestions asked for, as the spell checker does.</summary>
    private const int MaxSuggestions = 10;

    /// <summary>The number of words of each kind that are checked.</summary>
    private const int SampleSize = 256;

    /// <summary>The number of misspelled compound words suggestions are made for.</summary>
    private const int SuggestionSamples = 4;

    /// <summary>The fixed seed of the word generator.</summary>
    private const uint Seed = 20_261_220;

    /// <summary>The number of kinds of correct words, which take turns: two simple words, a plural and a compound word.</summary>
    private const int WordKinds = 4;

    /// <summary>The turn of the plural among the kinds of correct words.</summary>
    private const int PluralTurn = 2;

    /// <summary>The fewest syllables of a generated word.</summary>
    private const int FewestSyllables = 2;

    /// <summary>The most syllables of a generated word.</summary>
    private const int MostSyllables = 4;

    /// <summary>The consonants of the generated syllables.</summary>
    private const string Consonants = "bcdfghklmnprstvz";

    /// <summary>The vowels of the generated syllables.</summary>
    private const string Vowels = "aeiou";

    /// <summary>Checks a word.</summary>
    private readonly Func<string, bool> _isCorrect;

    /// <summary>Finds suggestions for a word.</summary>
    private readonly Func<string, int, IReadOnlyList<string>> _suggest;

    /// <summary>Initializes a new instance of the <see cref="CompoundSpellingWorkload"/> class.</summary>
    /// <param name="dictionary">The Hunspell dictionary.</param>
    /// <param name="words">The words of the list.</param>
    private CompoundSpellingWorkload(object dictionary, string[] words)
    {
        var type = dictionary.GetType();
        _isCorrect = type.GetMethod(nameof(IsCorrect), BindingFlags.Instance | BindingFlags.NonPublic, [typeof(string)])!.CreateDelegate<Func<string, bool>>(dictionary);
        _suggest = type.GetMethod(nameof(Suggest), BindingFlags.Instance | BindingFlags.NonPublic, [typeof(string), typeof(int)])!
            .CreateDelegate<Func<string, int, IReadOnlyList<string>>>(dictionary);
        var random = new SeededSequence(Seed);
        CorrectWords = new string[SampleSize];
        MisspelledWords = new string[SampleSize];
        for (var index = 0; index < SampleSize; index++)
        {
            var first = words[random.Next(words.Length)];
            var second = words[random.Next(words.Length)];

            // A half of simple words, a quarter of plurals and a quarter of compound words.
            CorrectWords[index] = (index % WordKinds) switch
            {
                PluralTurn => $"{first}s",
                < PluralTurn => first,
                _ => $"{first}{second}",
            };
            MisspelledWords[index] = Misspell(CorrectWords[index], random);
        }

        SuggestionWords = new string[SuggestionSamples];
        for (var index = 0; index < SuggestionSamples; index++)
        {
            SuggestionWords[index] = Misspell(words[random.Next(words.Length)] + words[random.Next(words.Length)], random);
        }
    }

    /// <summary>Gets correct words: words of the list, plurals and compound words.</summary>
    internal string[] CorrectWords { get; }

    /// <summary>Gets the correct words with one letter replaced.</summary>
    internal string[] MisspelledWords { get; }

    /// <summary>Gets misspelled compound words to find suggestions for.</summary>
    internal string[] SuggestionWords { get; }

    /// <summary>Gets the affix file: compound words of words with the flag X, and a plural suffix.</summary>
    private static ReadOnlySpan<byte> Affix => "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzxjq\nCOMPOUNDFLAG X\nCOMPOUNDMIN 3\nSFX S Y 1\nSFX S 0 s .\n"u8;

    /// <inheritdoc/>
    public void Dispose() => SpellCheckDictionaries.Clear();

    /// <summary>Registers a generated dictionary and finds its Hunspell dictionary.</summary>
    /// <param name="stems">The number of words of the list.</param>
    /// <returns>The workload.</returns>
    internal static CompoundSpellingWorkload Create(int stems)
    {
        var words = Words(stems);
        using (var affix = AffixStream())
        using (var wordList = WordListStream(words))
        {
            SpellCheckDictionaries.Register(CultureInfo.GetCultureInfo(Language), affix, wordList);
        }

        var engineType = typeof(TextBox).Assembly.GetType("RPF.Presentation.Spelling.CompositeSpellingEngine", true)!;
        var engine = Activator.CreateInstance(engineType, BindingFlags.Instance | BindingFlags.NonPublic, null, [null], CultureInfo.InvariantCulture)!;
        var dictionaries = (IEnumerable)engineType.GetMethod("DictionariesOf", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(engine, [Language])!;
        var enumerator = dictionaries.GetEnumerator();
        return enumerator.MoveNext() ? new(enumerator.Current!, words) : throw new InvalidOperationException("The dictionary was not loaded.");
    }

    /// <summary>Checks a word.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is correct.</returns>
    internal bool IsCorrect(string word) => _isCorrect(word);

    /// <summary>Finds suggestions for a word.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The suggestions.</returns>
    internal IReadOnlyList<string> Suggest(string word) => _suggest(word, MaxSuggestions);

    /// <summary>Opens the affix file.</summary>
    /// <returns>A stream over the affix file.</returns>
    /// <remarks>The bytes of the affix file are made in a method of their own, so that the data-flow analyzers that follow fixed bytes have little to follow.</remarks>
    private static MemoryStream AffixStream() => new(Affix.ToArray(), writable: false);

    /// <summary>Opens a word list of words that take the compound flag and the plural suffix.</summary>
    /// <param name="words">The words.</param>
    /// <returns>A stream over the word list.</returns>
    private static MemoryStream WordListStream(string[] words)
    {
        var list = new StringBuilder();
        _ = list.Append(words.Length.ToString(CultureInfo.InvariantCulture)).Append('\n');
        for (var index = 0; index < words.Length; index++)
        {
            _ = list.Append(words[index]).Append("/XS\n");
        }

        return new(Encoding.UTF8.GetBytes(list.ToString()), writable: false);
    }

    /// <summary>Generates distinct words of two to four syllables.</summary>
    /// <param name="count">The number of words.</param>
    /// <returns>The words.</returns>
    private static string[] Words(int count)
    {
        var random = new SeededSequence(Seed);
        var seen = new HashSet<string>(count, StringComparer.Ordinal);
        var words = new string[count];
        var filled = 0;
        while (filled < count)
        {
            var syllables = random.Next(FewestSyllables, MostSyllables + 1);
            var builder = new StringBuilder();
            for (var syllable = 0; syllable < syllables; syllable++)
            {
                _ = builder.Append(Consonants[random.Next(Consonants.Length)]).Append(Vowels[random.Next(Vowels.Length)]);
            }

            var word = builder.ToString();
            if (seen.Add(word))
            {
                words[filled] = word;
                filled++;
            }
        }

        return words;
    }

    /// <summary>Replaces a letter of a word by one that is not a letter of the generated words.</summary>
    /// <param name="word">The word.</param>
    /// <param name="random">The number sequence.</param>
    /// <returns>The misspelled word.</returns>
    private static string Misspell(string word, SeededSequence random)
    {
        var characters = word.ToCharArray();
        characters[random.Next(characters.Length)] = 'q';
        return new(characters);
    }
}
