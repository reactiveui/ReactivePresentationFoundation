// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Identifies a font family by its source name.</summary>
[System.ComponentModel.TypeConverter(typeof(FontFamilyConverter))]
[System.Windows.Markup.ValueSerializer(typeof(FontFamilyValueSerializer))]
public class FontFamily
{
    /// <summary>The maximum supported multiplier of em.</summary>
    private const double MaximumEmMultiplier = 100;

    /// <summary>The family WPF substitutes when a composite font has no family map.</summary>
    private const string NullFontFamilyName = "Arial";

    /// <summary>The state of a family whose serving fonts are not decided yet.</summary>
    private const int NotDecided = 0;

    /// <summary>The state of a family served by the strict reader of one explicit font file.</summary>
    private const int StrictSingleFont = 1;

    /// <summary>The state of a family served by the installed fonts.</summary>
    private const int InstalledFonts = 2;

    /// <summary>The shared empty map collection for named physical families.</summary>
    private static readonly FontFamilyMapCollection EmptyFamilyMaps = new();

    /// <summary>The source family name.</summary>
    private readonly string _source;

    /// <summary>The optional base URI.</summary>
    private readonly Uri _baseUri;

    /// <summary>The composite font family maps, or the empty read-only named-family collection.</summary>
    private readonly FontFamilyMapCollection _familyMaps;

    /// <summary>The mutable names of an anonymous family.</summary>
    private readonly LanguageSpecificStringDictionary _familyNames;

    /// <summary>The mutable typefaces of an anonymous family.</summary>
    private FamilyTypefaceCollection _familyTypefaces;

    /// <summary>The resolved names of a supported physical family.</summary>
    private Dictionary<XmlLanguage, string> _physicalNames;

    /// <summary>The anonymous family's explicitly specified baseline.</summary>
    private double _baseline;

    /// <summary>The anonymous family's explicitly specified line spacing.</summary>
    private double _lineSpacing;

    /// <summary>Whether the baseline was assigned rather than obtained from fallback.</summary>
    private bool _hasExplicitBaseline;

    /// <summary>Whether the line spacing was assigned rather than obtained from fallback.</summary>
    private bool _hasExplicitLineSpacing;

    /// <summary>The first resolved family used for composite metric fallback.</summary>
    private FontFamily _firstCompositeFamily;

    /// <summary>The first family of a named family that exists among the installed fonts, resolved on first use.</summary>
    private SystemFontMatch _systemMatch;

    /// <summary>Whether the first installed family is the family WPF substitutes because no listed family exists.</summary>
    private bool _systemMatchIsNullFont;

    /// <summary>Whether the named family is served by the installed fonts: 0 not decided, 1 strict single explicit font, 2 installed fonts.</summary>
    private int _systemState;

    /// <summary>Initializes a new instance of the <see cref="FontFamily"/> class as an anonymous font family.</summary>
    public FontFamily()
    {
        _familyMaps = new(new object());
        _familyNames = new(new Dictionary<XmlLanguage, string>());
    }

    /// <summary>Initializes a new instance of the <see cref = "FontFamily"/> class.</summary>
    /// <param name = "familyName">The familyName value.</param>
    public FontFamily(string familyName)
        : this(null, familyName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFamily"/> class with a base URI.</summary>
    /// <param name="baseUri">The optional base URI for relative font references.</param>
    /// <param name="familyName">The family source name.</param>
    public FontFamily(Uri baseUri, string familyName)
    {
        ArgumentNullException.ThrowIfNull(familyName);
        if (baseUri?.IsAbsoluteUri == false)
        {
            throw new ArgumentException("URI must be absolute.", nameof(baseUri));
        }

        _baseUri = baseUri;
        _source = familyName;
    }

    /// <summary>Gets the base URI used to resolve relative font references.</summary>
    public Uri BaseUri => _baseUri;

    /// <summary>Gets or sets the baseline distance relative to the em size.</summary>
    [SuppressMessage("Style", "SST2200", Justification = "WPF stores the composite baseline for fallback-aware resolution.")]
    [SuppressMessage("Style", "SST1147", Justification = "The expression keeps physical and anonymous fallback cases explicit.")]
    [SuppressMessage("Style", "SST2015", Justification = "WPF caches the first resolved composite baseline on access.")]
    public double Baseline
    {
        get => Source is not null
            ? GetNamedMetrics().Baseline
            : GetAnonymousBaseline();
        set
        {
            VerifyAnonymousFamily();
            _baseline = ValidateMetric(value, allowZero: true, nameof(Baseline));
            _hasExplicitBaseline = _baseline != 0;
        }
    }

    /// <summary>Gets or sets the recommended line spacing relative to the em size.</summary>
    [SuppressMessage("Style", "SST2200", Justification = "WPF stores composite line spacing for fallback-aware resolution.")]
    [SuppressMessage("Style", "SST1147", Justification = "The expression keeps physical and anonymous fallback cases explicit.")]
    [SuppressMessage("Style", "SST2015", Justification = "WPF caches the first resolved composite line spacing on access.")]
    public double LineSpacing
    {
        get => Source is not null
            ? GetNamedMetrics().LineSpacing
            : GetAnonymousLineSpacing();
        set
        {
            VerifyAnonymousFamily();
            _lineSpacing = ValidateMetric(value, allowZero: false, nameof(LineSpacing));
            _hasExplicitLineSpacing = true;
        }
    }

    /// <summary>Gets the font family maps of an anonymous family, of the composite font a named family resolves to, or an empty read-only collection.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    public FontFamilyMapCollection FamilyMaps => _familyMaps ?? GetNamedFamilyMaps();

    /// <summary>Gets the family names indexed by language.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    [SuppressMessage("Style", "SST1443", Justification = "The accessor keeps WPF's anonymous and physical-family paths together.")]
    public LanguageSpecificStringDictionary FamilyNames
    {
        get
        {
            if (_familyNames is not null)
            {
                return _familyNames;
            }

            _physicalNames ??= UsesSystemFonts ? GetSystemNames() : GetLocationNames();
            return new(_physicalNames);
        }
    }

    /// <summary>Gets the family typeface definitions.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    [SuppressMessage("Style", "SST2015", Justification = "WPF lazily materializes anonymous family typeface definitions.")]
    public FamilyTypefaceCollection FamilyTypefaces => Source is null
        ? (_familyTypefaces ??= new())
        : new FamilyTypefaceCollection(GetTypefaces());

    /// <summary>Gets the family source name.</summary>
    public string Source => _source;

    /// <summary>Gets a value indicating whether the named family is served by the installed fonts rather than by the strict reader of one explicit font file.</summary>
    internal bool UsesSystemFonts => _source is not null && ResolveUsesSystemFonts();

    /// <summary>Gets the typefaces in the font family.</summary>
    /// <returns>The family typefaces.</returns>
#pragma warning disable CS3021 // Preserve WPF's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public ICollection<Typeface> GetTypefaces() => Source is null
        ? new CompositeTypefaceCollection(new FontFamily(), FamilyTypefaces)
        : GetNamedTypefaces();
#pragma warning restore CS3021

    /// <inheritdoc/>
    /// <param name="o">The object to compare.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this public parameter o.")]
    [SuppressMessage("Naming", "SST1318", Justification = "WPF names this public parameter o.")]
    public override bool Equals(object o) => Source is null
        ? ReferenceEquals(this, o)
        : o is FontFamily family && FontFamilyIdentity.Equals(Source, BaseUri, family.Source ?? string.Empty, family.BaseUri);

    /// <inheritdoc/>
    [SuppressMessage("Correctness", "SST2481", Justification = "WPF hashes anonymous families by object identity, including its asymmetric comparison with empty named families.")]
    public override int GetHashCode() => Source is null ? base.GetHashCode() : FontFamilyIdentity.GetHashCode(Source, BaseUri);

    /// <inheritdoc/>
    public override string ToString() => Source ?? string.Empty;

    /// <summary>Reads explicitly assigned composite metrics without resolving or caching fallback fonts.</summary>
    /// <param name="baseline">The assigned baseline ratio.</param>
    /// <param name="lineSpacing">The assigned line spacing ratio.</param>
    /// <returns>Whether both metrics belong to an anonymous family and were explicitly assigned.</returns>
    internal bool TryGetExplicitCompositeMetrics(out double baseline, out double lineSpacing)
    {
        baseline = _baseline;
        lineSpacing = _lineSpacing;
        return _source is null && _hasExplicitBaseline && _hasExplicitLineSpacing;
    }

    /// <summary>Gets the first mapped family when WPF's simple-composite fast path applies.</summary>
    /// <param name="family">The mapped family when the fast path applies.</param>
    /// <returns>Whether the composite is a simple, unmaterialized map.</returns>
    internal bool TryGetSimpleMappedFamily(out FontFamily family)
    {
        if (Source is null && _familyTypefaces is null && _familyMaps.Count == 1 && _familyMaps[0].IsSimpleFamilyMap)
        {
            family = GetFirstCompositeFamily();
            return true;
        }

        family = null;
        return false;
    }

    /// <summary>Finds the WPF best match among materialized composite typeface definitions.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <returns>The matching definition, or null when none is present.</returns>
    internal FamilyTypeface FindCompositeTypeface(FontStyle style, FontWeight weight, FontStretch stretch) =>
        CompositeFontStyleMatcher.Find(_familyTypefaces, style, weight, stretch);

    /// <summary>Finds the family map of an anonymous family that applies to a character in a language.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null.</param>
    /// <returns>The first applicable map that contains the character, or null.</returns>
    internal FontFamilyMap FindFamilyMap(int codePoint, string languageTag) => FamilyMapLookup.Find(_familyMaps, codePoint, languageTag);

    /// <summary>Resolves the first explicit composite-family map used by metric fallback.</summary>
    /// <returns>The cached first mapped family.</returns>
    private FontFamily GetFirstCompositeFamily()
    {
        if (_firstCompositeFamily is not null)
        {
            return _firstCompositeFamily;
        }

        // WPF describes a composite font without a family map by the null font, Arial.
        _firstCompositeFamily = new(_familyMaps.Count == 0 ? NullFontFamilyName : _familyMaps[0].Target);
        return _firstCompositeFamily;
    }

    /// <summary>Gets the baseline of an anonymous family: the assigned value, or the value of the first mapped family.</summary>
    /// <returns>The baseline in em units.</returns>
    private double GetAnonymousBaseline()
    {
        return _baseline != 0 ? _baseline : (_baseline = GetFirstCompositeFamily().Baseline);
    }

    /// <summary>Gets the line spacing of an anonymous family: the assigned value, or the value of the first mapped family.</summary>
    /// <returns>The line spacing in em units.</returns>
    private double GetAnonymousLineSpacing()
    {
        return _lineSpacing != 0 ? _lineSpacing : (_lineSpacing = GetFirstCompositeFamily().LineSpacing);
    }

    /// <summary>Checks that a family can be edited.</summary>
    [SuppressMessage("Style", "RCS1208", Justification = "The check matches WPF's named-family mutation guard.")]
    private void VerifyAnonymousFamily()
    {
        if (Source is not null)
        {
            throw new NotSupportedException("A named FontFamily object cannot be modified.");
        }
    }

    /// <summary>Validates and clamps a composite-font metric.</summary>
    /// <param name="value">The requested em multiplier.</param>
    /// <param name="allowZero">Whether zero is allowed.</param>
    /// <param name="propertyName">The property name used in a diagnostic.</param>
    /// <returns>The validated multiplier.</returns>
    [SuppressMessage("Ordering", "SST1204", Justification = "The metric validator is kept with its related mutation guard.")]
    private static double ValidateMetric(double value, bool allowZero, string propertyName)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(FamilyTypefaceResources.Format(FamilyTypefaceResources.PropertyValueCannotBeNaN, propertyName));
        }

        if (value > MaximumEmMultiplier)
        {
            return MaximumEmMultiplier;
        }

        if (value < 0 || (!allowZero && value == 0))
        {
            var format = allowZero ? CharacterMetricsResources.PropertyCannotBeNegative : FamilyTypefaceResources.PropertyMustBeGreaterThanZero;
            throw new ArgumentException(FamilyTypefaceResources.Format(format, propertyName));
        }

        return value;
    }

    /// <summary>Decides, once, whether the named family is served by the installed fonts.</summary>
    /// <returns>Whether the installed fonts serve the family.</returns>
    private bool ResolveUsesSystemFonts()
    {
        var state = Volatile.Read(ref _systemState);
        if (state == NotDecided)
        {
            var strict = FontFamilyIdentity.TryGetSingleLocation(_source, _baseUri, out var location, out var familyName)
                && SystemFontResolver.IsSingleFontLocation(location!)
                && Fonts.SingleFontHasFamily(location!, familyName!);
            state = strict ? StrictSingleFont : InstalledFonts;
            Volatile.Write(ref _systemState, state);
        }

        return state == InstalledFonts;
    }

    /// <summary>Gets the baseline and line spacing of a named family from its installed fonts or from its one explicit font file.</summary>
    /// <returns>The metrics in em units.</returns>
    private (double Baseline, double LineSpacing) GetNamedMetrics() =>
        UsesSystemFonts ? GetSystemMetrics() : Fonts.ResolvePhysicalFamilyFace(Source, BaseUri).ReadSingleFaceFamilyMetrics();

    /// <summary>Gets the typefaces of a named family from its installed fonts or from its one explicit font file.</summary>
    /// <returns>The typefaces.</returns>
    private ICollection<Typeface> GetNamedTypefaces() => UsesSystemFonts ? GetSystemTypefaces() : Fonts.ResolvePhysicalTypefaces(this);

    /// <summary>Gets the first family of the source that exists among the installed fonts, or the family WPF substitutes.</summary>
    /// <returns>The match, which is never empty.</returns>
    private SystemFontMatch GetSystemMatch()
    {
        if (_systemMatch.IsFound)
        {
            return _systemMatch;
        }

        var style = FontStyles.Normal;
        var weight = FontWeights.Normal;
        var stretch = FontStretches.Normal;
        var match = SystemFontResolver.ResolveFirst(_source, _baseUri, ref style, ref weight, ref stretch);
        _systemMatchIsNullFont = !match.IsFound;
        _systemMatch = match.IsFound ? match : SystemFontResolver.ResolveNullFont();
        return _systemMatch;
    }

    /// <summary>Gets the maps of the composite font a named family resolves to.</summary>
    /// <returns>The maps of the composite font, shared by every family that resolves to it as in WPF, or the empty read-only collection.</returns>
    private FontFamilyMapCollection GetNamedFamilyMaps() =>
        UsesSystemFonts && GetSystemMatch() is { Composite: { } composite } && !_systemMatchIsNullFont ? composite.Maps : EmptyFamilyMaps;

    /// <summary>Gets the baseline and line spacing of the first installed family.</summary>
    /// <returns>The metrics in em units.</returns>
    private (double Baseline, double LineSpacing) GetSystemMetrics()
    {
        var match = GetSystemMatch();
        return match.Physical is { } physical ? physical.GetMetrics() : (match.Composite!.Baseline, match.Composite.LineSpacing);
    }

    /// <summary>Gets the localized names of the first installed family.</summary>
    /// <returns>The names keyed by language.</returns>
    private Dictionary<XmlLanguage, string> GetSystemNames()
    {
        var match = GetSystemMatch();
        return match.Physical is { } physical
            ? physical.GetLocalizedNames()
            : new(match.Composite!.Names);
    }

    /// <summary>Gets the typefaces of the first installed family.</summary>
    /// <returns>The read-only typeface list.</returns>
    private ReadOnlyCollection<Typeface> GetSystemTypefaces()
    {
        var match = GetSystemMatch();
        var family = new FontFamily(_baseUri, _source);
        if (match.Physical is { } physical)
        {
            return Array.AsReadOnly(SystemFontCatalog.CreateTypefaces(physical, family));
        }

        var definitions = match.Composite!.Typefaces;
        var result = new Typeface[definitions.Count];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = new(family, definitions[i].Style, definitions[i].Weight, definitions[i].Stretch);
        }

        return Array.AsReadOnly(result);
    }

    /// <summary>Reads the localized names of the strict single explicit font file.</summary>
    /// <returns>The names keyed by language.</returns>
    private Dictionary<XmlLanguage, string> GetLocationNames()
    {
        var localized = new Dictionary<XmlLanguage, string>();
        foreach (var entry in Fonts.ResolvePhysicalFamilyNames(Source, BaseUri))
        {
            _ = localized.TryAdd(XmlLanguage.GetLanguage(entry.Key.Name), entry.Value);
        }

        return localized;
    }
}
