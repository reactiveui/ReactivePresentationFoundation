// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.MacOS;

/// <summary>Maps the languages of the keyboard input sources of macOS to cultures and picks the source of a culture. It uses no Text Input Sources API, so it is tested on every platform.</summary>
internal static class MacInputLanguages
{
    /// <summary>The character that separates the parts of a language tag of Text Input Sources, which some sources write with an underscore.</summary>
    private const char TagSeparator = '-';

    /// <summary>The underscore some language tags use between their parts.</summary>
    private const char AlternativeSeparator = '_';

    /// <summary>Converts the language tags of one input source to the culture of the source.</summary>
    /// <param name="tags">The tags of <c>kTISPropertyInputSourceLanguages</c>, the primary language first.</param>
    /// <returns>The specific culture of the first tag the system knows, such as en-US for <c>en</c>; <see langword="null"/> when no tag is known.</returns>
    internal static CultureInfo? FromTags(IReadOnlyList<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        foreach (var tag in tags)
        {
            if (FromTag(tag) is { } culture)
            {
                return culture;
            }
        }

        return null;
    }

    /// <summary>Builds the list of input languages of the enabled input sources.</summary>
    /// <param name="sources">The cultures of the sources in the order of the system; a source that has no known language is <see langword="null"/>.</param>
    /// <param name="fallback">The language the list holds when the sources name none.</param>
    /// <returns>The languages without a language that is listed twice, in the order of the first source of each.</returns>
    internal static List<CultureInfo> BuildList(IReadOnlyList<CultureInfo?> sources, CultureInfo fallback)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(fallback);
        List<CultureInfo> languages = [];
        foreach (var culture in sources)
        {
            if (culture is not null && !Contains(languages, culture))
            {
                languages.Add(culture);
            }
        }

        if (languages.Count == 0)
        {
            languages.Add(fallback);
        }

        return languages;
    }

    /// <summary>Finds the input source that types a language.</summary>
    /// <param name="sources">The cultures of the sources in the order of the system; a source that has no known language is <see langword="null"/>.</param>
    /// <param name="language">The language to switch to.</param>
    /// <returns>The index of the first source of exactly that culture, else of the first source of the same language; -1 when there is none.</returns>
    internal static int IndexOf(IReadOnlyList<CultureInfo?> sources, CultureInfo language)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(language);
        for (var index = 0; index < sources.Count; index++)
        {
            if (sources[index] is { } culture && culture.Name.Equals(language.Name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        for (var index = 0; index < sources.Count; index++)
        {
            if (sources[index] is { } culture && culture.TwoLetterISOLanguageName.Equals(language.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Converts one language tag, trying shorter tags when the system does not know the whole tag.</summary>
    /// <param name="tag">The tag, such as <c>zh-Hans</c> or <c>pt_BR</c>.</param>
    /// <returns>The specific culture, or <see langword="null"/>.</returns>
    private static CultureInfo? FromTag(string tag)
    {
        var name = tag.Replace(AlternativeSeparator, TagSeparator);
        while (name.Length > 0)
        {
            if (TryCreate(name) is { } culture)
            {
                return culture;
            }

            var cut = name.LastIndexOf(TagSeparator);
            name = cut < 0 ? string.Empty : name[..cut];
        }

        return null;
    }

    /// <summary>Creates the specific culture of a name.</summary>
    /// <param name="name">The culture name.</param>
    /// <returns>The culture, or <see langword="null"/> when the system does not know the name.</returns>
    private static CultureInfo? TryCreate(string name)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(name, predefinedOnly: true);
            return culture.IsNeutralCulture ? CultureInfo.CreateSpecificCulture(culture.Name) : culture;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Tells whether a list holds a culture.</summary>
    /// <param name="languages">The list.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Whether a culture of the same name is in the list.</returns>
    private static bool Contains(List<CultureInfo> languages, CultureInfo culture)
    {
        foreach (var listed in languages)
        {
            if (listed.Name.Equals(culture.Name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
