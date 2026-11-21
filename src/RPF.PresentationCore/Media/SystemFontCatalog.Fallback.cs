// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Font fallback through the system composite fonts.</summary>
internal sealed partial class SystemFontCatalog
{
    /// <summary>The fallback results found so far; a null face records that no installed family covers the character.</summary>
    private readonly ConcurrentDictionary<(string Composite, int CodePoint, string Language), SystemFontFamily?> _fallbackFamilies = new();

    /// <summary>Finds an installed family by its name in any language, without regard to case.</summary>
    /// <param name="name">The family name.</param>
    /// <returns>The family, or null when no installed family has the name.</returns>
    internal SystemFontFamily? FindFamily(string name) => _byName.GetValueOrDefault(name.Trim());

    /// <summary>Finds the face a composite font uses for a character, substituting installed families for the Windows families it names.</summary>
    /// <param name="composite">The composite font, such as Global User Interface.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null.</param>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <param name="glyphTypeface">The face that covers the character.</param>
    /// <returns>Whether an installed face covers the character.</returns>
    /// <remarks>
    /// The families the family map names are tried in order. When none is installed and covers the character the
    /// ordered list of widely installed families for the script of the character is tried, and then every installed family in name order.
    /// </remarks>
    internal bool TryResolveFallbackFace(
        SystemCompositeFont composite,
        int codePoint,
        string? languageTag,
        FontStyle style,
        FontWeight weight,
        FontStretch stretch,
        [NotNullWhen(true)] out GlyphTypeface? glyphTypeface)
    {
        var key = (composite.Name, codePoint, languageTag ?? string.Empty);
        if (!_fallbackFamilies.TryGetValue(key, out var family))
        {
            family = FindFallbackFamily(composite, codePoint, languageTag);
            _fallbackFamilies[key] = family;
        }

        glyphTypeface = null;
        return family is not null && family.TryOpenNearestFace(style, weight, stretch, out _, out glyphTypeface);
    }

    /// <summary>Checks whether the regular face of a family has a glyph for a character.</summary>
    /// <param name="family">The family.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the face covers the character.</returns>
    private static bool Covers(SystemFontFamily family, int codePoint) =>
        family.TryOpenNearestFace(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, out _, out var face)
        && face.CharacterToGlyphMap.ContainsKey(codePoint);

    /// <summary>Finds the family that covers a character for a composite font.</summary>
    /// <param name="composite">The composite font.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null.</param>
    /// <returns>The family, or null when no installed family covers the character.</returns>
    private SystemFontFamily? FindFallbackFamily(SystemCompositeFont composite, int codePoint, string? languageTag)
    {
        var targets = composite.FindMap(codePoint, languageTag)?.Target;
        if (FindCoveringFamily(targets is null ? [] : targets.Split(','), codePoint) is { } named)
        {
            return named;
        }

        if (FindCoveringFamily(SystemFontFallback.GetPreferredFamilies(codePoint, languageTag), codePoint) is { } preferred)
        {
            return preferred;
        }

        foreach (var any in _families)
        {
            if (Covers(any, codePoint))
            {
                return any;
            }
        }

        return null;
    }

    /// <summary>Finds the first installed family of a list of names that covers a character.</summary>
    /// <param name="names">The family names in order of preference.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>The family, or null when no listed family is installed and covers the character.</returns>
    private SystemFontFamily? FindCoveringFamily(string[] names, int codePoint)
    {
        foreach (var name in names)
        {
            if (FindFamily(name) is { } family && Covers(family, codePoint))
            {
                return family;
            }
        }

        return null;
    }
}
