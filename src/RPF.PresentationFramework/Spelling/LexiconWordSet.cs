// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Globalization;

namespace RPF.Presentation.Spelling;

/// <summary>The words of a custom dictionary of the <c>.lex</c> format: one word on each line, and an optional first line <c>#LID nnnn</c> that limits the dictionary to a language.</summary>
internal sealed class LexiconWordSet
{
    /// <summary>The start of the line that names the language of the dictionary.</summary>
    private const string LanguageMarker = "#LID";

    /// <summary>The start of a comment line.</summary>
    private const char CommentMarker = '#';

    /// <summary>The characters that separate the language of a tag from its region.</summary>
    private static readonly SearchValues<char> TagSeparators = SearchValues.Create("-_");

    /// <summary>The words of the dictionary.</summary>
    private readonly HashSet<string> _words = [with(StringComparer.Ordinal)];

    /// <summary>The two-letter code of the language the dictionary is limited to, or null when it applies to every language.</summary>
    private readonly string? _language;

    /// <summary>The IETF language tag of the locale identifier, or an empty text when the dictionary applies to every language.</summary>
    private readonly string _languageTag = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="LexiconWordSet"/> class.</summary>
    /// <param name="content">The content of the file.</param>
    internal LexiconWordSet(string content)
    {
        var first = true;
        foreach (var rawLine in content.TrimStart('\uFEFF').Split('\n'))
        {
            var line = rawLine.Trim();
            if (first && line.StartsWith(LanguageMarker, StringComparison.OrdinalIgnoreCase))
            {
                (_language, _languageTag) = ResolveLanguage(line[LanguageMarker.Length..]);
            }
            else if (line.Length > 0 && line[0] != CommentMarker)
            {
                _ = _words.Add(line);
            }

            first = first && line.Length == 0;
        }
    }

    /// <summary>Gets the IETF language tag of the locale the dictionary is limited to, or an empty text when it applies to every language.</summary>
    internal string LanguageTag => _languageTag;

    /// <summary>Gets the words of the dictionary.</summary>
    internal IReadOnlyCollection<string> Words => _words;

    /// <summary>Gets the number of words.</summary>
    internal int Count => _words.Count;

    /// <summary>Checks whether the dictionary is used for a language.</summary>
    /// <param name="languageTag">The IETF language tag, such as <c>en-US</c>.</param>
    /// <returns>Whether the dictionary is not limited to a language, or is limited to the language of the tag.</returns>
    internal bool AppliesTo(string languageTag)
    {
        if (_language is null)
        {
            return true;
        }

        var end = languageTag.AsSpan().IndexOfAny(TagSeparators);
        var primary = end < 0 ? languageTag : languageTag[..end];
        return string.Equals(primary, _language, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Checks whether a word is in the dictionary. As in the word lists, a capitalised word and a word in capitals are in the dictionary when the word in lower case is.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether the dictionary accepts the word.</returns>
    internal bool Contains(string word)
    {
        if (_words.Contains(word))
        {
            return true;
        }

        var culture = CultureInfo.InvariantCulture;
        return SpellingCasing.Classify(word) switch
        {
            CapitalizationKind.InitialCap => _words.Contains(SpellingCasing.ToLower(word, culture)),
            CapitalizationKind.AllCaps => _words.Contains(SpellingCasing.ToTitle(word, culture)) || _words.Contains(SpellingCasing.ToLower(word, culture)),
            _ => false,
        };
    }

    /// <summary>Finds the language of a locale identifier.</summary>
    /// <param name="identifier">The identifier as a decimal number.</param>
    /// <returns>The two-letter code and the IETF tag of the language, or null and an empty text when the identifier is not known on this system.</returns>
    private static (string? Language, string Tag) ResolveLanguage(string identifier)
    {
        if (!int.TryParse(identifier.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var lcid) || lcid <= 0)
        {
            return (null, string.Empty);
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(lcid);
            return (culture.TwoLetterISOLanguageName, culture.IetfLanguageTag);
        }
        catch (CultureNotFoundException)
        {
            return (null, string.Empty);
        }
    }
}
