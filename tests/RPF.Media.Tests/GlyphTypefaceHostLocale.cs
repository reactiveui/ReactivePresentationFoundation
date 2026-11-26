// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Media.Tests;

/// <summary>Names the locale under which a font name with a host-dependent language is reported.</summary>
internal static class GlyphTypefaceHostLocale
{
    /// <summary>The locale an invariant host culture resolves to.</summary>
    private const string InvariantHostLocale = "en-US";

    /// <summary>The language ID of an unspecified custom locale.</summary>
    private const int CustomUnspecifiedLanguage = 0x1000;

    /// <summary>The language ID of the UI default of a custom locale.</summary>
    private const int CustomUiDefaultLanguage = 0x1400;

    /// <summary>Gets the locale name under which a name record with a host-dependent language ID is ordered, in lowercase.</summary>
    /// <param name="language">The language ID, which is neutral, a user, UI or custom default, or custom.</param>
    /// <returns>The locale name.</returns>
    internal static string GetLocaleName(int language) => language switch
    {
        CustomUnspecifiedLanguage => "und",
        CustomUiDefaultLanguage => GetName(CultureInfo.CurrentUICulture),
        _ => GetName(CultureInfo.CurrentCulture),
    };

    /// <summary>Gets the culture a name record with the user-default language ID is reported under.</summary>
    /// <returns>The current culture, or English (United States) when the current culture is the invariant culture.</returns>
    internal static CultureInfo GetUserDefaultCulture() =>
        CultureInfo.CurrentCulture.Name.Length == 0 ? CultureInfo.GetCultureInfo(InvariantHostLocale) : CultureInfo.CurrentCulture;

    /// <summary>Reads the first text of a localized name dictionary.</summary>
    /// <param name="names">The dictionary.</param>
    /// <returns>The text of its first entry, or null when it has none.</returns>
    internal static string? GetFirstText(IDictionary<CultureInfo, string> names)
    {
        using var values = names.Values.GetEnumerator();
        return values.MoveNext() ? values.Current : null;
    }

    /// <summary>Gets the lowercase name of a culture, with the invariant culture reported as English (United States).</summary>
    /// <param name="culture">The culture.</param>
    /// <returns>The name.</returns>
    private static string GetName(CultureInfo culture) => culture.Name.Length == 0 ? InvariantHostLocale.ToLowerInvariant() : culture.Name.ToLowerInvariant();
}
