// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform;

/// <summary>Maps the names of the keyboard layouts of an xkb keymap, such as "English (US)" or "German", to the languages they type.</summary>
internal static class KeyboardLayoutCultures
{
    /// <summary>The separator between the language and its variant in a layout name.</summary>
    private const string VariantStart = " (";

    /// <summary>The languages by the English name an xkb layout gives, with the region used when no variant names one.</summary>
    private static readonly (string Language, string Culture)[] Languages =
    [
        ("English", "en-US"),
        ("German", "de-DE"),
        ("French", "fr-FR"),
        ("Spanish", "es-ES"),
        ("Italian", "it-IT"),
        ("Portuguese", "pt-PT"),
        ("Russian", "ru-RU"),
        ("Japanese", "ja-JP"),
        ("Korean", "ko-KR"),
        ("Chinese", "zh-CN"),
        ("Polish", "pl-PL"),
        ("Turkish", "tr-TR"),
        ("Dutch", "nl-NL"),
        ("Swedish", "sv-SE"),
        ("Norwegian", "nb-NO"),
        ("Danish", "da-DK"),
        ("Finnish", "fi-FI"),
        ("Czech", "cs-CZ"),
        ("Slovak", "sk-SK"),
        ("Hungarian", "hu-HU"),
        ("Greek", "el-GR"),
        ("Hebrew", "he-IL"),
        ("Arabic", "ar-SA"),
        ("Ukrainian", "uk-UA"),
        ("Romanian", "ro-RO"),
        ("Bulgarian", "bg-BG"),
        ("Croatian", "hr-HR"),
        ("Serbian", "sr-Latn-RS"),
        ("Slovenian", "sl-SI"),
        ("Thai", "th-TH"),
        ("Vietnamese", "vi-VN"),
        ("Hindi", "hi-IN"),
        ("Persian", "fa-IR"),
        ("Icelandic", "is-IS"),
        ("Estonian", "et-EE"),
        ("Latvian", "lv-LV"),
        ("Lithuanian", "lt-LT"),
    ];

    /// <summary>The variants whose name is a region, by language and the text of the variant.</summary>
    private static readonly (string Language, string Variant, string Culture)[] Regions =
    [
        ("English", "UK", "en-GB"),
        ("English", "Canada", "en-CA"),
        ("English", "Australian", "en-AU"),
        ("English", "India", "en-IN"),
        ("German", "Austria", "de-AT"),
        ("German", "Switzerland", "de-CH"),
        ("French", "Canada", "fr-CA"),
        ("French", "Switzerland", "fr-CH"),
        ("French", "Belgium", "fr-BE"),
        ("Spanish", "Latin American", "es-MX"),
        ("Portuguese", "Brazil", "pt-BR"),
        ("Dutch", "Belgium", "nl-BE"),
        ("Chinese", "Taiwan", "zh-TW"),
    ];

    /// <summary>Gets the language a keyboard layout types.</summary>
    /// <param name="layoutName">The name of the layout in the keymap.</param>
    /// <returns>The culture; the invariant culture when the name is not one of a known language.</returns>
    internal static CultureInfo FromLayoutName(string layoutName)
    {
        var text = layoutName.Trim();
        var variantAt = text.IndexOf(VariantStart, StringComparison.Ordinal);
        var language = variantAt >= 0 ? text[..variantAt] : text;
        var variant = variantAt >= 0 ? text[(variantAt + VariantStart.Length)..].TrimEnd(')').Trim() : string.Empty;
        foreach (var (name, defaultCulture) in Languages)
        {
            if (language.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return Create(RegionOf(name, variant) ?? defaultCulture);
            }
        }

        return CultureInfo.InvariantCulture;
    }

    /// <summary>Finds the culture a variant of a language names by its region.</summary>
    /// <param name="language">The language.</param>
    /// <param name="variant">The text of the variant.</param>
    /// <returns>The culture name; null when the variant names no region.</returns>
    private static string? RegionOf(string language, string variant)
    {
        foreach (var (regionLanguage, regionVariant, culture) in Regions)
        {
            if (language == regionLanguage && variant.StartsWith(regionVariant, StringComparison.OrdinalIgnoreCase))
            {
                return culture;
            }
        }

        return null;
    }

    /// <summary>Creates a culture, falling back to its language and then to the invariant culture on a system without the culture data.</summary>
    /// <param name="name">The name of the culture.</param>
    /// <returns>The culture.</returns>
    private static CultureInfo Create(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
