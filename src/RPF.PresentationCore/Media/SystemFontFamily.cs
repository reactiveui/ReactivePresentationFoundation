// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace System.Windows.Media;

/// <summary>An installed font family: its localized names and its faces.</summary>
internal sealed class SystemFontFamily
{
    /// <summary>The faces of the family, ordered by stretch, weight and style once the family is sealed.</summary>
    private readonly List<SystemFontFace> _faces = [];

    /// <summary>The first name found for each locale across the faces.</summary>
    private readonly SortedDictionary<string, string> _names = new(StringComparer.Ordinal);

    /// <summary>The metrics of the family, read from the regular face on first use.</summary>
    private FamilyMetrics? _metrics;

    /// <summary>The exact backing face for each native simulated style.</summary>
    private List<(OpenTypeFontFaceTraits Traits, SystemFontFace Face, StyleSimulations Simulations)>? _simulatedFaces;

    /// <summary>The faces of the family after sealing.</summary>
    private SystemFontFace[] _sealedFaces = [];

    /// <summary>Initializes a new instance of the <see cref="SystemFontFamily"/> class.</summary>
    /// <param name="name">The primary family name.</param>
    internal SystemFontFamily(string name) => Name = name;

    /// <summary>Gets the primary family name, which is the English name when the family has one.</summary>
    internal string Name { get; }

    /// <summary>Gets the faces of the family, ordered by stretch, weight and style.</summary>
    internal SystemFontFace[] Faces => _sealedFaces;

    /// <summary>Gets native enumeration order including simulations, when supplied by the system.</summary>
    internal OpenTypeFontFaceTraits[]? InstalledStyles { get; private set; }

    /// <summary>Gets the family names with their locale names.</summary>
    internal IEnumerable<KeyValuePair<string, string>> Names => _names;

    /// <summary>Gets the family names keyed by language, as WPF reports them.</summary>
    /// <returns>A new dictionary of the family names.</returns>
    internal Dictionary<XmlLanguage, string> GetLocalizedNames()
    {
        var result = new Dictionary<XmlLanguage, string>(_names.Count);
        foreach (var (locale, name) in _names)
        {
            _ = result.TryAdd(XmlLanguage.GetLanguage(locale), name);
        }

        return result;
    }

    /// <summary>Gets the baseline and line spacing of the family, which DirectWrite takes from the face nearest to normal weight, stretch and style.</summary>
    /// <returns>The baseline and line spacing in em units, or those of the Global User Interface composite font when no face can be read.</returns>
    internal (double Baseline, double LineSpacing) GetMetrics()
    {
        var metrics = Volatile.Read(ref _metrics);
        if (metrics is null)
        {
            metrics = ReadMetrics();
            Volatile.Write(ref _metrics, metrics);
        }

        return (metrics.Baseline, metrics.LineSpacing);
    }

    /// <summary>Adds a face while the collection is being built.</summary>
    /// <param name="face">The face.</param>
    internal void Add(SystemFontFace face)
    {
        _faces.Add(face);
        foreach (var (locale, text) in face.FamilyNames)
        {
            _ = _names.TryAdd(locale, text);
        }
    }

    /// <summary>Records the native simulation and its underlying file for exact style requests.</summary>
    /// <param name="traits">The enumerated style.</param>
    /// <param name="path">The local file.</param>
    /// <param name="index">The face and instance index.</param>
    /// <param name="simulations">The native simulations.</param>
    internal void AddSimulation(OpenTypeFontFaceTraits traits, string path, uint index, StyleSimulations simulations)
    {
        for (var i = 0; i < _faces.Count; i++)
        {
            var face = _faces[i];
            if (face.FaceIndex == index && string.Equals(face.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                (_simulatedFaces ??= []).Add((traits, face, simulations));
                return;
            }
        }
    }

    /// <summary>Preserves native face precedence and the separate enumeration order of simulated styles.</summary>
    /// <param name="styles">The native style list.</param>
    /// <returns>Whether this family has physical faces.</returns>
    internal bool SealInstalled(OpenTypeFontFaceTraits[] styles)
    {
        InstalledStyles = styles;
        _sealedFaces = [.. _faces];
        return _sealedFaces.Length != 0;
    }

    /// <summary>Orders faces and collapses repeated traits within a source.</summary>
    /// <param name="preserveDistinctSources">Whether equal traits in different files remain separate in an explicit location.</param>
    internal void Seal(bool preserveDistinctSources)
    {
        _faces.Sort(CompareFaces);
        var result = new List<SystemFontFace>(_faces.Count);
        foreach (var face in _faces)
        {
            if (result.Count != 0 && HasSameTraits(result[^1], face)
                && (!preserveDistinctSources || string.Equals(result[^1].Path, face.Path, StringComparison.Ordinal)))
            {
                continue;
            }

            result.Add(face);
        }

        _sealedFaces = [.. result];
    }

    /// <summary>Finds the face that matches a name in any language.</summary>
    /// <param name="faceName">The face name, such as "Bold Italic".</param>
    /// <returns>The face, or null when no face has the name.</returns>
    internal SystemFontFace? FindFaceByName(ReadOnlySpan<char> faceName)
    {
        foreach (var face in _sealedFaces)
        {
            foreach (var (_, text) in face.FaceNames)
            {
                if (faceName.Equals(text, StringComparison.OrdinalIgnoreCase))
                {
                    return face;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the face WPF would pick for a requested style, weight and stretch.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <param name="excluded">The faces that must not be returned, or null.</param>
    /// <returns>The nearest face, or null when every face is excluded.</returns>
    internal SystemFontFace? FindNearestFace(FontStyle style, FontWeight weight, FontStretch stretch, ReadOnlySpan<SystemFontFace> excluded = default)
    {
        var target = MatchingStyle.Create(style, weight, stretch);
        SystemFontFace? best = null;
        var bestVector = default(MatchingStyle);
        foreach (var face in _sealedFaces)
        {
            if (IsExcluded(excluded, face))
            {
                continue;
            }

            // WPF offers an oblique simulation for every upright face, even beside a
            // physical italic. Prefer an actual oblique face on an otherwise equal match.
            var vector = face.MatchingStyle;
            if (style == FontStyles.Oblique && face.Style == FontStyles.Normal)
            {
                vector = vector with { Y = target.Y };
            }

            if (best is null || vector.IsBetterMatch(target, bestVector)
                || (vector == bestVector && face.Style == style && best.Style != style))
            {
                best = face;
                bestVector = vector;
            }
        }

        return best;
    }

    /// <summary>Finds the nearest face that can be opened and the style simulations it needs.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <param name="face">The chosen face.</param>
    /// <param name="glyphTypeface">The opened glyph typeface, including simulations.</param>
    /// <returns>Whether a face could be opened.</returns>
    internal bool TryOpenNearestFace(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch,
        [NotNullWhen(true)] out SystemFontFace? face,
        [NotNullWhen(true)] out GlyphTypeface? glyphTypeface)
    {
        if (_simulatedFaces is { } entries)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.Traits.Weight == weight.ToOpenTypeWeight() && entry.Traits.Stretch == stretch.ToOpenTypeStretch()
                    && new FontStyle(entry.Traits.Style) == style && entry.Face.TryOpen(entry.Simulations, out glyphTypeface))
                {
                    face = entry.Face;
                    return true;
                }
            }
        }

        SystemFontFace[]? failed = null;
        for (var failedCount = 0; FindNearestFace(style, weight, stretch, failed.AsSpan(0, failedCount)) is { } candidate; failedCount++)
        {
            var simulations = SystemFontMatcher.GetSimulations(style, weight, candidate);
            if (candidate.TryOpen(simulations, out glyphTypeface))
            {
                face = candidate;
                return true;
            }

            failed ??= new SystemFontFace[_sealedFaces.Length];
            failed[failedCount] = candidate;
        }

        face = null;
        glyphTypeface = null;
        return false;
    }

    /// <summary>Determines whether the face of the family nearest to normal weight, stretch and style has a glyph for a character; the fonts are not kept open for it.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the face covers the character.</returns>
    internal bool Covers(int codePoint)
    {
        var failed = new SystemFontFace[_sealedFaces.Length];
        for (var failedCount = 0; FindNearestFace(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, failed.AsSpan(0, failedCount)) is { } candidate; failedCount++)
        {
            if (candidate.TryCovers(codePoint, out var covered))
            {
                return covered;
            }

            failed[failedCount] = candidate;
        }

        return false;
    }

    /// <summary>Checks whether a face is in a list of excluded faces.</summary>
    /// <param name="excluded">The excluded faces.</param>
    /// <param name="face">The face to look for.</param>
    /// <returns>Whether the face is excluded.</returns>
    private static bool IsExcluded(ReadOnlySpan<SystemFontFace> excluded, SystemFontFace face)
    {
        foreach (var candidate in excluded)
        {
            if (ReferenceEquals(candidate, face))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compares two faces by stretch, weight, style, then file and index.</summary>
    /// <param name="left">The first face.</param>
    /// <param name="right">The second face.</param>
    /// <returns>The comparison result.</returns>
    private static int CompareFaces(SystemFontFace left, SystemFontFace right)
    {
        var result = left.Stretch.ToOpenTypeStretch().CompareTo(right.Stretch.ToOpenTypeStretch());
        if (result == 0)
        {
            result = left.Weight.ToOpenTypeWeight().CompareTo(right.Weight.ToOpenTypeWeight());
        }

        if (result == 0)
        {
            result = left.Style.GetHashCode().CompareTo(right.Style.GetHashCode());
        }

        if (result == 0)
        {
            result = string.CompareOrdinal(left.Path, right.Path);
        }

        return result == 0 ? left.FaceIndex.CompareTo(right.FaceIndex) : result;
    }

    /// <summary>Checks whether two faces have the same stretch, weight and style.</summary>
    /// <param name="left">The first face.</param>
    /// <param name="right">The second face.</param>
    /// <returns>Whether the traits are equal.</returns>
    private static bool HasSameTraits(SystemFontFace left, SystemFontFace right) =>
        left.Stretch == right.Stretch && left.Weight == right.Weight && left.Style == right.Style;

    /// <summary>Reads the family metrics from the regular face.</summary>
    /// <returns>The metrics.</returns>
    private FamilyMetrics ReadMetrics()
    {
        if (TryOpenNearestFace(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, out _, out var glyphTypeface))
        {
            var (baseline, lineSpacing) = glyphTypeface.ReadFamilyMetrics();
            return new(baseline, lineSpacing);
        }

        var composite = SystemCompositeFont.All[0];
        return new(composite.Baseline, composite.LineSpacing);
    }

    /// <summary>The baseline and line spacing of a family.</summary>
    /// <param name="Baseline">The baseline in em units.</param>
    /// <param name="LineSpacing">The line spacing in em units.</param>
    private sealed record FamilyMetrics(double Baseline, double LineSpacing);
}
