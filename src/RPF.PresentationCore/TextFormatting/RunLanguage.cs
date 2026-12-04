// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Maps the culture of a text run to the language tag that the shaper takes for language specific glyph forms and fallback fonts.</summary>
internal static class RunLanguage
{
    /// <summary>The language tag of the default culture of a text, which shapes like the language of the system.</summary>
    private const string DefaultLanguageTag = "en-US";

    /// <summary>Gets the language tag of the culture of a run.</summary>
    /// <param name="properties">The properties of the run.</param>
    /// <returns>The IETF language tag, or null for the invariant culture, the default culture and a run without a culture.</returns>
    internal static string? Of(TextRunProperties properties)
    {
        var tag = properties.CultureInfo?.IetfLanguageTag;
        return string.IsNullOrEmpty(tag) || string.Equals(tag, DefaultLanguageTag, StringComparison.OrdinalIgnoreCase) ? null : tag;
    }
}
