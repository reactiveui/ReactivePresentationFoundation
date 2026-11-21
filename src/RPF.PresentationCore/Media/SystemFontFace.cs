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

    /// <summary>The glyph typeface opened for each simulation combination.</summary>
    private readonly GlyphTypeface?[] _glyphTypefaces = new GlyphTypeface?[SimulationCount];

    /// <summary>The simulation combinations whose font could not be opened.</summary>
    private int _failedSimulations;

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
        Weight = FontWeight.FromOpenTypeWeight(traits.Weight);
        Stretch = FontStretch.FromOpenTypeStretch(traits.Stretch);
        Style = new(traits.Style);
        FamilyNames = familyNames;
        FaceNames = faceNames;
    }

    /// <summary>Gets the font file.</summary>
    internal string Path { get; }

    /// <summary>Gets the zero-based face index within the font file.</summary>
    internal uint FaceIndex { get; }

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
            glyphTypeface = GlyphTypeface.CreateForSystemFace(Location, simulations);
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
}
