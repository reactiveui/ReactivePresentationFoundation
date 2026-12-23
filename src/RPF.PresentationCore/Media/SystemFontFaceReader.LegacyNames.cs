// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reads physical font families and legacy style names.</summary>
internal static partial class SystemFontFaceReader
{
    /// <summary>The native English legacy style vocabulary verified by controlled fonts.</summary>
    private static readonly string[] LegacyStyleWords =
    [
        "Regular", "Normal", "Roman", "Book", "Light", "Bold", "Semibold", "Italic", "Oblique",
        "Medium", "Demi", "DemiBold", "Black", "Heavy", "Thin", "ExtraBold", "UltraBold", "Wide",
        "Narrow", "Compressed", "Expanded", "Condensed", "Ultra",
    ];

    /// <summary>Preserves non-style legacy subfamily words in the physical family identity.</summary>
    /// <param name="image">The reduced font image.</param>
    /// <returns>The family and face names.</returns>
    private static ((string LocaleName, string Text)[] FamilyNames, (string LocaleName, string Text)[] FaceNames) SelectLegacyNames(byte[] image)
    {
        var families = ReadNames(image, LegacyFamilyId);
        var faces = ReadNames(image, LegacyFaceId);
        for (var i = 0; faces.Length != 0 && i < families.Length; i++)
        {
            var text = PickText(faces, families[i].LocaleName);
            var suffix = GetNonStyleWords(text);
            if (suffix.Length != 0)
            {
                families[i] = (families[i].LocaleName, $"{families[i].Text} {suffix}");
            }
        }

        return (families, faces);
    }

    /// <summary>Removes recognized English weight, width and slope words from a legacy subfamily.</summary>
    /// <param name="text">The subfamily.</param>
    /// <returns>The words that distinguish the physical family.</returns>
    private static string GetNonStyleWords(string text)
    {
        var words = text.AsSpan().Trim();
        if (words.Equals("Semi Bold", StringComparison.OrdinalIgnoreCase) || words.Equals("Extra Light", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        while (!words.IsEmpty)
        {
            var end = words.IndexOfAny(' ', '-');
            if (end < 0)
            {
                end = words.Length;
            }

            if (!IsLegacyStyleWord(words[..end]))
            {
                break;
            }

            words = words[end..].TrimStart(" -");
        }

        while (!words.IsEmpty)
        {
            var start = words.LastIndexOfAny(' ', '-') + 1;
            if (!IsLegacyStyleWord(words[start..]))
            {
                break;
            }

            words = words[..start].TrimEnd(" -");
        }

        return words.SequenceEqual(text) ? text : words.ToString();
    }

    /// <summary>Recognizes the style words observed in native legacy family normalization.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether the word describes weight, width or slope.</returns>
    private static bool IsLegacyStyleWord(ReadOnlySpan<char> word)
    {
        foreach (var style in LegacyStyleWords)
        {
            if (word.Equals(style, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
