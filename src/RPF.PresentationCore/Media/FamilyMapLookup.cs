// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontFace/CompositeFontInfo.cs.
namespace System.Windows.Media;

/// <summary>Chooses the family map of a composite font for a character and a language.</summary>
internal static class FamilyMapLookup
{
    /// <summary>Finds the family map that applies to a character in a language.</summary>
    /// <param name="maps">The family maps in lookup order.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null for no language.</param>
    /// <returns>The first applicable map that contains the character, or null when no map does.</returns>
    /// <remarks>
    /// A map without a language applies to every language. A map with a language applies when it is the most specific
    /// language among the text language and its parents that some map names, or a parent of that language.
    /// </remarks>
    internal static FontFamilyMap? Find(IList<FontFamilyMap> maps, int codePoint, string? languageTag)
    {
        var matched = FindMatchedLanguage(maps, languageTag);
        for (var index = 0; index < maps.Count; index++)
        {
            var map = maps[index];
            if (IsApplicable(map.Language?.IetfLanguageTag, matched) && map.InRange(codePoint))
            {
                return map;
            }
        }

        return null;
    }

    /// <summary>Checks whether a family map applies to the matched language.</summary>
    /// <param name="mapLanguage">The language of the family map, or null when the map applies to every language.</param>
    /// <param name="matched">The most specific language a map names that the text language matches, or null.</param>
    /// <returns>Whether the map applies.</returns>
    private static bool IsApplicable(string? mapLanguage, string? matched) =>
        string.IsNullOrEmpty(mapLanguage) || (matched is not null && Includes(mapLanguage, matched));

    /// <summary>Checks whether a map language covers a requested language.</summary>
    /// <param name="mapLanguage">The language of the family map.</param>
    /// <param name="language">The matched language.</param>
    /// <returns>Whether the languages are equal or the requested language is a refinement of the map language.</returns>
    private static bool Includes(string mapLanguage, string language) =>
        language.Equals(mapLanguage, StringComparison.OrdinalIgnoreCase)
        || (language.Length > mapLanguage.Length && language[mapLanguage.Length] == '-' && language.StartsWith(mapLanguage, StringComparison.OrdinalIgnoreCase));

    /// <summary>Finds the most specific language among the requested language and its parents that some map names.</summary>
    /// <param name="maps">The family maps.</param>
    /// <param name="languageTag">The requested language tag.</param>
    /// <returns>The matched language, or null when no map names the language or a parent of it.</returns>
    private static string? FindMatchedLanguage(IList<FontFamilyMap> maps, string? languageTag)
    {
        var candidate = languageTag ?? string.Empty;
        while (candidate.Length != 0)
        {
            for (var index = 0; index < maps.Count; index++)
            {
                if (string.Equals(maps[index].Language?.IetfLanguageTag, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            var cut = candidate.LastIndexOf('-');
            candidate = cut < 0 ? string.Empty : candidate[..cut];
        }

        return null;
    }
}
