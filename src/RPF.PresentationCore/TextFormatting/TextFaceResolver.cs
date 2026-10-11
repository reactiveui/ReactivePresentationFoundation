// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the font file of a typeface or of a family name.</summary>
internal static class TextFaceResolver
{
    /// <summary>Caches opened faces by file.</summary>
    private static readonly ConcurrentDictionary<(string Path, int FaceIndex, StyleSimulations Simulations), GlyphTypeface?> Opened = [];

    /// <summary>Resolves the face of a typeface from the font file its family names.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="face">Receives the face.</param>
    /// <returns>Whether the family names a font file that matches the typeface.</returns>
    internal static bool TryResolveFile(Typeface typeface, [NotNullWhen(true)] out GlyphTypeface? face)
    {
        try
        {
            if (typeface.TryGetGlyphTypeface(out var physical))
            {
                face = physical;
                return true;
            }
        }
        catch (NotSupportedException)
        {
            // The family names no exactly matching face.
        }

        face = null;
        return false;
    }

    /// <summary>Resolves the face of a typeface, first from the typeface itself and then from the installed fonts.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="face">Receives the face.</param>
    /// <returns>Whether a face was found.</returns>
    internal static bool TryResolve(Typeface typeface, [NotNullWhen(true)] out GlyphTypeface? face)
    {
        if (TryResolveFile(typeface, out face))
        {
            return true;
        }

        var source = typeface.FontFamily.Source;
        var family = source?.Split(',')[0].Trim();
        return family is { Length: > 0 } && SystemFontCatalog.Instance.TryFindFile(family, typeface.Weight, typeface.Style, out var path)
            ? TryOpen(path, 0, StyleSimulations.None, out face)
            : TryResolveThroughMaps(typeface, out face);
    }

    /// <summary>Resolves the face a shaped run names.</summary>
    /// <param name="path">The font file, or null.</param>
    /// <param name="family">The family name, or null.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="style">The style.</param>
    /// <param name="simulations">The simulations.</param>
    /// <param name="faceIndex">The index of the face in the font file, zero unless the file is a collection.</param>
    /// <param name="face">Receives the face.</param>
    /// <returns>Whether a face was found.</returns>
    internal static bool TryResolve(string? path, string? family, FontWeight weight, FontStyle style, StyleSimulations simulations, int faceIndex, [NotNullWhen(true)] out GlyphTypeface? face)
    {
        if (path is null && family is not null && SystemFontCatalog.Instance.TryFindFile(family, weight, style, out var found))
        {
            path = found;
            faceIndex = 0;
        }

        face = null;
        return path is not null && TryOpen(path, faceIndex, simulations, out face);
    }

    /// <summary>Gets the URI that opens a face of a font file, with the face index as the fragment for faces after the first.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The face index within the file.</param>
    /// <returns>The font URI.</returns>
    internal static Uri GetFaceUri(string path, int faceIndex)
    {
        var uri = new Uri(path, UriKind.Absolute);
        return faceIndex <= 0 ? uri : new(string.Create(CultureInfo.InvariantCulture, $"{uri.AbsoluteUri}#{faceIndex}"), UriKind.Absolute);
    }

    /// <summary>Opens a font file once.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The face index within the file.</param>
    /// <param name="simulations">The simulations.</param>
    /// <param name="face">Receives the face.</param>
    /// <returns>Whether the file opened.</returns>
    private static bool TryOpen(string path, int faceIndex, StyleSimulations simulations, [NotNullWhen(true)] out GlyphTypeface? face)
    {
        face = Opened.GetOrAdd((path, faceIndex, simulations), static key => Open(key.Path, key.FaceIndex, key.Simulations));
        return face is not null;
    }

    /// <summary>Opens a font file.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The face index within the file.</param>
    /// <param name="simulations">The simulations.</param>
    /// <returns>The face, or null when the file cannot be read.</returns>
    private static GlyphTypeface? Open(string path, int faceIndex, StyleSimulations simulations)
    {
        try
        {
            return new(GetFaceUri(path, faceIndex), simulations);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or ArgumentException or FormatException or UriFormatException)
        {
            return null;
        }
    }

    /// <summary>Resolves the face of a composite font with family maps of its own, which shows the characters through the face its maps give the space.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="face">Receives the face.</param>
    /// <returns>Whether the typeface has family maps and an installed face covers the space.</returns>
    private static bool TryResolveThroughMaps(Typeface typeface, [NotNullWhen(true)] out GlyphTypeface? face)
    {
        face = null;
        return typeface.TryGetFallbackMaps(out var maps, out var cacheKey)
            && SystemFontCatalog.Instance.TryResolveFallbackFace(maps, cacheKey, new(' ', null, typeface.Style, typeface.Weight, typeface.Stretch), out face);
    }
}
