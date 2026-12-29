// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Value semantics adapted from dotnet/wpf v10.0.13 under the .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using MS.Internal.FontFace;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Identifies a font family and face.</summary>
public class Typeface
{
    /// <summary>The multiplier used by the WPF font-cache hash.</summary>
    private const int HashMultiplier = 101;

    /// <summary>The scrambling multiplier used by the WPF font-cache hash.</summary>
    private const int HashScrambler = 314_159_269;

    /// <summary>The unsigned modulus used by the WPF font-cache hash.</summary>
    private const uint HashPrime = 1_000_000_007;

    /// <summary>The default composite underline position in em units.</summary>
    private const double DefaultUnderlinePosition = -0.15625;

    /// <summary>The default composite underline and strike thickness in em units.</summary>
    private const double DefaultDecorationThickness = 0.078125;

    /// <summary>The default composite strikethrough position in em units.</summary>
    private const double DefaultStrikethroughPosition = 0.3125;

    /// <summary>The default composite x-height in em units.</summary>
    private const double DefaultXHeight = 0.671875;

    /// <summary>The default fallback family used by the four-argument constructor.</summary>
    private static readonly FontFamily GlobalUiFamily = new("#GLOBAL USER INTERFACE");

    /// <summary>The optional fallback family participating in value equality.</summary>
    private readonly FontFamily _fallbackFontFamily;

    /// <summary>The lazily resolved physical face, when supported.</summary>
    private GlyphTypeface _physicalFace;

    /// <summary>Whether resolution selected composite metrics rather than a physical face.</summary>
    private bool _resolvedComposite;

    /// <summary>The selected composite typeface definition, or null for default metrics.</summary>
    private FamilyTypeface _compositeFace;

    /// <summary>The installed face the typeface resolved to, when it resolved among the installed fonts.</summary>
    private SystemFontFace _systemFace;

    /// <summary>The composite font of a font file the typeface resolved to, or null.</summary>
    private SystemCompositeFont _fileComposite;

    /// <summary>Initializes a new instance of the <see cref = "Typeface"/> class.</summary>
    /// <param name = "typefaceName">The typefaceName value.</param>
    public Typeface(string typefaceName)
        : this(new FontFamily(typefaceName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Typeface"/> class.</summary>
    /// <param name = "fontFamily">The fontFamily value.</param>
    /// <param name = "style">The style value.</param>
    /// <param name = "weight">The weight value.</param>
    /// <param name = "stretch">The stretch value.</param>
    public Typeface(FontFamily fontFamily, FontStyle style, FontWeight weight, FontStretch stretch)
        : this(fontFamily, style, weight, stretch, GlobalUiFamily)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Typeface"/> class.</summary>
    /// <param name="fontFamily">The requested family.</param>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="stretch">The requested stretch.</param>
    /// <param name="fallbackFontFamily">The fallback family, or null to omit an explicit fallback.</param>
    public Typeface(FontFamily fontFamily, FontStyle style, FontWeight weight, FontStretch stretch, FontFamily fallbackFontFamily)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);
        FontFamily = fontFamily;
        Style = style;
        Weight = weight;
        Stretch = stretch;
        _fallbackFontFamily = fallbackFontFamily;
    }

    /// <summary>Gets the family.</summary>
    public FontFamily FontFamily { get; }

    /// <summary>Gets the style.</summary>
    public FontStyle Style { get; }

    /// <summary>Gets the weight.</summary>
    public FontWeight Weight { get; }

    /// <summary>Gets the stretch.</summary>
    public FontStretch Stretch { get; }

    /// <summary>Gets whether bold is algorithmically simulated.</summary>
    public bool IsBoldSimulated => TryGetGlyphTypeface(out var face) && (face.StyleSimulations & StyleSimulations.BoldSimulation) != 0;

    /// <summary>Gets whether oblique is algorithmically simulated.</summary>
    public bool IsObliqueSimulated => TryGetGlyphTypeface(out var face) && (face.StyleSimulations & StyleSimulations.ItalicSimulation) != 0;

    /// <summary>Gets the capital-letter height relative to em size.</summary>
    public double CapsHeight => TryGetGlyphTypeface(out var face) ? face.CapsHeight : _compositeFace?.CapsHeight ?? 1;

    /// <summary>Gets the x-height relative to em size.</summary>
    public double XHeight => TryGetGlyphTypeface(out var face) ? face.XHeight : _compositeFace?.XHeight ?? DefaultXHeight;

    /// <summary>Gets the underline position relative to the baseline.</summary>
    public double UnderlinePosition => TryGetGlyphTypeface(out var face) ? face.UnderlinePosition : _compositeFace?.UnderlinePosition ?? DefaultUnderlinePosition;

    /// <summary>Gets the underline thickness relative to em size.</summary>
    public double UnderlineThickness => TryGetGlyphTypeface(out var face) ? face.UnderlineThickness : _compositeFace?.UnderlineThickness ?? DefaultDecorationThickness;

    /// <summary>Gets the strikethrough position relative to the baseline.</summary>
    public double StrikethroughPosition => TryGetGlyphTypeface(out var face) ? face.StrikethroughPosition : _compositeFace?.StrikethroughPosition ?? DefaultStrikethroughPosition;

    /// <summary>Gets the strikethrough thickness relative to em size.</summary>
    public double StrikethroughThickness => TryGetGlyphTypeface(out var face) ? face.StrikethroughThickness : _compositeFace?.StrikethroughThickness ?? DefaultDecorationThickness;

    /// <summary>Gets the localized face names.</summary>
    public LanguageSpecificStringDictionary FaceNames
    {
        get
        {
            if (!TryGetGlyphTypeface(out var face))
            {
                var compositeNames = _compositeFace?.AdjustedFaceNames
                    ?? FontDifferentiator.ConstructFaceNamesByStyleWeightStretch(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
                return new(compositeNames);
            }

            return new(_systemFace is not null ? GetSystemFaceNames(_systemFace) : GetPhysicalFaceNames(face));
        }
    }

    /// <summary>Attempts to obtain the physical glyph typeface.</summary>
    /// <param name="glyphTypeface">The resolved glyph typeface, or null for composite metrics.</param>
    /// <returns>Whether a physical glyph typeface was resolved.</returns>
    public bool TryGetGlyphTypeface(out GlyphTypeface glyphTypeface)
    {
        if (_physicalFace is not null)
        {
            glyphTypeface = _physicalFace;
            return true;
        }

        if (_resolvedComposite)
        {
            glyphTypeface = null;
            return false;
        }

        var sourceFamily = FontFamily;
        if (sourceFamily.Source is null && !sourceFamily.TryGetSimpleMappedFamily(out sourceFamily))
        {
            _compositeFace = FontFamily.FindCompositeTypeface(Style, Weight, Stretch);
            _resolvedComposite = true;
            glyphTypeface = null;
            return false;
        }

        if (sourceFamily.UsesSystemFonts)
        {
            return TryResolveSystemFace(sourceFamily, out glyphTypeface);
        }

        var face = Fonts.ResolvePhysicalFamilyFace(sourceFamily.Source, sourceFamily.BaseUri);

        // The only face of the location is the nearest one; it is simulated bold or oblique by the rule of installed faces.
        var simulations = SystemFontMatcher.GetSimulations(Style, Weight, face.Weight, face.Style);
        if (simulations != StyleSimulations.None)
        {
            face = new(face.FontUri, simulations);
        }

        _physicalFace = face;
        glyphTypeface = face;
        return true;
    }

    /// <inheritdoc/>
    /// <param name="o">The object to compare with this typeface.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this public parameter o.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF names this public parameter o.")]
    public override bool Equals(object o) => o is Typeface other
        && Style == other.Style && Weight == other.Weight && Stretch == other.Stretch
        && FontFamily.Equals(other.FontFamily)
        && (_fallbackFontFamily is null || other._fallbackFontFamily is null
            ? ReferenceEquals(_fallbackFontFamily, other._fallbackFontFamily)
            : _fallbackFontFamily.Equals(other._fallbackFontFamily));

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = FontFamily.GetHashCode();
            if (_fallbackFontFamily is not null)
            {
                hash = (hash * HashMultiplier) + _fallbackFontFamily.GetHashCode();
            }

            hash = (hash * HashMultiplier) + Style.GetHashCode();
            hash = (hash * HashMultiplier) + Weight.GetHashCode();
            hash = (hash * HashMultiplier) + Stretch.GetHashCode();
            return (int)((uint)(HashScrambler * hash) % HashPrime);
        }
    }

    /// <summary>Checks the fallback used by faces returned from font collections.</summary>
    /// <returns>Whether the fallback equals the default composite family.</returns>
    internal bool HasDefaultFallback() => GlobalUiFamily.Equals(_fallbackFontFamily);

    /// <summary>Gets the family maps that choose the face of a character this typeface lacks: those of an anonymous composite family or of a composite font file.</summary>
    /// <param name="maps">The family maps in lookup order.</param>
    /// <param name="cacheKey">The object that identifies an unchanging list of maps, or null when the maps can change.</param>
    /// <returns>Whether the typeface has family maps of its own; the system composite font decides otherwise.</returns>
    internal bool TryGetFallbackMaps(out IList<FontFamilyMap> maps, out object cacheKey)
    {
        maps = null;
        cacheKey = null;
        if (FontFamily.Source is null)
        {
            maps = FontFamily.FamilyMaps;
            return maps.Count != 0;
        }

        try
        {
            _ = TryGetGlyphTypeface(out _);
        }
        catch (NotSupportedException)
        {
            return false;
        }

        if (_fileComposite is null)
        {
            return false;
        }

        maps = _fileComposite.Maps;
        cacheKey = _fileComposite;
        return true;
    }

    /// <summary>Gets the face names of a physical face keyed by language.</summary>
    /// <param name="face">The physical face.</param>
    /// <returns>The face names.</returns>
    private static Dictionary<XmlLanguage, string> GetPhysicalFaceNames(GlyphTypeface face)
    {
        var names = face.FaceNames ?? throw new NotSupportedException("Face names are unavailable for this font.");
        var localized = new Dictionary<XmlLanguage, string>();
        foreach (var entry in names)
        {
            localized[XmlLanguage.GetLanguage(entry.Key.IetfLanguageTag)] = entry.Value;
        }

        return localized;
    }

    /// <summary>Gets the face names of an installed face keyed by language.</summary>
    /// <param name="face">The installed face.</param>
    /// <returns>The face names.</returns>
    private static Dictionary<XmlLanguage, string> GetSystemFaceNames(SystemFontFace face)
    {
        var names = face.FaceNames.Length == 0 ? face.FamilyNames : face.FaceNames;
        var localized = new Dictionary<XmlLanguage, string>(names.Length);
        foreach (var (locale, text) in names)
        {
            localized[XmlLanguage.GetLanguage(locale)] = text;
        }

        return localized;
    }

    /// <summary>Resolves the typeface among the installed fonts: the first family that exists, then the fallback family, then the null font, and the nearest face of that family.</summary>
    /// <param name="sourceFamily">The family of the typeface.</param>
    /// <param name="glyphTypeface">The glyph typeface, when the family is physical.</param>
    /// <returns>Whether a physical glyph typeface was resolved; false when the typeface resolved to a composite font.</returns>
    private bool TryResolveSystemFace(FontFamily sourceFamily, out GlyphTypeface glyphTypeface)
    {
        var style = Style;
        var weight = Weight;
        var stretch = Stretch;
        var match = SystemFontResolver.ResolveFirst(sourceFamily.Source, sourceFamily.BaseUri, ref style, ref weight, ref stretch);
        if (!match.IsFound && _fallbackFontFamily?.Source is { } fallbackSource)
        {
            match = SystemFontResolver.ResolveFirst(fallbackSource, _fallbackFontFamily.BaseUri, ref style, ref weight, ref stretch);
        }

        if (!match.IsFound)
        {
            match = SystemFontResolver.ResolveNullFont();
        }

        if (match.Physical is { } physical && physical.TryOpenNearestFace(style, weight, stretch, out var face, out var opened))
        {
            _systemFace = face;
            _physicalFace = opened;
            glyphTypeface = opened;
            return true;
        }

        _fileComposite = match.Composite is { IsFromFile: true } fileComposite ? fileComposite : null;
        _compositeFace = (match.Composite ?? SystemCompositeFont.All[0]).FindTypeface(style, weight, stretch);
        _resolvedComposite = true;
        glyphTypeface = null;
        return false;
    }
}
