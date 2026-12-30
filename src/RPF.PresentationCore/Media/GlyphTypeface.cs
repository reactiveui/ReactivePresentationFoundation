// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;

namespace System.Windows.Media;

/// <summary>Represents a physical font face and its glyph metrics.</summary>
/// <remarks>
/// The implementation reads standalone SFNT fonts and collection faces with TrueType, CFF1 or CFF2 outlines. The character map is read in the
/// formats 4, 6, 10, 12 and 13 (and 0 for Macintosh Roman records), with Windows symbol maps and verified mixed Unicode directories;
/// a font without a usable map has an empty one. Tables of a collection face need not start on four-byte boundaries.
/// The names are read from Windows, Unicode platform and Macintosh English records. Composite glyphs have no profile restriction.
/// CFF1 and CFF2 faces support any FontMatrix (the Top DICT and Font DICT matrices are concatenated), CID-keyed fonts with several Font DICTs,
/// the Type 2 operators and, for CFF2, the default instance. Faces with more than 13107 units per em and an expanding matrix use table
/// metrics and empty outlines, as the native scaler does.
/// Italic simulation shears outlines. Bold simulation widens each advance by 1/50 em (the one value observed from DirectWrite), reports the
/// bold weight and emboldens the outline by an algorithm that is RPF's own; the side bearings are those of the regular face.
/// A named instance of a variable font keeps the unrounded outline of its variations and reports its design metrics in integer design units, as DirectWrite
/// does (see docs/graphics/text-and-fonts.md); additional font sources remain incomplete.
/// </remarks>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes GlyphTypeface as a nonsealed class.")]
public class GlyphTypeface : ISupportInitialize
{
    /// <summary>The divisor of the units per em that gives the extra advance of a bold-simulated glyph: 1/50 em.</summary>
    private const int BoldAdvanceDivisor = 50;

    /// <summary>The state while initialization properties may be set.</summary>
    private const int Initializing = 1;

    /// <summary>The state after successful initialization.</summary>
    private const int Initialized = 2;

    /// <summary>The legacy family name identifier.</summary>
    private const ushort Win32FamilyNameId = 1;

    /// <summary>The legacy face name identifier.</summary>
    private const ushort Win32FaceNameId = 2;

    /// <summary>The preferred family name identifier.</summary>
    private const ushort PreferredFamilyNameId = 16;

    /// <summary>The preferred face name identifier.</summary>
    private const ushort PreferredFaceNameId = 17;

    /// <summary>The copyright name identifier.</summary>
    private const ushort CopyrightNameId = 0;

    /// <summary>The trademark name identifier.</summary>
    private const ushort TrademarkNameId = 7;

    /// <summary>The manufacturer name identifier.</summary>
    private const ushort ManufacturerNameId = 8;

    /// <summary>The designer name identifier.</summary>
    private const ushort DesignerNameId = 9;

    /// <summary>The description name identifier.</summary>
    private const ushort DescriptionNameId = 10;

    /// <summary>The vendor URL name identifier.</summary>
    private const ushort VendorUrlNameId = 11;

    /// <summary>The designer URL name identifier.</summary>
    private const ushort DesignerUrlNameId = 12;

    /// <summary>The license description name identifier.</summary>
    private const ushort LicenseDescriptionNameId = 13;

    /// <summary>The sample text name identifier.</summary>
    private const ushort SampleTextNameId = 19;

    /// <summary>The initialization state.</summary>
    private int _state;

    /// <summary>The original font URI, including any face fragment.</summary>
    private Uri? _fontUri;

    /// <summary>The requested style simulation.</summary>
    private StyleSimulations _styleSimulations;

    /// <summary>The validated font snapshot.</summary>
    private OpenTypeFontData? _font;

    /// <summary>The original font source used to reopen the stream.</summary>
    private OpenTypeFontSource? _source;

    /// <summary>The first successfully published embedding rights for a package face.</summary>
    private Lazy<FontEmbeddingRight>? _packageEmbeddingRights;

    /// <summary>The cached nominal character map.</summary>
    private IDictionary<int, ushort>? _characterMap;

    /// <summary>The accessor behind <see cref="AdvanceWidths"/>, created on first use.</summary>
    private Func<ushort, double>? _advanceWidthAccessor;

    /// <summary>The accessor behind <see cref="LeftSideBearings"/>, created on first use.</summary>
    private Func<ushort, double>? _leftSideBearingAccessor;

    /// <summary>The accessor behind <see cref="RightSideBearings"/>, created on first use.</summary>
    private Func<ushort, double>? _rightSideBearingAccessor;

    /// <summary>The accessor behind <see cref="AdvanceHeights"/>, created on first use.</summary>
    private Func<ushort, double>? _advanceHeightAccessor;

    /// <summary>The accessor behind <see cref="TopSideBearings"/>, created on first use.</summary>
    private Func<ushort, double>? _topSideBearingAccessor;

    /// <summary>The accessor behind <see cref="BottomSideBearings"/>, created on first use.</summary>
    private Func<ushort, double>? _bottomSideBearingAccessor;

    /// <summary>The accessor behind <see cref="DistancesFromHorizontalBaselineToBlackBoxBottom"/>, created on first use.</summary>
    private Func<ushort, double>? _blackBoxBottomAccessor;

    /// <summary>Initializes a new instance of the <see cref="GlyphTypeface"/> class.</summary>
    public GlyphTypeface()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphTypeface"/> class from a font URI.</summary>
    /// <param name="typefaceSource">The absolute font URI.</param>
    public GlyphTypeface(Uri typefaceSource)
        : this(typefaceSource, StyleSimulations.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphTypeface"/> class from a font URI and simulation flags.</summary>
    /// <param name="typefaceSource">The absolute font URI.</param>
    /// <param name="styleSimulations">The requested simulation flags.</param>
    public GlyphTypeface(Uri typefaceSource, StyleSimulations styleSimulations) => Initialize(typefaceSource, styleSimulations);

    /// <summary>Initializes a new instance of the <see cref="GlyphTypeface"/> class for a family-selected face.</summary>
    /// <param name="simulations">The requested style simulations.</param>
    /// <param name="face">The selected family face.</param>
    internal GlyphTypeface(StyleSimulations simulations, SystemFontFace face)
    {
        InstalledTraits = face.IsInstalledFace ? face.Traits : null;
        Initialize(face.Location, simulations, fromFamily: true);
    }

    /// <summary>Gets or sets the original font URI.</summary>
    public Uri FontUri
    {
        get
        {
            CheckInitialized();
            return _fontUri!;
        }

        set
        {
            CheckInitializing();
            ArgumentNullException.ThrowIfNull(value);
            if (!value.IsAbsoluteUri)
            {
                throw new ArgumentException("URI must be absolute.", nameof(value));
            }

            _fontUri = value;
        }
    }

    /// <summary>Gets or sets the font style simulations.</summary>
    public StyleSimulations StyleSimulations
    {
        get
        {
            CheckInitialized();
            return _styleSimulations;
        }

        set
        {
            CheckInitializing();
            _styleSimulations = value;
        }
    }

    /// <summary>Gets the number of glyphs in the face.</summary>
    public int GlyphCount => Font.Metrics.GlyphCount;

    /// <summary>Gets whether the font face is classified as a symbol font.</summary>
    public bool Symbol => Font.Symbol;

    /// <summary>Gets the face's font style.</summary>
    public FontStyle Style => HasItalicSimulation ? FontStyles.Oblique : new((InstalledTraits ?? Font.FaceTraits).Style);

    /// <summary>Gets the face's font weight.</summary>
    public FontWeight Weight => HasBoldSimulation ? FontWeights.Bold : FontWeight.FromOpenTypeWeight((InstalledTraits ?? Font.FaceTraits).Weight);

    /// <summary>Gets the face's font stretch.</summary>
    public FontStretch Stretch => FontStretch.FromOpenTypeStretch((InstalledTraits ?? Font.FaceTraits).Stretch);

    /// <summary>Gets the version parsed from supported font naming records.</summary>
    public double Version => Font.Version;

    /// <summary>Gets the localized version strings in the font.</summary>
    public IDictionary<CultureInfo, string> VersionStrings => Font.ReadVersionStrings();

    /// <summary>Gets preferred localized family names, or legacy family names when preferred names are absent.</summary>
    public IDictionary<CultureInfo, string>? FamilyNames => Font.ReadPreferredNames(PreferredFamilyNameId, Win32FamilyNameId);

    /// <summary>Gets preferred localized face names, or legacy face names when preferred names are absent.</summary>
    public IDictionary<CultureInfo, string>? FaceNames => Font.ReadPreferredNames(PreferredFaceNameId, Win32FaceNameId);

    /// <summary>Gets localized Win32 family names.</summary>
    public IDictionary<CultureInfo, string> Win32FamilyNames => Font.ReadLocalizedNames(Win32FamilyNameId);

    /// <summary>Gets localized Win32 face names.</summary>
    public IDictionary<CultureInfo, string> Win32FaceNames => Font.ReadLocalizedNames(Win32FaceNameId);

    /// <summary>Gets the font's localized copyright notices.</summary>
    public IDictionary<CultureInfo, string> Copyrights => Font.ReadLocalizedNames(CopyrightNameId);

    /// <summary>Gets the font's localized trademark notices.</summary>
    public IDictionary<CultureInfo, string> Trademarks => Font.ReadLocalizedNames(TrademarkNameId);

    /// <summary>Gets the font's localized manufacturer names.</summary>
    public IDictionary<CultureInfo, string> ManufacturerNames => Font.ReadLocalizedNames(ManufacturerNameId);

    /// <summary>Gets the typeface's localized designer names.</summary>
    public IDictionary<CultureInfo, string> DesignerNames => Font.ReadLocalizedNames(DesignerNameId);

    /// <summary>Gets the typeface's localized descriptions.</summary>
    public IDictionary<CultureInfo, string> Descriptions => Font.ReadLocalizedNames(DescriptionNameId);

    /// <summary>Gets the font vendor's localized URLs.</summary>
    public IDictionary<CultureInfo, string> VendorUrls => Font.ReadLocalizedNames(VendorUrlNameId);

    /// <summary>Gets the typeface designer's localized URLs.</summary>
    public IDictionary<CultureInfo, string> DesignerUrls => Font.ReadLocalizedNames(DesignerUrlNameId);

    /// <summary>Gets the font's localized license descriptions.</summary>
    public IDictionary<CultureInfo, string> LicenseDescriptions => Font.ReadLocalizedNames(LicenseDescriptionNameId);

    /// <summary>Gets localized sample text for the font.</summary>
    public IDictionary<CultureInfo, string> SampleTexts => Font.ReadLocalizedNames(SampleTextNameId);

    /// <summary>Gets the character cell height in em units.</summary>
    public double Height => (double)(Font.LineMetrics.Ascent + Font.LineMetrics.Descent) / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the distance from the cell top to the baseline in em units.</summary>
    public double Baseline => (double)Font.LineMetrics.Ascent / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the capital height in em units.</summary>
    public double CapsHeight => (double)Font.CapsHeight / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the x-height in em units.</summary>
    public double XHeight => (double)Font.XHeight / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the underline position relative to the baseline, in em units.</summary>
    public double UnderlinePosition => (double)Font.DecorationMetrics.UnderlinePosition / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the underline thickness in em units.</summary>
    public double UnderlineThickness => (double)Font.DecorationMetrics.UnderlineThickness / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the strikethrough position relative to the baseline, in em units.</summary>
    public double StrikethroughPosition => (double)Font.DecorationMetrics.StrikethroughPosition / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the strikethrough thickness in em units.</summary>
    public double StrikethroughThickness => (double)Font.DecorationMetrics.StrikethroughThickness / Font.Metrics.UnitsPerEm;

    /// <summary>Gets the font's embedding permissions.</summary>
    public FontEmbeddingRight EmbeddingRights
    {
        get
        {
            var font = Font;
            return _packageEmbeddingRights?.Value ?? GetEmbeddingRights(font.ReadEmbeddingFlags());
        }
    }

    /// <summary>Gets the nominal Unicode-to-glyph mapping.</summary>
    public IDictionary<int, ushort> CharacterToGlyphMap
    {
        get
        {
            CheckInitialized();
            return _characterMap!;
        }
    }

    /// <summary>Gets the normalized horizontal advance of each glyph.</summary>
    public IDictionary<ushort, double> AdvanceWidths => new GlyphMetricDictionary((ushort)GlyphCount, _advanceWidthAccessor ??= GetAdvanceWidth);

    /// <summary>Gets the normalized left side bearing of each glyph.</summary>
    public IDictionary<ushort, double> LeftSideBearings => new GlyphMetricDictionary((ushort)GlyphCount, _leftSideBearingAccessor ??= GetLeftSideBearing);

    /// <summary>Gets the normalized right side bearing of each glyph.</summary>
    public IDictionary<ushort, double> RightSideBearings => new GlyphMetricDictionary((ushort)GlyphCount, _rightSideBearingAccessor ??= GetRightSideBearing);

    /// <summary>Gets the normalized vertical advance of each glyph.</summary>
    public IDictionary<ushort, double> AdvanceHeights => new GlyphMetricDictionary((ushort)GlyphCount, _advanceHeightAccessor ??= GetAdvanceHeight);

    /// <summary>Gets the normalized top side bearing of each glyph.</summary>
    public IDictionary<ushort, double> TopSideBearings => new GlyphMetricDictionary((ushort)GlyphCount, _topSideBearingAccessor ??= GetTopSideBearing);

    /// <summary>Gets the normalized bottom side bearing of each glyph.</summary>
    public IDictionary<ushort, double> BottomSideBearings => new GlyphMetricDictionary((ushort)GlyphCount, _bottomSideBearingAccessor ??= GetBottomSideBearing);

    /// <summary>Gets each glyph's distance from the horizontal baseline to its black box bottom, in em units.</summary>
    public IDictionary<ushort, double> DistancesFromHorizontalBaselineToBlackBoxBottom =>
        new GlyphMetricDictionary((ushort)GlyphCount, _blackBoxBottomAccessor ??= GetDistanceFromHorizontalBaselineToBlackBoxBottom);

    /// <summary>Gets the layout features of the face that keep the simple text line from showing it with nominal glyphs.</summary>
    internal TypographyAvailabilities TypographyAvailabilities => Font.Typography;

    /// <summary>Gets the parsed data of the face, which the typefaces of one face share.</summary>
    internal OpenTypeFontData FontData => Font;

    /// <summary>Gets the system classification when the installed font overrides the file metadata.</summary>
    internal OpenTypeFontFaceTraits? InstalledTraits { get; }

    /// <summary>Gets the initialized font snapshot.</summary>
    private OpenTypeFontData Font
    {
        get
        {
            CheckInitialized();
            return _font!;
        }
    }

    /// <summary>Gets a value indicating whether the face uses the synthetic bold weight.</summary>
    private bool HasBoldSimulation => (StyleSimulations & StyleSimulations.BoldSimulation) != 0;

    /// <summary>Gets a value indicating whether the face uses the synthetic oblique style.</summary>
    private bool HasItalicSimulation => (StyleSimulations & StyleSimulations.ItalicSimulation) != 0;

    /// <summary>Opens a stream over the font data.</summary>
    /// <returns>An independent font stream positioned at its beginning.</returns>
    /// <remarks>Cached package font streams are writable and share their contents with other streams for that source.</remarks>
    public Stream GetFontStream()
    {
        CheckInitialized();
        return _source!.OpenRead();
    }

    /// <summary>Creates a font file containing only the specified glyphs and the glyphs they compose.</summary>
    /// <param name="glyphs">The glyph indices to keep.</param>
    /// <returns>The binary image of the subset font.</returns>
    /// <exception cref="InvalidOperationException">The glyph typeface is uninitialized.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="glyphs"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="glyphs"/> is empty or has more than 65535 elements.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A glyph index is not in the face.</exception>
    /// <exception cref="InvalidDataException">The font tables are malformed.</exception>
    /// <remarks>
    /// Glyph indices are preserved and trailing unused glyphs are removed. The subset keeps the tables needed to render
    /// the retained outlines, so character maps are omitted. A TrueType face keeps its glyph data; a face with CFF or CFF2
    /// outlines becomes a new CID-keyed CFF font whose charstrings are written from the outlines of the retained glyphs.
    /// The result is a valid font, not a byte-identical copy of what WPF writes.
    /// </remarks>
#pragma warning disable CS3021 // Preserve WPF's CLSCompliant(false) metadata on this public method.
    [CLSCompliant(false)]
    public byte[] ComputeSubset(ICollection<ushort> glyphs)
    {
        var font = Font;
        ArgumentNullException.ThrowIfNull(glyphs);
        if (glyphs.Count == 0)
        {
            throw new ArgumentException("The collection must contain at least one element.", nameof(glyphs));
        }

        if (glyphs.Count > ushort.MaxValue)
        {
            throw new ArgumentException("The collection must contain no more than 65535 elements.", nameof(glyphs));
        }

        return font.ComputeSubset(glyphs);
    }
#pragma warning restore CS3021

    /// <summary>Gets the unhinted outline of a glyph at the specified rendering size.</summary>
    /// <param name="glyphIndex">The glyph index. An index outside the face maps to glyph zero.</param>
    /// <param name="renderingEmSize">The rendering size of one em in device-independent units.</param>
    /// <param name="hintingEmSize">The hinting size of one em. This value is ignored.</param>
    /// <returns>A fresh, mutable path geometry, which may be empty.</returns>
    /// <exception cref="InvalidOperationException">The glyph typeface is uninitialized.</exception>
    /// <exception cref="ArgumentException">The rendering size is zero, negative, NaN or rounds to zero in single precision.</exception>
    /// <exception cref="InvalidDataException">The outline data is malformed or exceeds a resource limit.</exception>
    /// <remarks>
    /// RPF reads TrueType outlines with every kind of composite glyph; individual transform products are rounded to 1/64 design unit at
    /// each component edge. Decoding and expansion use bounded glyph,
    /// point, contour, instruction, segment and component budgets. CFF1 and CFF2 charstrings use
    /// independent operand, subroutine, token and segment budgets. A face with bold simulation returns the emboldened outline.
    /// Every positive single-precision size is accepted, as by WPF: an infinite size or one that overflows single precision gives
    /// infinite or NaN coordinates and a size whose scale underflows gives zero coordinates.
    /// </remarks>
#pragma warning disable CS3021 // Preserve WPF's CLSCompliant(false) metadata on this public method.
    [CLSCompliant(false)]
    public Geometry GetGlyphOutline(ushort glyphIndex, double renderingEmSize, double hintingEmSize)
        => GetRunGlyphOutline(glyphIndex, renderingEmSize, false);
#pragma warning restore CS3021

    /// <inheritdoc />
    [SuppressMessage("Naming", "CA1725:Parameter names should match base declaration", Justification = "WPF exposes this override parameter as o for named-argument compatibility.")]
    [SuppressMessage("Naming", "SST1318", Justification = "WPF exposes this override parameter as o for named-argument compatibility.")]
    public override bool Equals(object? o)
    {
        CheckInitialized();
        return o is GlyphTypeface other && StyleSimulations == other.StyleSimulations && _fontUri == other._fontUri;
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "SST1482", Justification = "WPF hashes the URI and simulation after initialization, when both properties are immutable.")]
    public override int GetHashCode()
    {
        return FontUri.GetHashCode() ^ (int)StyleSimulations;
    }

    /// <summary>Reads the baseline and line spacing of a family whose only face is this one.</summary>
    /// <returns>The family metrics in em units.</returns>
    internal (double Baseline, double LineSpacing) ReadSingleFaceFamilyMetrics() => Font.ReadSingleFaceFamilyMetrics();

    /// <summary>Reads the baseline and line spacing that describe a whole family when this is its regular face.</summary>
    /// <returns>The family metrics in em units.</returns>
    internal (double Baseline, double LineSpacing) ReadFamilyMetrics() => Font.ReadFamilyMetrics();

    /// <summary>Maps a code point to the glyph of the character map of the face.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph, or zero when the face has none.</returns>
    internal ushort MapCodePoint(int codePoint) => Font.Metrics.MapCharacter(codePoint);

    /// <summary>Maps a base character followed by a variation selector to the glyph the font lists for that sequence.</summary>
    /// <param name="baseCharacter">The Unicode code point of the base character.</param>
    /// <param name="selector">The Unicode code point of the variation selector.</param>
    /// <param name="glyph">The glyph of a non-default sequence.</param>
    /// <returns>Whether the font lists the sequence as a non-default one; a default sequence and an unlisted one show the glyph of the base character.</returns>
    internal bool TryMapVariationSequence(int baseCharacter, int selector, out ushort glyph)
    {
        glyph = Font.Metrics.MapVariationSequence(baseCharacter, selector, out var isDefault);
        return glyph != 0 && !isDefault;
    }

    /// <summary>Reads bounded raw naming records from the initialized font snapshot.</summary>
    /// <param name="maximumDecodedCharacters">The decoded-text budget.</param>
    /// <returns>The raw naming records.</returns>
    internal OpenTypeFontNames ReadRawNames(int maximumDecodedCharacters) => Font.ReadNames(maximumDecodedCharacters);

    /// <summary>Gets the scaled design metrics used to measure a glyph's ink bounds.</summary>
    /// <param name="glyphIndex">The requested glyph index.</param>
    /// <param name="renderingSize">The rendering em size.</param>
    /// <returns>The horizontal and vertical glyph metrics.</returns>
    internal (double Width, double Left, double Right, double Height, double Top, double Bottom, double Baseline) GetInkMetrics(ushort glyphIndex, double renderingSize)
    {
        var font = Font;
        var metrics = font.Metrics;
        var index = glyphIndex < metrics.GlyphCount ? glyphIndex : (ushort)0;
        var vertical = TryGetInstanceVertical(font, index, out var instance) ? instance : GetVerticalGlyphMetrics(font, index);
        var horizontal = GetHorizontalInkMetrics(font, index);
        var scale = renderingSize / metrics.UnitsPerEm;
        return (horizontal.Advance * scale, horizontal.Left * scale, horizontal.Right * scale,
            vertical.Advance * scale, vertical.Top * scale, vertical.Bottom * scale,
            -(vertical.Origin + vertical.Bottom - vertical.Advance) * scale);
    }

    /// <summary>Gets the outline prepared for upright or sideways placement.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <param name="renderingEmSize">The rendering size.</param>
    /// <param name="sideways">Whether the outline will be rotated.</param>
    /// <returns>The glyph outline.</returns>
    internal Geometry GetRunGlyphOutline(ushort glyphIndex, double renderingEmSize, bool sideways)
    {
        var font = Font;

        // WPF passes the size to DirectWrite as a float, which rejects a size that is not positive with E_INVALIDARG.
        var size = (float)renderingEmSize;
        if (!(size > 0))
        {
            throw new ArgumentException("Value does not fall within the expected range.");
        }

        var glyphId = glyphIndex < font.Metrics.GlyphCount ? glyphIndex : 0;
        var outline = PathGeometry.CreateFromGeometry(font.ReadGlyphGeometry(glyphId, size, HasItalicSimulation, sideways && !HasBoldSimulation));
        return HasBoldSimulation ? OpenTypeBoldSimulation.Apply(outline, renderingEmSize) : outline;
    }

    /// <summary>Reads one entry of <see cref="AdvanceWidths"/> without creating the dictionary view.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance in em units.</returns>
    internal double ReadAdvanceWidth(ushort glyphIndex) => GetAdvanceWidth(glyphIndex);

    /// <summary>Reads one entry of <see cref="AdvanceHeights"/> without creating the dictionary view.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance in em units.</returns>
    internal double ReadAdvanceHeight(ushort glyphIndex) => GetAdvanceHeight(glyphIndex);

    /// <inheritdoc />
    void ISupportInitialize.BeginInit()
    {
        if (_state == Initialized)
        {
            throw new InvalidOperationException("The object is already initialized and cannot be initialized again.");
        }

        if (_state == Initializing)
        {
            throw new InvalidOperationException("The object is already being initialized.");
        }

        _state = Initializing;
    }

    /// <inheritdoc />
    void ISupportInitialize.EndInit()
    {
        CheckInitializing();
        Initialize(_fontUri!, _styleSimulations);
    }

    /// <summary>Combines the font's vertical tables and glyph bounds using WPF's signed-word arithmetic.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <param name="bounds">The vertical bounds when already available.</param>
    /// <returns>The design-unit advance, vertical origin and side bearings.</returns>
    private static (int Advance, int Origin, int Top, int Bottom) GetVerticalGlyphMetrics(
        OpenTypeFontData font,
        ushort glyphIndex,
        (int Minimum, int Maximum)? bounds = null)
    {
        if (font.ReadVerticalOrigin(glyphIndex) is { } vorgOrigin)
        {
            return GetVerticalMetricsFromOrigin(font, glyphIndex, vorgOrigin, bounds);
        }

        var vertical = font.VerticalMetrics;
        if (vertical is null)
        {
            var fallback = font.VerticalFallback;
            var (minimum, maximum) = bounds ?? font.ReadGlyphYBounds(glyphIndex);
            var topBearing = unchecked((short)(fallback.Ascent - maximum));
            var bottomBearing = unchecked((short)(fallback.Descent + minimum));
            return (fallback.Ascent + fallback.Descent, fallback.Ascent, topBearing, bottomBearing);
        }

        var (minimumY, maximumY) = bounds ?? font.ReadGlyphYBounds(glyphIndex);
        var advance = vertical.GetAdvanceHeight(glyphIndex);
        var top = vertical.GetTopSideBearing(glyphIndex);
        var origin = unchecked((short)(top + maximumY));
        var bottom = unchecked((short)(advance - top - (maximumY - minimumY)));
        return (advance, origin, top, bottom);
    }

    /// <summary>Combines the vertical origin of a VORG table with the vertical advance and the glyph bounds.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <param name="origin">The y coordinate of the vertical origin from the VORG table.</param>
    /// <param name="bounds">The vertical bounds when already available.</param>
    /// <returns>The design-unit advance, vertical origin and side bearings.</returns>
    private static (int Advance, int Origin, int Top, int Bottom) GetVerticalMetricsFromOrigin(
        OpenTypeFontData font,
        ushort glyphIndex,
        int origin,
        (int Minimum, int Maximum)? bounds)
    {
        var (minimum, maximum) = bounds ?? font.ReadGlyphYBounds(glyphIndex);
        var advance = font.VerticalMetrics?.GetAdvanceHeight(glyphIndex) ?? (font.VerticalFallback.Ascent + font.VerticalFallback.Descent);
        var top = unchecked((short)(origin - maximum));
        var bottom = unchecked((short)(advance - top - (maximum - minimum)));
        return (advance, origin, top, bottom);
    }

    /// <summary>Gets one exact value of a glyph of an instance of a variable font.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <param name="field">The index of the value.</param>
    /// <param name="value">The value in design units.</param>
    /// <returns>Whether the face is an instance that has the value.</returns>
    private static bool TryGetInstanceValue(OpenTypeFontData font, ushort glyphIndex, int field, out double value)
    {
        value = font.Instance?.Get(glyphIndex, field) ?? double.NaN;
        return !double.IsNaN(value);
    }

    /// <summary>
    /// Gets the advance width of a glyph in design units: from the charstring of a CFF glyph, else the hmtx table, which holds the advance of an instance rounded
    /// to an integer.
    /// </summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <returns>The advance.</returns>
    private static double GetDesignAdvance(OpenTypeFontData font, ushort glyphIndex) =>
        font.ReadCffGlyphMetrics(glyphIndex) is { } cff ? cff.Advance : font.Metrics.GetAdvanceWidth(glyphIndex);

    /// <summary>Gets the vertical metrics of a glyph of an instance of a variable font in integer design units.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <param name="metrics">The advance height, the vertical origin and the top and bottom side bearings in design units.</param>
    /// <returns>Whether the face is an instance with vertical metrics.</returns>
    /// <remarks>
    /// DirectWrite reports design metrics as integers, so the exact advance height, top side bearing and vertical origin are rounded half away from zero,
    /// as the instance's 'vmtx' table holds them, and the bottom side bearing follows from them and the integer glyph bounds.
    /// </remarks>
    private static bool TryGetInstanceVertical(OpenTypeFontData font, ushort glyphIndex, out (int Advance, int Origin, int Top, int Bottom) metrics)
    {
        metrics = default;
        if (font.Instance is not { HasVertical: true } instance || !TryGetInstanceValue(font, glyphIndex, OpenTypeInstanceData.AdvanceHeightField, out var exactAdvance))
        {
            return false;
        }

        var (minimum, maximum) = font.ReadGlyphYBounds(glyphIndex);
        var advance = RoundDesignUnits(exactAdvance);
        int origin;
        int top;
        if (instance.HasVerticalOrigin)
        {
            origin = RoundDesignUnits(instance.Get(glyphIndex, OpenTypeInstanceData.OriginField));
            top = unchecked((short)(origin - maximum));
        }
        else
        {
            top = RoundDesignUnits(instance.Get(glyphIndex, OpenTypeInstanceData.TopBearingField));
            origin = unchecked((short)(top + maximum));
        }

        metrics = (advance, origin, top, unchecked((short)(advance - top - (maximum - minimum))));
        return true;
    }

    /// <summary>Rounds an exact design-unit value of an instance half away from zero, as the instance's metric tables hold it.</summary>
    /// <param name="value">The exact value.</param>
    /// <returns>The integer value, clamped to the values that a signed or an unsigned word can hold.</returns>
    private static int RoundDesignUnits(double value) =>
        (int)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), short.MinValue, ushort.MaxValue);

    /// <summary>Interprets OS/2 embedding permissions using WPF's precedence rules.</summary>
    /// <param name="flags">The font's embedding flags, or null when unavailable.</param>
    /// <returns>The corresponding embedding rights.</returns>
    private static FontEmbeddingRight GetEmbeddingRights(ushort? flags)
    {
        const int noSubsetting = 0x0100;
        const int bitmapsOnly = 0x0200;
        const int bitmapOffset = 2;
        if (flags is not { } value)
        {
            return FontEmbeddingRight.RestrictedLicense;
        }

        var permission = value & 0x000E;
        var basis = permission switch
        {
            >= 0x0008 => FontEmbeddingRight.Editable,
            >= 0x0004 => FontEmbeddingRight.PreviewAndPrint,
            0x0002 => FontEmbeddingRight.RestrictedLicense,
            _ => FontEmbeddingRight.Installable,
        };
        if (basis == FontEmbeddingRight.RestrictedLicense)
        {
            return basis;
        }

        return basis + ((value & noSubsetting) != 0 ? 1 : 0) + ((value & bitmapsOnly) != 0 ? bitmapOffset : 0);
    }

    /// <summary>Removes the optional face index from the source URI.</summary>
    /// <param name="fontUri">The original font URI.</param>
    /// <param name="faceIndex">The parsed face index, or zero when omitted.</param>
    /// <returns>The fragment-free font URI.</returns>
    private static Uri GetFontSourceUri(Uri fontUri, out uint faceIndex)
    {
        var fragment = fontUri.Fragment;
        faceIndex = 0;
        if (fragment.Length == 0)
        {
            return fontUri;
        }

        var indexText = fragment.AsSpan(1);
        var parsedIndex = 0;
        if (!indexText.IsEmpty && !int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out parsedIndex))
        {
            throw new ArgumentException("Font face index must be greater than or equal to zero.", nameof(fontUri));
        }

        faceIndex = (uint)parsedIndex;

        return new(fontUri.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.Fragment, UriFormat.UriEscaped), UriKind.Absolute);
    }

    /// <summary>Checks a glyph index using WPF's parameter name and error message.</summary>
    /// <param name="glyphIndex">The requested glyph index.</param>
    /// <param name="count">The face glyph count.</param>
    [SuppressMessage("Usage", "PSH1409", Justification = "WPF requires the glyph-specific error message and parameter name.")]
    private static void CheckGlyphIndex(ushort glyphIndex, int count)
    {
        if (glyphIndex < count)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(glyphIndex), $"'{glyphIndex}' glyph index is not valid for the specified font.");
    }

    /// <summary>Gets horizontal ink metrics in design units.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <returns>The advance and side bearings.</returns>
    private (int Advance, int Left, int Right) GetHorizontalInkMetrics(OpenTypeFontData font, ushort glyphIndex)
    {
        if (font.ReadCffGlyphMetrics(glyphIndex) is { } cff)
        {
            var right = unchecked((short)(cff.Advance - cff.XMax));
            var offsets = GetItalicBearingOffsets(font, glyphIndex, cff.Advance - cff.XMin - right, (cff.YMin, cff.YMax));
            return (cff.Advance, cff.XMin + offsets.Left, right - offsets.Right);
        }

        var metrics = font.Metrics;
        var width = font.ReadGlyphWidth(glyphIndex);
        var italic = GetItalicBearingOffsets(font, glyphIndex, width);
        var advance = metrics.GetAdvanceWidth(glyphIndex);
        var bearing = metrics.GetLeftSideBearing(glyphIndex);
        return (advance, bearing + italic.Left, advance - bearing - width - italic.Right);
    }

    /// <summary>Initializes the selected font face.</summary>
    /// <param name="typefaceSource">The absolute original URI.</param>
    /// <param name="styleSimulations">The requested simulation flags.</param>
    /// <param name="fromFamily">Whether the font was selected through a family.</param>
    private void Initialize(Uri typefaceSource, StyleSimulations styleSimulations, bool fromFamily = false)
    {
        ArgumentNullException.ThrowIfNull(typefaceSource);
        if (!typefaceSource.IsAbsoluteUri)
        {
            throw new ArgumentException("URI must be absolute.", nameof(typefaceSource));
        }

        var source = GetFontSourceUri(typefaceSource, out var faceIndex);
        if (styleSimulations is < StyleSimulations.None or > StyleSimulations.BoldItalicSimulation)
        {
            throw new InvalidEnumArgumentException(nameof(styleSimulations), (int)styleSimulations, typeof(StyleSimulations));
        }

        var fontSource = new OpenTypeFontSource(source, Array.MaxLength) { RoundInstance = fromFamily && faceIndex > ushort.MaxValue };
        OpenTypeFontData font;
        try
        {
            font = fontSource.Load(faceIndex);
        }
        catch (InvalidDataException)
        {
            throw new FileFormatException(typefaceSource);
        }

        _fontUri = typefaceSource;
        _styleSimulations = styleSimulations;
        _font = font;
        _source = fontSource;
        if (!source.IsFile)
        {
            // Concurrent first reads may each parse a snapshot. Only one success is published,
            // and a package callback can run without the lazy value holding a lock.
            _packageEmbeddingRights = new(
                () => GetEmbeddingRights(fontSource.ReadPackageEmbeddingFlags(faceIndex)),
                LazyThreadSafetyMode.PublicationOnly);
        }

        _characterMap = new OpenTypeFontCharacterMap(font.Metrics);
        _state = Initialized;
    }

    /// <summary>Gets a normalized advance width for a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance in em units.</returns>
    private double GetAdvanceWidth(ushort glyphIndex)
    {
        var font = Font;
        var metrics = font.Metrics;
        CheckGlyphIndex(glyphIndex, metrics.GlyphCount);
        var advance = GetDesignAdvance(font, glyphIndex);
        return (HasBoldSimulation ? advance + ((double)metrics.UnitsPerEm / BoldAdvanceDivisor) : advance) / metrics.UnitsPerEm;
    }

    /// <summary>Gets a normalized left side bearing for a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The bearing in em units.</returns>
    private double GetLeftSideBearing(ushort glyphIndex)
    {
        var font = Font;
        var metrics = font.Metrics;
        CheckGlyphIndex(glyphIndex, metrics.GlyphCount);
        if (font.ReadCffGlyphMetrics(glyphIndex) is { } cff)
        {
            var cffRight = unchecked((short)(cff.Advance - cff.XMax));
            var cffOffsets = GetItalicBearingOffsets(font, glyphIndex, cff.Advance - cff.XMin - cffRight, (cff.YMin, cff.YMax));
            return (double)(cff.XMin + cffOffsets.Left) / metrics.UnitsPerEm;
        }

        var offsets = HasItalicSimulation ? GetItalicBearingOffsets(font, glyphIndex, font.ReadGlyphWidth(glyphIndex)) : default;
        return (double)(metrics.GetLeftSideBearing(glyphIndex) + offsets.Left) / metrics.UnitsPerEm;
    }

    /// <summary>Gets a normalized right side bearing for a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The bearing in em units.</returns>
    private double GetRightSideBearing(ushort glyphIndex)
    {
        var font = Font;
        var metrics = font.Metrics;
        CheckGlyphIndex(glyphIndex, metrics.GlyphCount);
        if (font.ReadCffGlyphMetrics(glyphIndex) is { } cff)
        {
            var cffRight = unchecked((short)(cff.Advance - cff.XMax));
            var cffOffsets = GetItalicBearingOffsets(font, glyphIndex, cff.Advance - cff.XMin - cffRight, (cff.YMin, cff.YMax));
            return (double)(cffRight - cffOffsets.Right) / metrics.UnitsPerEm;
        }

        var width = font.ReadGlyphWidth(glyphIndex);
        var offsets = GetItalicBearingOffsets(font, glyphIndex, width);
        var bearing = metrics.GetAdvanceWidth(glyphIndex) - metrics.GetLeftSideBearing(glyphIndex) - width - offsets.Right;
        return (double)bearing / metrics.UnitsPerEm;
    }

    /// <summary>Gets the horizontal simulation offsets for a positive-area control rectangle.</summary>
    /// <param name="font">The initialized font snapshot.</param>
    /// <param name="glyphIndex">The validated glyph index.</param>
    /// <param name="width">The unmodified horizontal extent.</param>
    /// <param name="bounds">The vertical bounds when already available.</param>
    /// <returns>The changes to the horizontal bounds, or zero offsets when there is no simulation.</returns>
    private (int Left, int Right) GetItalicBearingOffsets(
        OpenTypeFontData font,
        ushort glyphIndex,
        int width,
        (int Minimum, int Maximum)? bounds = null)
    {
        if (!HasItalicSimulation || width <= 0)
        {
            return default;
        }

        // WPF reconstructs the control rectangle from the signed metrics.
        var vertical = GetVerticalGlyphMetrics(font, glyphIndex, bounds);
        var bottom = vertical.Origin + vertical.Bottom - vertical.Advance;
        var top = vertical.Origin - vertical.Top;
        return top > bottom
            ? ((int)Math.Floor(OpenTypeItalicSimulation.GetOffset(bottom)), (int)Math.Floor(OpenTypeItalicSimulation.GetOffset(top)))
            : default;
    }

    /// <summary>Gets a glyph's normalized vertical advance.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance in em units.</returns>
    private double GetAdvanceHeight(ushort glyphIndex)
    {
        var font = Font;
        CheckGlyphIndex(glyphIndex, font.Metrics.GlyphCount);
        if (TryGetInstanceVertical(font, glyphIndex, out var instance))
        {
            return (double)instance.Advance / font.Metrics.UnitsPerEm;
        }

        var vertical = font.VerticalMetrics;
        var fallback = vertical is null ? font.VerticalFallback : default;
        var advance = vertical is null ? fallback.Ascent + fallback.Descent : vertical.GetAdvanceHeight(glyphIndex);
        return advance * (1D / font.Metrics.UnitsPerEm);
    }

    /// <summary>Gets a glyph's normalized top side bearing.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The bearing in em units.</returns>
    private double GetTopSideBearing(ushort glyphIndex)
    {
        var font = Font;
        CheckGlyphIndex(glyphIndex, font.Metrics.GlyphCount);
        if (TryGetInstanceVertical(font, glyphIndex, out var instance))
        {
            return (double)instance.Top / font.Metrics.UnitsPerEm;
        }

        if (font.ReadVerticalOrigin(glyphIndex) is not null)
        {
            return (double)GetVerticalGlyphMetrics(font, glyphIndex).Top / font.Metrics.UnitsPerEm;
        }

        var vertical = font.VerticalMetrics;
        var top = vertical is null
            ? unchecked((short)(font.VerticalFallback.Ascent - font.ReadGlyphYMax(glyphIndex)))
            : vertical.GetTopSideBearing(glyphIndex);
        return (double)top / font.Metrics.UnitsPerEm;
    }

    /// <summary>Gets a glyph's normalized bottom side bearing.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The bearing in em units.</returns>
    private double GetBottomSideBearing(ushort glyphIndex)
    {
        var font = Font;
        CheckGlyphIndex(glyphIndex, font.Metrics.GlyphCount);
        var bottom = TryGetInstanceVertical(font, glyphIndex, out var instance) ? instance.Bottom : GetVerticalGlyphMetrics(font, glyphIndex).Bottom;
        return (double)bottom / font.Metrics.UnitsPerEm;
    }

    /// <summary>Gets a glyph's normalized distance below the horizontal baseline.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The signed distance in em units.</returns>
    private double GetDistanceFromHorizontalBaselineToBlackBoxBottom(ushort glyphIndex)
    {
        var font = Font;
        var metrics = font.Metrics;
        CheckGlyphIndex(glyphIndex, metrics.GlyphCount);
        var vertical = TryGetInstanceVertical(font, glyphIndex, out var instance) ? instance : GetVerticalGlyphMetrics(font, glyphIndex);
        return -(double)(vertical.Origin + vertical.Bottom - vertical.Advance) / metrics.UnitsPerEm;
    }

    /// <summary>Requires a completed initialization.</summary>
    private void CheckInitialized()
    {
        if (_state == Initialized)
        {
            return;
        }

        throw new InvalidOperationException("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Requires an active initialization.</summary>
    private void CheckInitializing()
    {
        if (_state == Initializing)
        {
            return;
        }

        throw new InvalidOperationException("The object is not being initialized.");
    }
}
