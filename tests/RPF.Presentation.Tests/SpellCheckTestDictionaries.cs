// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Documents;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Builds the small in-memory Hunspell dictionaries that the spell-check tests use, so no test depends on dictionaries installed on the machine.</summary>
internal static class SpellCheckTestDictionaries
{
    /// <summary>The language of the test dictionary.</summary>
    internal const string English = "en-US";

    /// <summary>The affix file of the test dictionary.</summary>
    internal const string EnglishAffix = """
        SET UTF-8
        TRY esianrtolcdugmphbyfvkwzxjq
        KEY qwertyuiop|asdfghjkl|zxcvbnm
        FORBIDDENWORD !
        KEEPCASE K
        NOSUGGEST Z
        NEEDAFFIX N
        COMPOUNDFLAG C
        COMPOUNDMIN 3
        REP 1
        REP f ph
        PFX A Y 1
        PFX A 0 un .
        SFX B Y 2
        SFX B 0 s [^sxy]
        SFX B y ies [^aeiou]y
        SFX D N 1
        SFX D 0 ed .
        SFX E Y 1
        SFX E 0 ing/B .
        """;

    /// <summary>The word list of the test dictionary.</summary>
    internal const string EnglishWords = """
        24
        cat/AB
        dog/B
        party/B
        happy/A
        do/E
        bird/AD
        walk/NB
        Paris
        NASA
        kg/K
        iPhone
        color
        colour/!
        damn/Z
        sun/C
        flower/C
        don't
        the
        a
        lot
        photo
        hello
        world
        fix/NB
        """;

    /// <summary>Registers the test dictionary for American English.</summary>
    internal static void RegisterEnglish() => Register(English, EnglishAffix, EnglishWords);

    /// <summary>Registers a dictionary built from text.</summary>
    /// <param name="languageTag">The language.</param>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    /// <param name="reform">The spelling reform the dictionary is for.</param>
    internal static void Register(string languageTag, string affix, string words, SpellingReform reform = SpellingReform.PreAndPostreform) =>
        Register(languageTag, new UTF8Encoding(false).GetBytes(affix), new UTF8Encoding(false).GetBytes(words), reform);

    /// <summary>Registers a dictionary built from bytes.</summary>
    /// <param name="languageTag">The language.</param>
    /// <param name="affix">The content of the affix file.</param>
    /// <param name="words">The content of the word list.</param>
    /// <param name="reform">The spelling reform the dictionary is for.</param>
    internal static void Register(string languageTag, byte[] affix, byte[] words, SpellingReform reform = SpellingReform.PreAndPostreform)
    {
        using var affixStream = new MemoryStream(affix);
        using var wordStream = new MemoryStream(words);
        SpellCheckDictionaries.Register(CultureInfo.GetCultureInfo(languageTag), affixStream, wordStream, reform);
    }

    /// <summary>Gets the first suggestion of an error.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The first suggestion, or an empty text.</returns>
    internal static string FirstSuggestion(SpellingError error)
    {
        using var enumerator = error.Suggestions.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current : string.Empty;
    }

    /// <summary>Gets the misspelled words of a text box with spell checking, in the order of the text.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The misspelled words.</returns>
    internal static string[] ErrorsOf(TextBox box)
    {
        var errors = new List<string>();
        var index = box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
        while (index >= 0)
        {
            var length = box.GetSpellingErrorLength(index);
            errors.Add(box.Text.Substring(index, length));
            index = box.GetNextSpellingErrorCharacterIndex(index + length, LogicalDirection.Forward);
        }

        return [.. errors];
    }

    /// <summary>Finds the misspelled words of a text with spell checking.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The misspelled words, in the order of the text.</returns>
    internal static string[] ErrorsOfText(string text) => ErrorsOf(CreateBox(text));

    /// <summary>Gets the suggestions for the first misspelled word of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The suggestions, or an empty array when no word is misspelled.</returns>
    internal static string[] SuggestionsOfText(string text)
    {
        var error = CreateBox(text).GetSpellingError(0);
        return error is null ? [] : [.. error.Suggestions];
    }

    /// <summary>Creates a text box with spell checking and a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text box.</returns>
    internal static TextBox CreateBox(string text)
    {
        var box = new TextBox { Text = text };
        SpellCheck.SetIsEnabled(box, true);
        return box;
    }
}
