// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>One installed font face, described by the font file header and opened as a glyph typeface on demand.</summary>
internal sealed class SystemFontFace
{
    /// <summary>The number of style simulation combinations.</summary>
    private const int SimulationCount = 4;

    /// <summary>The number of values of a code point range: its first and its last code point.</summary>
    private const int RangeValues = 2;

    /// <summary>The glyph typeface opened for each simulation combination.</summary>
    private readonly GlyphTypeface?[] _glyphTypefaces = new GlyphTypeface?[SimulationCount];

    /// <summary>The simulation combinations whose font could not be opened.</summary>
    private int _failedSimulations;

    /// <summary>The code point ranges the face maps to glyphs, as pairs of the first and the last code point, or null until they are read.</summary>
    private int[]? _coverage;

    /// <summary>Initializes a new instance of the <see cref="SystemFontFace"/> class.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The zero-based face index within the file.</param>
    /// <param name="traits">The weight, stretch and style of the face.</param>
    /// <param name="familyNames">The localized family names of the face.</param>
    /// <param name="faceNames">The localized face names of the face.</param>
    internal SystemFontFace(
        string path,
        uint faceIndex,
        OpenTypeFontFaceTraits traits,
        (string LocaleName, string Text)[] familyNames,
        (string LocaleName, string Text)[] faceNames)
    {
        Path = path;
        FaceIndex = faceIndex;
        Traits = traits;
        Weight = FontWeight.FromOpenTypeWeight(traits.Weight);
        Stretch = FontStretch.FromOpenTypeStretch(traits.Stretch);
        Style = new(traits.Style);
        FamilyNames = familyNames;
        FaceNames = faceNames;
    }

    /// <summary>Gets a value indicating whether the system supplied the face classification.</summary>
    internal bool IsInstalledFace { get; init; }

    /// <summary>Gets the font file.</summary>
    internal string Path { get; }

    /// <summary>Gets the zero-based face index within the font file.</summary>
    internal uint FaceIndex { get; }

    /// <summary>Gets the classification of the face from the font tables.</summary>
    internal OpenTypeFontFaceTraits Traits { get; }

    /// <summary>Gets the weight of the face.</summary>
    internal FontWeight Weight { get; }

    /// <summary>Gets the stretch of the face.</summary>
    internal FontStretch Stretch { get; }

    /// <summary>Gets the style of the face.</summary>
    internal FontStyle Style { get; }

    /// <summary>Gets the localized family names of the face.</summary>
    internal (string LocaleName, string Text)[] FamilyNames { get; }

    /// <summary>Gets the localized face names of the face.</summary>
    internal (string LocaleName, string Text)[] FaceNames { get; }

    /// <summary>Gets the font location, with the face index as the fragment for faces after the first.</summary>
    internal Uri Location => FaceIndex == 0
        ? new(Path, UriKind.Absolute)
        : new(string.Create(CultureInfo.InvariantCulture, $"{new Uri(Path, UriKind.Absolute).AbsoluteUri}#{FaceIndex}"), UriKind.Absolute);

    /// <summary>Gets the weight, stretch and style as a matching vector.</summary>
    internal MatchingStyle MatchingStyle => MatchingStyle.Create(Style, Weight, Stretch);

    /// <summary>Gets a value indicating whether the face keeps an opened glyph typeface.</summary>
    internal bool IsOpen
    {
        get
        {
            for (var slot = 0; slot < SimulationCount; slot++)
            {
                if (Volatile.Read(ref _glyphTypefaces[slot]) is not null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Determines whether the face maps a code point to a glyph; the font is not kept open for it, only the ranges of code points the face covers.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="covered">Whether the face has a glyph for the code point.</param>
    /// <returns>Whether the font could be read.</returns>
    internal bool TryCovers(int codePoint, out bool covered)
    {
        var ranges = Volatile.Read(ref _coverage);
        if (ranges is null)
        {
            ranges = ReadCoverage();
            if (ranges is null)
            {
                covered = false;
                return false;
            }

            Volatile.Write(ref _coverage, ranges);
        }

        covered = Contains(ranges, codePoint);
        return true;
    }

    /// <summary>Opens the face as a glyph typeface, sharing one instance per simulation combination.</summary>
    /// <param name="simulations">The style simulations to apply.</param>
    /// <param name="glyphTypeface">The glyph typeface, when the font can be read.</param>
    /// <returns>Whether the font could be opened.</returns>
    internal bool TryOpen(StyleSimulations simulations, [NotNullWhen(true)] out GlyphTypeface? glyphTypeface)
    {
        var slot = (int)simulations;
        glyphTypeface = Volatile.Read(ref _glyphTypefaces[slot]);
        if (glyphTypeface is not null)
        {
            return true;
        }

        if ((Volatile.Read(ref _failedSimulations) & (1 << slot)) != 0)
        {
            return false;
        }

        try
        {
            glyphTypeface = new(Location, simulations) { InstalledTraits = IsInstalledFace ? Traits : null };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or ArgumentException or FormatException)
        {
            _ = Interlocked.Or(ref _failedSimulations, 1 << slot);
            glyphTypeface = null;
            return false;
        }

        glyphTypeface = Interlocked.CompareExchange(ref _glyphTypefaces[slot], glyphTypeface, null) ?? glyphTypeface;
        return true;
    }

    /// <summary>Checks whether a sorted list of code point ranges contains a code point.</summary>
    /// <param name="ranges">The ranges as pairs of the first and the last code point, ascending.</param>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether a range contains the code point.</returns>
    private static bool Contains(int[] ranges, int codePoint)
    {
        var low = 0;
        var high = (ranges.Length / RangeValues) - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / RangeValues);
            if (codePoint < ranges[middle * RangeValues])
            {
                high = middle - 1;
            }
            else if (codePoint > ranges[(middle * RangeValues) + 1])
            {
                low = middle + 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Joins the code points of a character map into ascending ranges.</summary>
    /// <param name="codePoints">The code points the face maps, in any order.</param>
    /// <returns>The ranges as pairs of the first and the last code point.</returns>
    private static int[] ToRanges(IEnumerable<int> codePoints)
    {
        var sorted = new List<int>(codePoints);
        sorted.Sort();
        var ranges = new List<int>();
        foreach (var codePoint in sorted)
        {
            if (ranges.Count != 0 && codePoint <= ranges[^1] + 1)
            {
                ranges[^1] = Math.Max(ranges[^1], codePoint);
                continue;
            }

            ranges.Add(codePoint);
            ranges.Add(codePoint);
        }

        return [.. ranges];
    }

    /// <summary>Reads the code points the face maps from the open font, or from the font opened for this purpose only.</summary>
    /// <returns>The ranges, or null when the font cannot be read.</returns>
    private int[]? ReadCoverage()
    {
        var glyphTypeface = Volatile.Read(ref _glyphTypefaces[(int)StyleSimulations.None]);
        try
        {
            glyphTypeface ??= new GlyphTypeface(Location, StyleSimulations.None);
            return ToRanges(glyphTypeface.CharacterToGlyphMap.Keys);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or ArgumentException or FormatException)
        {
            return null;
        }
    }
}
