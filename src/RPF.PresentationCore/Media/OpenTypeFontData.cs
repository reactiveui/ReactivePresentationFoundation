// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Owns a decoded font snapshot shared by metrics and future rendering consumers.</summary>
[SuppressMessage("Ordering", "SST1201", Justification = "The family metric helper remains beside the retained line metrics it uses.")]
internal sealed class OpenTypeFontData
{
    /// <summary>The OS/2 metrics table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The fsSelection flag that selects the typographic line metrics.</summary>
    private const ushort UseTypographicMetricsFlag = 0x0080;

    /// <summary>The number of parts a line gap is split into above and below the text.</summary>
    private const int LineGapDivisor = 2;

    /// <summary>The OpenType version string name identifier.</summary>
    private const ushort VersionNameId = 5;

    /// <summary>The maximum number of distinct glyphs decoded for one outline.</summary>
    private const int MaximumOutlineGlyphs = ushort.MaxValue;

    /// <summary>The maximum number of original points decoded for one outline.</summary>
    private const int MaximumOutlineDecodedPoints = 262_144;

    /// <summary>The maximum number of component records decoded for one outline.</summary>
    private const int MaximumOutlineDecodedComponents = 65_535;

    /// <summary>The maximum instruction bytes decoded for one outline.</summary>
    private const int MaximumOutlineInstructionBytes = 1_048_576;

    /// <summary>The maximum composite nesting depth during decoding and expansion.</summary>
    private const int MaximumOutlineDepth = 64;

    /// <summary>The maximum number of points held across expanded glyphs.</summary>
    private const int MaximumOutlineStoredPoints = 1_048_576;

    /// <summary>The maximum number of contours held across expanded glyphs.</summary>
    private const int MaximumOutlineStoredContours = 262_144;

    /// <summary>The maximum number of segments emitted for one outline.</summary>
    private const int MaximumOutlineSegments = 1_048_576;

    /// <summary>The maximum number of component operations for one outline.</summary>
    private const int MaximumOutlineComponentOperations = 262_144;

    /// <summary>The decoding budgets for a public glyph outline request.</summary>
    private static readonly OpenTypeGlyphGraph.ReadLimits GlyphGeometryReadLimits = new(
        MaximumOutlineGlyphs,
        MaximumOutlineDecodedPoints,
        MaximumOutlineDecodedComponents,
        MaximumOutlineInstructionBytes,
        MaximumOutlineDepth);

    /// <summary>The expansion budgets for a public glyph outline request.</summary>
    private static readonly OpenTypeGlyphOutline.ExpansionLimits GlyphGeometryExpansionLimits = new(
        MaximumOutlineStoredPoints,
        MaximumOutlineStoredContours,
        MaximumOutlineSegments,
        MaximumOutlineComponentOperations,
        MaximumOutlineDepth);

    /// <summary>The decoding and expansion budgets for a public glyph outline request.</summary>
    private static readonly OpenTypeGlyphGeometry.OutlineLimits GlyphGeometryLimits = new(GlyphGeometryReadLimits, GlyphGeometryExpansionLimits);

    /// <summary>The decoded font bytes, never exposed for mutation.</summary>
    private readonly byte[] _bytes;

    /// <summary>The selected face's SFNT directory offset in the font bytes.</summary>
    private readonly int _directoryOffset;

    /// <summary>The normalized variation coordinates the outlines of a CFF2 face are evaluated at, or null for the default instance.</summary>
    private readonly double[]? _variation;

    /// <summary>The lazily inspected TrueType glyph bounds.</summary>
    private readonly Lazy<OpenTypeFontGlyphBounds> _glyphBounds;

    /// <summary>The lazily parsed standalone CFF1 outline source.</summary>
    private readonly Lazy<OpenTypeCffFont?> _cffFont;

    /// <summary>The lazily validated TrueType glyph tables that every outline of the face reads.</summary>
    private readonly Lazy<OpenTypeGlyphGraph.GlyphTables?> _glyphTables;

    /// <summary>The frozen outlines of the glyphs that were drawn recently.</summary>
    private readonly OpenTypeGlyphGeometryCache _glyphGeometries = new();

    /// <summary>The outlines with sideways simulation, whose design-point shear differs from upright simulation.</summary>
    private readonly OpenTypeGlyphGeometryCache _sidewaysGlyphGeometries = new();

    /// <summary>The lazily interpreted decoration metrics.</summary>
    private readonly Lazy<OpenTypeFontDecorationMetrics> _decorationMetrics;

    /// <summary>The lazily interpreted horizontal line metrics.</summary>
    private readonly Lazy<OpenTypeFontLineMetrics> _lineMetrics;

    /// <summary>The lazily interpreted symbol-font classification.</summary>
    private readonly Lazy<bool> _symbol;

    /// <summary>The lazily interpreted capital height.</summary>
    private readonly Lazy<int> _capsHeight;

    /// <summary>The lazily interpreted x-height.</summary>
    private readonly Lazy<int> _lowercaseHeight;

    /// <summary>The lazily interpreted face style, weight, and stretch.</summary>
    private readonly Lazy<OpenTypeFontFaceTraits> _faceTraits;

    /// <summary>The explicit vertical metrics, parsed only on glyph lookup.</summary>
    private readonly Lazy<OpenTypeFontVerticalMetrics?> _verticalMetrics;

    /// <summary>The synthesized vertical metrics for fonts without usable vertical tables.</summary>
    private readonly Lazy<OpenTypeFontVerticalFallback> _verticalFallback;

    /// <summary>The lazily read vertical origins of a face with PostScript outlines.</summary>
    private readonly Lazy<OpenTypeVerticalOrigins?> _verticalOrigins;

    /// <summary>The lazily read exact values of an instance of a variable font.</summary>
    private readonly Lazy<OpenTypeInstanceData?> _instance;

    /// <summary>The lazily read typography availabilities of the layout tables.</summary>
    private readonly Lazy<TypographyAvailabilities> _typography;

    /// <summary>The lazily interpreted version naming record.</summary>
    private readonly Lazy<double> _version;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontData"/> class.</summary>
    /// <param name="sourceUri">The resolved resource identity.</param>
    /// <param name="bytes">The exclusively owned decoded SFNT bytes.</param>
    /// <param name="metrics">The validated metric snapshot.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <param name="variation">The normalized variation coordinates the outlines of a CFF2 face are evaluated at, or null for the default instance.</param>
    internal OpenTypeFontData(Uri sourceUri, byte[] bytes, OpenTypeFontMetrics metrics, int directoryOffset = 0, double[]? variation = null)
    {
        _variation = variation;
        SourceUri = sourceUri;
        _bytes = bytes;
        _directoryOffset = directoryOffset;
        Metrics = metrics;
        _glyphBounds = new(CreateGlyphBounds);
        _cffFont = new(CreateCffFont);
        _glyphTables = new(CreateGlyphTables);
        _decorationMetrics = new(CreateDecorationMetrics);
        _lineMetrics = new(CreateLineMetrics);
        _symbol = new(ReadSymbol);
        _capsHeight = new(ReadCapsHeight);
        _lowercaseHeight = new(ReadXHeight);
        _faceTraits = new(ReadFaceTraits);
        _verticalMetrics = new(CreateVerticalMetrics);
        _verticalFallback = new(CreateVerticalFallback);
        _verticalOrigins = new(CreateVerticalOrigins);
        _instance = new(CreateInstanceData);
        _version = new(ReadVersion);
        _typography = new(ReadTypography);
    }

    /// <summary>Gets the resolved resource identity.</summary>
    internal Uri SourceUri { get; }

    /// <summary>Gets the number of bytes that the data retains.</summary>
    internal long ByteCount => _bytes.Length;

    /// <summary>Gets the validated default-instance font metrics.</summary>
    internal OpenTypeFontMetrics Metrics { get; }

    /// <summary>Gets the validated TrueType glyph tables of the face, read on first use and shared by every outline.</summary>
    /// <exception cref="InvalidDataException">The face has no valid TrueType glyph tables.</exception>
    internal OpenTypeGlyphGraph.GlyphTables GlyphTables => _glyphTables.Value ?? throw new InvalidDataException("Missing TrueType outline tables.");

    /// <summary>Gets the decoration metrics derived from the retained font snapshot.</summary>
    internal OpenTypeFontDecorationMetrics DecorationMetrics => _decorationMetrics.Value;

    /// <summary>Gets the line metrics derived from the retained font snapshot.</summary>
    internal OpenTypeFontLineMetrics LineMetrics => _lineMetrics.Value;

    /// <summary>Reads the family metrics of the only face of an explicit font location, with the signed typographic line gap when the face selects typographic metrics.</summary>
    /// <returns>The baseline and line spacing in em units.</returns>
    internal (double Baseline, double LineSpacing) ReadSingleFaceFamilyMetrics()
    {
        var metadata = OpenTypeFontMetadata.Parse(_bytes, _directoryOffset);
        return metadata.Os2 is { Typographic: { } typo } os2 && (os2.SelectionFlags & UseTypographicMetricsFlag) != 0 && typo.Ascent >= 0 && typo.Descent <= 0
            ? ((typo.Ascent + ((double)typo.LineGap / LineGapDivisor)) / metadata.UnitsPerEm, (double)(typo.Ascent - typo.Descent + typo.LineGap) / metadata.UnitsPerEm)
            : ReadFamilyMetrics();
    }

    /// <summary>Reads the baseline and line spacing of a family from its regular face, as DirectWrite reports them.</summary>
    /// <returns>The baseline, which includes half of the line gap, and the line spacing in em units.</returns>
    internal (double Baseline, double LineSpacing) ReadFamilyMetrics()
    {
        var line = LineMetrics;
        var gap = ReadLineGap();
        double unitsPerEm = Metrics.UnitsPerEm;
        return ((line.Ascent + ((double)gap / LineGapDivisor)) / unitsPerEm, (line.Ascent + line.Descent + gap) / unitsPerEm);
    }

    /// <summary>Gets whether the retained face is classified as a symbol font.</summary>
    internal bool Symbol => _symbol.Value;

    /// <summary>Gets the capital height from the retained font snapshot.</summary>
    internal int CapsHeight => _capsHeight.Value;

    /// <summary>Gets the x-height from the retained font snapshot.</summary>
    internal int XHeight => _lowercaseHeight.Value;

    /// <summary>Gets the face traits derived from the retained font snapshot.</summary>
    internal OpenTypeFontFaceTraits FaceTraits => _faceTraits.Value;

    /// <summary>Gets explicit vertical metrics, or null when synthesized metrics are used.</summary>
    internal OpenTypeFontVerticalMetrics? VerticalMetrics => _verticalMetrics.Value;

    /// <summary>Gets the synthesized vertical ascent and descent.</summary>
    internal OpenTypeFontVerticalFallback VerticalFallback => _verticalFallback.Value;

    /// <summary>Gets the exact, unrounded values of an instance of a variable font, or null for any other face.</summary>
    internal OpenTypeInstanceData? Instance => _instance.Value;

    /// <summary>Gets the layout features of the face that keep the simple text line from showing it with nominal glyphs.</summary>
    internal TypographyAvailabilities Typography => _typography.Value;

    /// <summary>Gets the version interpreted from supported font naming records.</summary>
    internal double Version => _version.Value;

    /// <summary>Reads the package face's OS/2 embedding flags without validating unrelated table ranges.</summary>
    /// <param name="bytes">The privately owned font bytes.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The flags, or null when the table does not contain enough data.</returns>
    internal static ushort? ReadPackageEmbeddingFlags(ReadOnlySpan<byte> bytes, int directoryOffset) =>
        ReadEmbeddingFlags(bytes, OpenTypeFontMetrics.FindTableRange(bytes, directoryOffset, Os2Tag));

    /// <summary>Reads kerning pairs from the selected face without copying its font data.</summary>
    /// <returns>The horizontal kerning table, or an empty lookup.</returns>
    internal OpenTypeKerning ReadKerning() =>
        OpenTypeFontMetrics.FindTableRange(_bytes, _directoryOffset, OpenTypeKerning.Tag) is { } range
            ? new(_bytes.AsMemory(range.Offset, range.Length))
            : default;

    /// <summary>Creates an independent read-only stream without exposing the owned buffer.</summary>
    /// <returns>A new stream positioned at the beginning of the decoded SFNT bytes.</returns>
    internal Stream OpenRead() => new MemoryStream(_bytes, writable: false);

    /// <summary>Inspects raw face metadata without applying platform-specific metric fallbacks.</summary>
    /// <returns>The validated metadata present in the retained source snapshot.</returns>
    internal OpenTypeFontMetadata ReadMetadata() => OpenTypeFontMetadata.Parse(_bytes, _directoryOffset);

    /// <summary>Reads the vertical origin that the VORG table of a face with PostScript outlines gives a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The y coordinate in design units, or null when the face has no VORG table or has TrueType outlines.</returns>
    internal int? ReadVerticalOrigin(ushort glyphIndex) => _verticalOrigins.Value?.GetOrigin(glyphIndex);

    /// <summary>Reads the OS/2 embedding flags independently of other metadata fields.</summary>
    /// <returns>The flags, or null when the table does not contain enough data.</returns>
    internal ushort? ReadEmbeddingFlags()
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(_bytes, _directoryOffset);
        return tables.TryGetValue(Os2Tag, out var table) ? ReadEmbeddingFlags(_bytes, table) : null;
    }

    /// <summary>Reads the declared horizontal width of a TrueType glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The width in design units.</returns>
    internal int ReadGlyphWidth(ushort glyphIndex) => _glyphBounds.Value.GetWidth(glyphIndex);

    /// <summary>Reads the vertical maximum of a glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The vertical maximum in design units, or zero when unavailable.</returns>
    internal int ReadGlyphYMax(ushort glyphIndex) => ReadCffGlyphMetrics(glyphIndex)?.YMax ?? _glyphBounds.Value.GetYMax(glyphIndex);

    /// <summary>Reads both vertical control bounds for one glyph.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The vertical bounds in design units.</returns>
    internal (int Minimum, int Maximum) ReadGlyphYBounds(ushort glyphIndex) => ReadCffGlyphMetrics(glyphIndex) is { } cff
        ? (cff.YMin, cff.YMax)
        : (_glyphBounds.Value.GetYMin(glyphIndex), _glyphBounds.Value.GetYMax(glyphIndex));

    /// <summary>Reads a CFF1 glyph's interpreted or fallback design metrics.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The CFF1 metrics, or null for another outline format.</returns>
    internal OpenTypeCffFont.GlyphMetrics? ReadCffGlyphMetrics(ushort glyphIndex) => _cffFont.Value?.ReadGlyphMetrics(glyphIndex, Metrics);

    /// <summary>Inspects naming records without selecting platform cultures or fallback names.</summary>
    /// <param name="maximumDecodedCharacters">The positive budget in total decoded UTF-16 code units.</param>
    /// <returns>The immutable raw name-table snapshot.</returns>
    internal OpenTypeFontNames ReadNames(int maximumDecodedCharacters) => OpenTypeFontNames.Parse(_bytes, maximumDecodedCharacters, _directoryOffset, decodeMacRoman: true);

    /// <summary>Reads a new localized version-name dictionary from the retained font.</summary>
    /// <returns>A fresh WPF-style dictionary view.</returns>
    internal GlyphTypefaceLocalizedStrings ReadVersionStrings() => ReadLocalizedNames(VersionNameId);

    /// <summary>Reads a new localized name dictionary for the requested OpenType name identifier.</summary>
    /// <param name="nameId">The OpenType name identifier.</param>
    /// <returns>A fresh WPF-style dictionary view.</returns>
    internal GlyphTypefaceLocalizedStrings ReadLocalizedNames(ushort nameId) => new(OpenTypeFontVersionStrings.Parse(_bytes, nameId, _directoryOffset));

    /// <summary>Reads preferred localized names, falling back to legacy names only when none are available.</summary>
    /// <param name="preferredId">The preferred OpenType name identifier.</param>
    /// <param name="legacyId">The legacy OpenType name identifier.</param>
    /// <returns>A fresh dictionary, or null when neither name is available.</returns>
    internal GlyphTypefaceLocalizedStrings? ReadPreferredNames(ushort preferredId, ushort legacyId)
    {
        var names = OpenTypeFontVersionStrings.Parse(_bytes, preferredId, _directoryOffset);
        if (names.Length == 0)
        {
            names = OpenTypeFontVersionStrings.Parse(_bytes, legacyId, _directoryOffset);
        }

        return names.Length == 0 ? null : new(names);
    }

    /// <summary>Inspects existing default-instance vertical metrics without synthesizing missing data.</summary>
    /// <returns>The immutable raw vertical metrics, or null when both vertical tables are absent.</returns>
    internal OpenTypeVerticalMetrics? ReadVerticalMetrics() => OpenTypeVerticalMetrics.Parse(_bytes, _directoryOffset);

    /// <summary>Decodes a bounded reachable graph of raw TrueType glyph data without producing rendering geometry.</summary>
    /// <param name="glyphId">The requested root glyph ID.</param>
    /// <param name="limits">The complete caller-specified work and allocation limits.</param>
    /// <returns>The immutable reachable glyph graph.</returns>
    internal OpenTypeGlyphGraph ReadGlyphGraph(int glyphId, OpenTypeGlyphGraph.ReadLimits limits)
    {
        OpenTypeGlyphGraph.ValidateLimits(limits);
        return OpenTypeGlyphGraph.Read(_bytes, GlyphTables, glyphId, limits);
    }

    /// <summary>Creates bounded unhinted design-space line/quadratic contours without applying WPF rendering policy.</summary>
    /// <param name="glyphId">The requested root glyph ID.</param>
    /// <param name="readLimits">The raw-data graph decoding budgets.</param>
    /// <param name="expansionLimits">The independent intermediate-storage and contour-command budgets.</param>
    /// <returns>The immutable closed design-space contour commands.</returns>
    internal OpenTypeGlyphOutline ReadGlyphOutline(int glyphId, OpenTypeGlyphGraph.ReadLimits readLimits, OpenTypeGlyphOutline.ExpansionLimits expansionLimits) =>
        OpenTypeGlyphOutline.Create(ReadGlyphGraph(glyphId, readLimits), expansionLimits);

    /// <summary>Creates bounded rendering geometry from the retained font snapshot, or returns the geometry that was created for the same glyph, size and simulation before.</summary>
    /// <param name="glyphId">The requested glyph index.</param>
    /// <param name="renderingEmSize">The positive rendering size in device-independent units, which may be infinite for CFF1.</param>
    /// <param name="italicSimulation">Whether to shear the outline before rendering.</param>
    /// <param name="sideways">Whether TrueType simulation is applied for a sideways run.</param>
    /// <param name="installed">Whether DirectWrite selected the face from the installed catalog.</param>
    /// <returns>The frozen glyph geometry, which callers share and must not change.</returns>
    internal StreamGeometry ReadGlyphGeometry(int glyphId, float renderingEmSize, bool italicSimulation = false, bool sideways = false, bool installed = false)
    {
        var rounded = installed && _variation is not null && _cffFont.Value is null;
        sideways = sideways && italicSimulation && _cffFont.Value is null;
        var cache = sideways ? _sidewaysGlyphGeometries : _glyphGeometries;
        if (cache.TryGet(glyphId, renderingEmSize, italicSimulation, out var cached, rounded))
        {
            return cached;
        }

        var geometry = _cffFont.Value?.ReadGlyphGeometry(glyphId, renderingEmSize, italicSimulation)
            ?? ReadTrueTypeGeometry(glyphId, renderingEmSize, (italicSimulation, sideways, rounded));
        return cache.Add(glyphId, renderingEmSize, italicSimulation, geometry, rounded);
    }

    /// <summary>Draws a TrueType glyph, preserving the empty path of a face with no outlines.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="size">The rendering size.</param>
    /// <param name="simulation">The shear, orientation and design-unit rounding of the requested outline.</param>
    /// <returns>The frozen geometry.</returns>
    private StreamGeometry ReadTrueTypeGeometry(int glyphId, float size, (bool Italic, bool Sideways, bool Rounded) simulation) =>
        _glyphTables.Value is { } tables
            ? OpenTypeGlyphGeometry.Read(_bytes, tables, Metrics, glyphId, size, in GlyphGeometryLimits, simulation)
            : EmptyGlyph.Value;

    /// <summary>Shares the frozen empty outline for faces without TrueType outlines.</summary>
    private static class EmptyGlyph
    {
        /// <summary>The immutable empty outline.</summary>
        internal static readonly StreamGeometry Value = Create();

        /// <summary>Creates an empty outline with the same winding rule as a decoded glyph.</summary>
        /// <returns>The frozen geometry.</returns>
        private static StreamGeometry Create()
        {
            var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
            geometry.Freeze();
            return geometry;
        }
    }

    /// <summary>Creates a subset of the selected face with TrueType or CFF outlines.</summary>
    /// <param name="glyphs">The glyph indices to keep.</param>
    /// <returns>The subset font file.</returns>
    internal byte[] ComputeSubset(IEnumerable<ushort> glyphs) => _cffFont.Value is { } cff
        ? OpenTypeCffSubsetter.Compute(_bytes, _directoryOffset, glyphs, Metrics, cff)
        : TrueTypeSubsetter.Compute(_bytes, _directoryOffset, glyphs);

    /// <summary>Reads the embedding flags from the selected OS/2 table.</summary>
    /// <param name="bytes">The complete font bytes.</param>
    /// <param name="table">The validated OS/2 range, if present.</param>
    /// <returns>The flags, or null when the table does not contain enough data.</returns>
    private static ushort? ReadEmbeddingFlags(ReadOnlySpan<byte> bytes, OpenTypeFontMetrics.TableRange? table)
    {
        const int flagOffset = 8;

        // WPF reads the physical byte following a nine-byte OS/2 table as the low byte.
        return table is { Length: > flagOffset } range && bytes.Length - range.Offset >= flagOffset + sizeof(ushort)
            ? BinaryPrimitives.ReadUInt16BigEndian(bytes[(range.Offset + flagOffset)..])
            : null;
    }

    /// <summary>Creates the glyph bounds reader only when a caller requests glyph widths.</summary>
    /// <returns>The reader over the retained font snapshot.</returns>
    private OpenTypeFontGlyphBounds CreateGlyphBounds() => OpenTypeFontGlyphBounds.Create(_bytes, Metrics.GlyphCount, _directoryOffset);

    /// <summary>Creates the CFF1 reader only when outlines or dependent metrics are requested.</summary>
    /// <returns>The parsed CFF1 font, or null for another format.</returns>
    private OpenTypeCffFont? CreateCffFont() => OpenTypeCffFont.TryCreate(_bytes, Metrics, _directoryOffset, _variation);

    /// <summary>Validates the TrueType glyph tables only when an outline is requested.</summary>
    /// <returns>The validated tables.</returns>
    private OpenTypeGlyphGraph.GlyphTables? CreateGlyphTables() => OpenTypeGlyphGraph.ReadOutlineTables(_bytes, _directoryOffset);

    /// <summary>Reads the optional WPF-style vertical metrics.</summary>
    /// <returns>The explicit metrics, or null for synthesized metrics.</returns>
    private OpenTypeFontVerticalMetrics? CreateVerticalMetrics() => OpenTypeFontVerticalMetrics.Parse(_bytes, Metrics.GlyphCount, _directoryOffset);

    /// <summary>Reads the VORG table of a face with PostScript outlines.</summary>
    /// <returns>The vertical origins, or null.</returns>
    private OpenTypeVerticalOrigins? CreateVerticalOrigins() => _cffFont.Value is null ? null : OpenTypeVerticalOrigins.Parse(_bytes, _directoryOffset);

    /// <summary>Reads the WPF-style synthesized vertical metrics.</summary>
    /// <returns>The ascent and descent in design units.</returns>
    private OpenTypeFontVerticalFallback CreateVerticalFallback() => OpenTypeFontVerticalFallback.Parse(_bytes, _directoryOffset);

    /// <summary>Reads the private table of the exact values of an instance of a variable font.</summary>
    /// <returns>The values, or null when the face has no such table.</returns>
    private OpenTypeInstanceData? CreateInstanceData() => OpenTypeInstanceData.TryRead(_bytes, _directoryOffset, Metrics.GlyphCount);

    /// <summary>Interprets the retained font's version naming record.</summary>
    /// <returns>The parsed version number.</returns>
    private double ReadVersion() => OpenTypeFontVersion.Parse(_bytes, _directoryOffset);

    /// <summary>Interprets decoration metrics only when a caller requests them.</summary>
    /// <returns>The effective font-table values in design units.</returns>
    private OpenTypeFontDecorationMetrics CreateDecorationMetrics() => OpenTypeFontDecorationMetrics.Parse(_bytes, Metrics.UnitsPerEm, _directoryOffset);

    /// <summary>Interprets horizontal line metrics only when a caller requests them.</summary>
    /// <returns>The effective line metrics in design units.</returns>
    private OpenTypeFontLineMetrics CreateLineMetrics() => OpenTypeFontLineMetrics.Parse(_bytes, _directoryOffset);

    /// <summary>Reads the typographic gap or the extra horizontal-header height beyond the selected Windows metrics.</summary>
    /// <returns>The nonnegative line gap in design units.</returns>
    private int ReadLineGap()
    {
        try
        {
            var metadata = OpenTypeFontMetadata.Parse(_bytes, _directoryOffset);
            if (metadata.Os2 is { Typographic: { } typographic } os2 && (os2.SelectionFlags & UseTypographicMetricsFlag) != 0)
            {
                return Math.Max((int)typographic.LineGap, 0);
            }

            // The Windows ascent and descent can already include part or all of the hhea gap.
            var horizontal = metadata.Horizontal;
            var line = LineMetrics;
            return Math.Max(horizontal.Ascent - horizontal.Descent + horizontal.LineGap - line.Ascent - line.Descent, 0);
        }
        catch (InvalidDataException)
        {
            return 0;
        }
    }

    /// <summary>Reads the typography availabilities of the retained face.</summary>
    /// <returns>The availabilities.</returns>
    private TypographyAvailabilities ReadTypography() => OpenTypeLayoutTypography.Read(_bytes, _directoryOffset, Metrics);

    /// <summary>Interprets the retained face symbol-font classification.</summary>
    /// <returns>Whether the face is a symbol font.</returns>
    private bool ReadSymbol() => OpenTypeFontSymbolClassification.IsSymbol(_bytes, _directoryOffset);

    /// <summary>Interprets the capital height only when a caller requests it.</summary>
    /// <returns>The effective capital height in design units.</returns>
    private int ReadCapsHeight() => OpenTypeFontLetterHeights.ReadCapsHeight(_bytes, Metrics, ReadGlyphYMax, _directoryOffset);

    /// <summary>Interprets the x-height only when a caller requests it.</summary>
    /// <returns>The effective x-height in design units.</returns>
    private int ReadXHeight() => OpenTypeFontLetterHeights.ReadXHeight(_bytes, Metrics, ReadGlyphYMax, _directoryOffset);

    /// <summary>Interprets face traits only when a caller requests them.</summary>
    /// <returns>The effective style, weight, and stretch.</returns>
    private OpenTypeFontFaceTraits ReadFaceTraits() => OpenTypeFontFaceTraits.Parse(_bytes, _directoryOffset);
}
