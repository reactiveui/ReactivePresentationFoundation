// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media;

/// <summary>One of the composite fonts WPF defines for every system: Global User Interface, Global Monospace, Global Sans Serif and Global Serif.</summary>
internal sealed class SystemCompositeFont
{
    /// <summary>The number of fields of a typeface line.</summary>
    private const int TypefaceFieldCount = 9;

    /// <summary>The offset of the text after the kind letter and the space of a definition line.</summary>
    private const int TextOffset = 2;

    /// <summary>The kind letter of the name line.</summary>
    private const char NameLine = 'N';

    /// <summary>The kind letter of the baseline line.</summary>
    private const char BaselineLine = 'B';

    /// <summary>The kind letter of the line spacing line.</summary>
    private const char LineSpacingLine = 'L';

    /// <summary>The kind letter of a typeface line.</summary>
    private const char TypefaceLine = 'T';

    /// <summary>The kind letter of a map header line.</summary>
    private const char MapLine = 'M';

    /// <summary>The kind letter of a target family line.</summary>
    private const char TargetLine = 'G';

    /// <summary>The separator of the fields in a line.</summary>
    private const char FieldSeparator = '|';

    /// <summary>The separator of the entries of a family list or range list.</summary>
    private const string ListSeparator = ", ";

    /// <summary>The four system composite fonts in the order WPF lists them.</summary>
    private static readonly Lazy<SystemCompositeFont[]> Fonts = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>The family maps of the font, in lookup order.</summary>
    private readonly List<FontFamilyMap> _maps = [];

    /// <summary>The language of each family map, or null when the map applies to every language.</summary>
    private readonly List<string?> _mapLanguages = [];

    /// <summary>The English family name of the font.</summary>
    private string _name = string.Empty;

    /// <summary>The baseline in em units.</summary>
    private double _baseline;

    /// <summary>The line spacing in em units.</summary>
    private double _lineSpacing;

    /// <summary>The family map that is being read, or null before the first map line.</summary>
    private PendingMap? _pending;

    /// <summary>Initializes a new instance of the <see cref="SystemCompositeFont"/> class.</summary>
    /// <param name="definition">The definition in the line format of <see cref="SystemCompositeFontData"/>.</param>
    private SystemCompositeFont(string definition)
    {
        foreach (var line in definition.AsSpan().EnumerateLines())
        {
            ApplyLine(line[0], line[TextOffset..].ToString());
        }

        FlushMap();
    }

    /// <summary>Gets the four system composite fonts in the order WPF lists them.</summary>
    internal static SystemCompositeFont[] All => Fonts.Value;

    /// <summary>Gets the English family name of the font.</summary>
    internal string Name => _name;

    /// <summary>Gets the baseline in em units.</summary>
    internal double Baseline => _baseline;

    /// <summary>Gets the line spacing in em units.</summary>
    internal double LineSpacing => _lineSpacing;

    /// <summary>Gets the typefaces the composite font reports, with their fixed metrics.</summary>
    internal FamilyTypefaceCollection Typefaces { get; } = new();

    /// <summary>Gets the family maps of the font, in lookup order.</summary>
    internal IReadOnlyList<FontFamilyMap> Maps => _maps;

    /// <summary>Finds a system composite font by its English name.</summary>
    /// <param name="name">The family name, compared without regard to case.</param>
    /// <returns>The font, or null when the name is not a system composite font.</returns>
    internal static SystemCompositeFont? Find(string name)
    {
        foreach (var font in All)
        {
            if (string.Equals(font.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return font;
            }
        }

        return null;
    }

    /// <summary>Finds the typeface definition nearest to a requested style, weight and stretch.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <returns>The nearest typeface.</returns>
    internal FamilyTypeface? FindTypeface(FontStyle style, FontWeight weight, FontStretch stretch) =>
        CompositeFontStyleMatcher.Find(Typefaces, style, weight, stretch);

    /// <summary>Finds the family map that applies to a character in a language.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null for no language.</param>
    /// <returns>The first applicable map that contains the character, or null when no map does.</returns>
    internal FontFamilyMap? FindMap(int codePoint, string? languageTag)
    {
        var matched = FindMatchedLanguage(languageTag);
        for (var index = 0; index < _maps.Count; index++)
        {
            if (IsApplicable(_mapLanguages[index], matched) && _maps[index].InRange(codePoint))
            {
                return _maps[index];
            }
        }

        return null;
    }

    /// <summary>Loads the four system composite fonts.</summary>
    /// <returns>The fonts in the order WPF lists them.</returns>
    private static SystemCompositeFont[] Load() =>
    [
        new(SystemCompositeFontData.GlobalUserInterface),
        new(SystemCompositeFontData.GlobalMonospace),
        new(SystemCompositeFontData.GlobalSansSerif),
        new(SystemCompositeFontData.GlobalSerif),
    ];

    /// <summary>Joins a list continued over several lines.</summary>
    /// <param name="current">The text so far.</param>
    /// <param name="next">The next line.</param>
    /// <returns>The joined list.</returns>
    private static string Join(string current, string next) => current.Length == 0 ? next : $"{current}{ListSeparator}{next}";

    /// <summary>Parses a typeface line into a family typeface.</summary>
    /// <param name="text">The fields: weight, stretch, style, underline position and thickness, strikethrough position and thickness, caps height and x-height.</param>
    /// <returns>The family typeface.</returns>
    private static FamilyTypeface ParseTypeface(string text)
    {
        var fields = text.Split(FieldSeparator);
        if (fields.Length != TypefaceFieldCount)
        {
            throw new InvalidDataException("A system composite typeface line has an unexpected number of fields.");
        }

        return new()
        {
            Weight = fields[0] == nameof(FontWeights.Bold) ? FontWeights.Bold : FontWeights.Normal,
            Stretch = FontStretches.Normal,
            Style = FontStyles.Normal,
            UnderlinePosition = double.Parse(fields[3], CultureInfo.InvariantCulture),
            UnderlineThickness = double.Parse(fields[4], CultureInfo.InvariantCulture),
            StrikethroughPosition = double.Parse(fields[5], CultureInfo.InvariantCulture),
            StrikethroughThickness = double.Parse(fields[6], CultureInfo.InvariantCulture),
            CapsHeight = double.Parse(fields[7], CultureInfo.InvariantCulture),
            XHeight = double.Parse(fields[8], CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Checks whether a family map applies to the matched language.</summary>
    /// <param name="mapLanguage">The language of the family map, or null when the map applies to every language.</param>
    /// <param name="matched">The most specific language a map names that the text language matches, or null.</param>
    /// <returns>Whether the map applies.</returns>
    private static bool IsApplicable(string? mapLanguage, string? matched) =>
        mapLanguage is null || (matched is not null && Includes(mapLanguage, matched));

    /// <summary>Checks whether a map language covers a requested language.</summary>
    /// <param name="mapLanguage">The language of the family map.</param>
    /// <param name="language">The matched language.</param>
    /// <returns>Whether the languages are equal or the requested language is a refinement of the map language.</returns>
    private static bool Includes(string mapLanguage, string language) =>
        language.Equals(mapLanguage, StringComparison.OrdinalIgnoreCase)
        || (language.Length > mapLanguage.Length && language[mapLanguage.Length] == '-' && language.StartsWith(mapLanguage, StringComparison.OrdinalIgnoreCase));

    /// <summary>Applies one line of the definition.</summary>
    /// <param name="kind">The kind letter: N name, B baseline, L line spacing, T typeface, M map, G target families, U Unicode ranges.</param>
    /// <param name="text">The text after the kind letter.</param>
    private void ApplyLine(char kind, string text)
    {
        if (kind == NameLine)
        {
            _name = text;
        }
        else if (kind == BaselineLine)
        {
            _baseline = double.Parse(text, CultureInfo.InvariantCulture);
        }
        else if (kind == LineSpacingLine)
        {
            _lineSpacing = double.Parse(text, CultureInfo.InvariantCulture);
        }
        else if (kind == TypefaceLine)
        {
            Typefaces.Add(ParseTypeface(text));
        }
        else if (kind == MapLine)
        {
            StartMap(text);
        }
        else if (kind == TargetLine)
        {
            _pending!.Targets = Join(_pending.Targets, text);
        }
        else
        {
            _pending!.Ranges = Join(_pending.Ranges, text);
        }
    }

    /// <summary>Starts a family map from its header line.</summary>
    /// <param name="text">The header text, "language|scale".</param>
    private void StartMap(string text)
    {
        FlushMap();
        var separator = text.IndexOf(FieldSeparator, StringComparison.Ordinal);
        var language = text[..separator];
        _pending = new(language.Length == 0 ? null : language, double.Parse(text.AsSpan(separator + 1), CultureInfo.InvariantCulture));
    }

    /// <summary>Adds the family map that was read last.</summary>
    private void FlushMap()
    {
        if (_pending is not { } pending)
        {
            return;
        }

        var map = new FontFamilyMap { Unicode = pending.Ranges, Target = pending.Targets, Scale = pending.Scale };
        if (pending.Language is not null)
        {
            map.Language = XmlLanguage.GetLanguage(pending.Language);
        }

        _maps.Add(map);
        _mapLanguages.Add(pending.Language);
        _pending = null;
    }

    /// <summary>Finds the most specific language among the requested language and its parents that some map names.</summary>
    /// <param name="languageTag">The requested language tag.</param>
    /// <returns>The matched language, or null when no map names the language or a parent of it.</returns>
    private string? FindMatchedLanguage(string? languageTag)
    {
        var candidate = languageTag ?? string.Empty;
        while (candidate.Length != 0)
        {
            foreach (var mapLanguage in _mapLanguages)
            {
                if (string.Equals(mapLanguage, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            var cut = candidate.LastIndexOf('-');
            candidate = cut < 0 ? string.Empty : candidate[..cut];
        }

        return null;
    }

    /// <summary>A family map that is being read.</summary>
    private sealed class PendingMap
    {
        /// <summary>Initializes a new instance of the <see cref="PendingMap"/> class.</summary>
        /// <param name="language">The language of the map, or null.</param>
        /// <param name="scale">The scale of the map.</param>
        internal PendingMap(string? language, double scale)
        {
            Language = language;
            Scale = scale;
        }

        /// <summary>Gets the language of the map, or null when it applies to every language.</summary>
        internal string? Language { get; }

        /// <summary>Gets the scale of the map.</summary>
        internal double Scale { get; }

        /// <summary>Gets or sets the target family list.</summary>
        internal string Targets { get; set; } = string.Empty;

        /// <summary>Gets or sets the Unicode range list.</summary>
        internal string Ranges { get; set; } = string.Empty;
    }
}
