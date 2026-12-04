// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>Maps an IETF language tag of a text control to a language of <c>NSSpellChecker</c>. It uses no AppKit API, so it is tested on every platform.</summary>
internal static class MacSpellLanguages
{
    /// <summary>The character that separates the parts of an IETF language tag.</summary>
    private const char TagSeparator = '-';

    /// <summary>The character that separates the parts of a language of <c>NSSpellChecker</c>.</summary>
    private const char AlternativeSeparator = '_';

    /// <summary>
    /// Finds the language of the spell checker that serves a language tag: the same tag, then the tag without its last part
    /// (<c>zh-Hans-CN</c>, <c>zh-Hans</c>, <c>zh</c>), then the first language of the same primary language.
    /// </summary>
    /// <param name="languageTag">The IETF language tag, such as <c>en-GB</c>.</param>
    /// <param name="available">The languages the spell checker names (<c>availableLanguages</c>), such as <c>en</c> and <c>en_US</c>.</param>
    /// <returns>The language as <paramref name="available"/> names it, or null when the spell checker has none for the tag.</returns>
    internal static string? Resolve(string languageTag, IReadOnlyList<string> available)
    {
        ArgumentNullException.ThrowIfNull(languageTag);
        ArgumentNullException.ThrowIfNull(available);
        var tag = languageTag.Trim().Replace(AlternativeSeparator, TagSeparator);
        if (tag.Length == 0)
        {
            return null;
        }

        var candidate = tag;
        while (candidate.Length > 0)
        {
            var exact = Find(available, candidate);
            if (exact is not null)
            {
                return exact;
            }

            var cut = candidate.LastIndexOf(TagSeparator);
            candidate = cut < 0 ? string.Empty : candidate[..cut];
        }

        return FindSamePrimary(available, PrimaryOf(tag));
    }

    /// <summary>Finds the primary language of a tag.</summary>
    /// <param name="tag">The tag with <c>-</c> as separator.</param>
    /// <returns>The part before the first separator.</returns>
    private static string PrimaryOf(string tag)
    {
        var cut = tag.IndexOf(TagSeparator);
        return cut < 0 ? tag : tag[..cut];
    }

    /// <summary>Finds a language that equals a tag, ignoring case and the kind of separator.</summary>
    /// <param name="available">The languages.</param>
    /// <param name="wanted">The tag with <c>-</c> as separator.</param>
    /// <returns>The language, or null.</returns>
    private static string? Find(IReadOnlyList<string> available, string wanted)
    {
        for (var index = 0; index < available.Count; index++)
        {
            if (string.Equals(available[index].Replace(AlternativeSeparator, TagSeparator), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return available[index];
            }
        }

        return null;
    }

    /// <summary>Finds the first language whose primary language is the given one.</summary>
    /// <param name="available">The languages.</param>
    /// <param name="primary">The primary language.</param>
    /// <returns>The language, or null.</returns>
    private static string? FindSamePrimary(IReadOnlyList<string> available, string primary)
    {
        for (var index = 0; index < available.Count; index++)
        {
            if (string.Equals(PrimaryOf(available[index].Replace(AlternativeSeparator, TagSeparator)), primary, StringComparison.OrdinalIgnoreCase))
            {
                return available[index];
            }
        }

        return null;
    }
}
