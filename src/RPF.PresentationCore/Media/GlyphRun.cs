// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using System.Windows.Media.Converters;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Represents a sequence of glyphs from a single font face.</summary>
/// <remarks>Supports initialization and calculation of alignment and ink bounds.</remarks>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes GlyphRun as a nonsealed class.")]
public class GlyphRun : ISupportInitialize
{
    /// <summary>The empty collection diagnostic.</summary>
    private const string EmptyCollection = "The number of elements in this collection must be greater than zero.";

    /// <summary>The glyph index parameter name.</summary>
    private const string GlyphIndicesParameter = "glyphIndices";

    /// <summary>The cluster map parameter name.</summary>
    private const string ClusterMapParameter = "clusterMap";

    /// <summary>The ratio of sideways ascent to the full character cell height.</summary>
    private const double SidewaysAscentRatio = 0.5;

    /// <summary>The tolerance used by WPF to identify blank glyph metrics.</summary>
    private const double InkMetricsEpsilon = 0.0000001;

    /// <summary>The scaling factor used for WPF's ink-bounds inflation.</summary>
    private const double InkInflationDivisor = 7.0;

    /// <summary>Whether the direct constructor enables ink caching.</summary>
    private readonly bool _cacheInkBounds;

    /// <summary>The font face being initialized.</summary>
    private GlyphTypeface _typeface;

    /// <summary>The glyph indices being initialized.</summary>
    private IList<ushort> _indices;

    /// <summary>The glyph advance widths.</summary>
    private IList<double> _advances;

    /// <summary>The optional glyph offsets.</summary>
    private IList<Point> _offsets;

    /// <summary>The optional UTF-16 characters.</summary>
    private IList<char> _characters;

    /// <summary>The optional character-to-glyph cluster map.</summary>
    private IList<ushort> _clusterMap;

    /// <summary>The optional caret stop flags.</summary>
    private IList<bool> _caretStops;

    /// <summary>The rendering size.</summary>
    private double _renderingSize;

    /// <summary>The bidirectional nesting level.</summary>
    private int _bidiLevel;

    /// <summary>Whether the glyphs use sideways positioning.</summary>
    private bool _isSideways;

    /// <summary>The display scale.</summary>
    private float _pixelsPerDip = 1;

    /// <summary>Whether initialization is in progress.</summary>
    private bool _initializing;

    /// <summary>Whether initialization has succeeded.</summary>
    private bool _initialized;

    /// <summary>The first measured ink bounds, including an empty result.</summary>
    private Rect? _inkBounds;

    /// <summary>The baseline origin.</summary>
    private Point _baselineOrigin;

    /// <summary>The optional run language.</summary>
    private XmlLanguage _language;

    /// <summary>The optional device font name.</summary>
    private string _deviceFontName;

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class.</summary>
    [SuppressMessage("Style", "SST2310", Justification = "WPF retains this obsolete constructor for compatibility.")]
    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class.</summary>
    /// <param name="pixelsPerDip">The display scale.</param>
    public GlyphRun(float pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class from caller-owned glyph and text lists.</summary>
    /// <remarks>RPF currently uses a display scale of one for this legacy overload rather than querying system desktop DPI.</remarks>
    /// <param name="glyphTypeface">The font face.</param>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="isSideways">Whether the glyphs use sideways positioning.</param>
    /// <param name="renderingEmSize">The rendering em size.</param>
    /// <param name="glyphIndices">The glyph indices.</param>
    /// <param name="baselineOrigin">The baseline origin.</param>
    /// <param name="advanceWidths">The glyph advances.</param>
    /// <param name="glyphOffsets">The optional glyph offsets.</param>
    /// <param name="characters">The optional UTF-16 characters.</param>
    /// <param name="deviceFontName">The optional device font name.</param>
    /// <param name="clusterMap">The optional character-to-glyph cluster map.</param>
    /// <param name="caretStops">The optional caret stops.</param>
    /// <param name="language">The optional run language.</param>
#pragma warning disable CS3021 // Preserve the WPF constructors' CLSCompliant metadata.
    [CLSCompliant(false)]
    [SuppressMessage("Style", "SST1472", Justification = "WPF exposes this exact thirteen-parameter constructor.")]
    [SuppressMessage("Style", "SST2310", Justification = "WPF retains this obsolete constructor for compatibility.")]
    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language)
        : this(glyphTypeface, bidiLevel, isSideways, renderingEmSize, 1, glyphIndices, baselineOrigin, advanceWidths, glyphOffsets, characters, deviceFontName, clusterMap, caretStops, language)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class from caller-owned glyph and text lists.</summary>
    /// <param name="glyphTypeface">The font face.</param>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="isSideways">Whether the glyphs use sideways positioning.</param>
    /// <param name="renderingEmSize">The rendering em size.</param>
    /// <param name="pixelsPerDip">The display scale.</param>
    /// <param name="glyphIndices">The glyph indices.</param>
    /// <param name="baselineOrigin">The baseline origin.</param>
    /// <param name="advanceWidths">The glyph advances.</param>
    /// <param name="glyphOffsets">The optional glyph offsets.</param>
    /// <param name="characters">The optional UTF-16 characters.</param>
    /// <param name="deviceFontName">The optional device font name.</param>
    /// <param name="clusterMap">The optional character-to-glyph cluster map.</param>
    /// <param name="caretStops">The optional caret stops.</param>
    /// <param name="language">The optional run language.</param>
    [CLSCompliant(false)]
    [SuppressMessage("Style", "SST1472", Justification = "WPF exposes this exact fourteen-parameter constructor.")]
    public GlyphRun(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        float pixelsPerDip,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language)
    {
        _typeface = glyphTypeface;
        _bidiLevel = bidiLevel;
        _isSideways = isSideways;
        _renderingSize = renderingEmSize;
        _pixelsPerDip = pixelsPerDip;
        _indices = glyphIndices;
        _baselineOrigin = baselineOrigin;
        _advances = advanceWidths;
        _offsets = glyphOffsets;
        _characters = characters;
        _deviceFontName = deviceFontName;
        _clusterMap = clusterMap;
        _caretStops = caretStops;
        _language = language;
        ValidateGlyphLists(advanceWidths, glyphOffsets);
        ValidateTextLists();
        ValidateOrientation();
        _cacheInkBounds = true;
        _initialized = true;
    }
#pragma warning restore CS3021

    /// <summary>Gets or sets the font face.</summary>
    public GlyphTypeface GlyphTypeface
    {
        get
        {
            CheckInitialized();
            return _typeface!;
        }

        set
        {
            CheckInitializing();
            ArgumentNullException.ThrowIfNull(value);
            _typeface = value;
        }
    }

    /// <summary>Gets or sets the glyph indices.</summary>
#pragma warning disable CS3021 // Preserve the WPF member's CLSCompliant metadata.
    [CLSCompliant(false)]
    [TypeConverter(typeof(UShortIListConverter))]
    public IList<ushort> GlyphIndices
    {
        get
        {
            CheckInitialized();
            return _indices!;
        }

        set
        {
            CheckInitializing();
            ArgumentNullException.ThrowIfNull(value);
            if (value.Count == 0)
            {
                throw new ArgumentException(EmptyCollection, nameof(value));
            }

            _indices = value;
        }
    }
#pragma warning restore CS3021

    /// <summary>Gets or sets offsets from the nominal origin of each glyph.</summary>
#pragma warning disable CS3021 // Preserve the WPF member's CLSCompliant metadata.
    [CLSCompliant(false)]
    [TypeConverter(typeof(PointIListConverter))]
    public IList<Point> GlyphOffsets
    {
        get
        {
            CheckInitialized();
            return _offsets;
        }

        set
        {
            CheckInitializing();
            _offsets = value;
        }
    }
#pragma warning restore CS3021

    /// <summary>Gets or sets the glyph advance widths.</summary>
#pragma warning disable CS3021 // Preserve the WPF member's CLSCompliant metadata.
    [CLSCompliant(false)]
    [TypeConverter(typeof(DoubleIListConverter))]
    public IList<double> AdvanceWidths
    {
        get
        {
            CheckInitialized();
            return _advances!;
        }

        set
        {
            CheckInitializing();
            ArgumentNullException.ThrowIfNull(value);
            if (value.Count == 0)
            {
                throw new ArgumentException(EmptyCollection, nameof(value));
            }

            _advances = value;
        }
    }
#pragma warning restore CS3021

    /// <summary>Gets or sets the UTF-16 characters represented by the glyph run.</summary>
#pragma warning disable CS3021 // Preserve the WPF members' CLSCompliant metadata.
    [CLSCompliant(false)]
    [TypeConverter(typeof(CharIListConverter))]
    public IList<char> Characters
    {
        get
        {
            CheckInitialized();
            return _characters;
        }

        set
        {
            CheckInitializing();
            _characters = value;
        }
    }

    /// <summary>Gets or sets the glyph index at which each character's cluster begins.</summary>
    [CLSCompliant(false)]
    [TypeConverter(typeof(UShortIListConverter))]
    public IList<ushort> ClusterMap
    {
        get
        {
            CheckInitialized();
            return _clusterMap;
        }

        set
        {
            CheckInitializing();
            _clusterMap = value;
        }
    }

    /// <summary>Gets or sets the legal caret positions in the glyph run.</summary>
    [CLSCompliant(false)]
    [TypeConverter(typeof(BoolIListConverter))]
    public IList<bool> CaretStops
    {
        get
        {
            CheckInitialized();
            return _caretStops;
        }

        set
        {
            CheckInitializing();
            _caretStops = value;
        }
    }
#pragma warning restore CS3021

    /// <summary>Gets a value indicating whether the glyph run contains a legal caret position.</summary>
    public bool IsHitTestable
    {
        get
        {
            CheckInitialized();
            return HasCaretStop();
        }
    }

    /// <summary>Gets or sets the rendering em size.</summary>
    public double FontRenderingEmSize
    {
        get
        {
            CheckInitialized();
            return _renderingSize;
        }

        set
        {
            CheckInitializing();
            _renderingSize = value;
        }
    }

    /// <summary>Gets or sets the display scale.</summary>
    public float PixelsPerDip
    {
        get
        {
            CheckInitialized();
            return _pixelsPerDip;
        }

        set
        {
            CheckInitializing();
            _pixelsPerDip = value;
        }
    }

    /// <summary>Gets or sets the origin of the glyph run's baseline.</summary>
    public Point BaselineOrigin
    {
        get
        {
            CheckInitialized();
            return _baselineOrigin;
        }

        set
        {
            CheckInitializing();
            _baselineOrigin = value;
        }
    }

    /// <summary>Gets or sets the bidirectional nesting level that determines reading order.</summary>
    public int BidiLevel
    {
        get
        {
            CheckInitialized();
            return _bidiLevel;
        }

        set
        {
            CheckInitializing();
            _bidiLevel = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether to rotate the glyphs counterclockwise by 90 degrees and use vertical baseline metrics.</summary>
    public bool IsSideways
    {
        get
        {
            CheckInitialized();
            return _isSideways;
        }

        set
        {
            CheckInitializing();
            _isSideways = value;
        }
    }

    /// <summary>Gets or sets the language of the glyph run.</summary>
    public XmlLanguage Language
    {
        get
        {
            CheckInitialized();
            return _language;
        }

        set
        {
            CheckInitializing();
            _language = value;
        }
    }

    /// <summary>Gets or sets the device font for which the glyph run is optimized.</summary>
    public string DeviceFontName
    {
        get
        {
            CheckInitialized();
            return _deviceFontName;
        }

        set
        {
            CheckInitializing();
            _deviceFontName = value;
        }
    }

    /// <summary>Gets a value indicating whether the glyph run reads from left to right.</summary>
    private bool IsLeftToRight => (_bidiLevel & 1) == 0;

    /// <summary>Computes the glyph run's alignment bounds relative to its baseline origin.</summary>
    /// <returns>The alignment bounds.</returns>
    public Rect ComputeAlignmentBox()
    {
        CheckInitialized();

        var width = 0.0;
        for (var i = 0; i < _advances.Count; i++)
        {
            width += _advances[i];
        }

        var extendsRight = IsLeftToRight;
        if (width < 0)
        {
            width = -width;
            extendsRight = !extendsRight;
        }

        var height = _typeface.Height * _renderingSize;
        var ascent = _isSideways ? height * SidewaysAscentRatio : _typeface.Baseline * _renderingSize;
        return new(extendsRight ? 0 : -width, -ascent, width, height);
    }

    /// <summary>Computes the ink bounds relative to the glyph run's baseline origin.</summary>
    /// <returns>The ink bounds, or <see cref="Rect.Empty"/> when the run has no ink.</returns>
    public Rect ComputeInkBoundingBox()
    {
        CheckInitialized();
        if (_inkBounds is { } cached)
        {
            return cached;
        }

        var bounds = MeasureInkBoundingBox();
        if (_cacheInkBounds)
        {
            _inkBounds = bounds;
        }

        return bounds;
    }

    /// <summary>Measures the current glyph data without consulting the constructor cache.</summary>
    /// <returns>The measured ink bounds.</returns>
    private Rect MeasureInkBoundingBox()
    {
        var indices = new ushort[_indices.Count];
        _indices.CopyTo(indices, 0);
        var count = GetStableInkGlyphCount();
        var accAdvance = 0.0;
        var accLeft = double.PositiveInfinity;
        var accTop = double.PositiveInfinity;
        var accRight = double.NegativeInfinity;
        var accBottom = double.NegativeInfinity;

        for (var i = 0; i < GetInkGlyphCount(count); i++)
        {
            var (left, top, right, bottom) = MeasureGlyphInk(indices[i], i, accAdvance);
            accAdvance += _advances[i];
            if (left + InkMetricsEpsilon >= right || top + InkMetricsEpsilon >= bottom)
            {
                continue;
            }

            if (accLeft > left)
            {
                accLeft = left;
            }

            if (accTop > top)
            {
                accTop = top;
            }

            if (accRight < right)
            {
                accRight = right;
            }

            if (accBottom < bottom)
            {
                accBottom = bottom;
            }
        }

        var bounds = accLeft > accRight ? Rect.Empty : new Rect(accLeft, accTop, accRight - accLeft, accBottom - accTop);
        return InflateInkBounds(bounds);
    }

    /// <summary>Captures the count for the left-to-right, non-sideways fast path.</summary>
    /// <returns>The captured count, or a negative value when the count is read each iteration.</returns>
    private int GetStableInkGlyphCount() => IsLeftToRight && !_isSideways ? _indices.Count : -1;

    /// <summary>Gets the count for the next ink measurement iteration.</summary>
    /// <param name="count">The captured count, or a negative value for the general path.</param>
    /// <returns>The count used for the current iteration.</returns>
    private int GetInkGlyphCount(int count) => count >= 0 ? count : _indices.Count;

    /// <summary>Applies WPF's ink containment compatibility adjustment.</summary>
    /// <param name="bounds">The unadjusted ink bounds.</param>
    /// <returns>The adjusted ink bounds.</returns>
    private Rect InflateInkBounds(Rect bounds)
    {
        if (CoreCompatibilityPreferences.GetIncludeAllInkInBoundingBox() && !bounds.IsEmpty)
        {
            var inflation = Math.Min(_renderingSize / InkInflationDivisor, 1.0);
            bounds.Inflate(inflation, inflation);
        }

        return bounds;
    }

    /// <summary>Measures one glyph's control rectangle at its current nominal advance.</summary>
    /// <param name="glyph">The snapshotted glyph ID.</param>
    /// <param name="index">The index within the glyph run.</param>
    /// <param name="advance">The accumulated run advance.</param>
    /// <returns>The left, top, right and bottom edges.</returns>
    private (double Left, double Top, double Right, double Bottom) MeasureGlyphInk(ushort glyph, int index, double advance)
    {
        var metrics = _typeface.GetInkMetrics(glyph, _renderingSize);
        var advanceWidth = metrics.Width;
        var leftBearing = metrics.Left;
        var rightBearing = metrics.Right;
        var advanceHeight = metrics.Height;
        var topBearing = metrics.Top;
        var bottomBearing = metrics.Bottom;
        var baseline = metrics.Baseline;
        var offset = _offsets is null || _offsets.Count == 0 ? default : _offsets[index];
        var originX = IsLeftToRight ? advance + offset.X : -advance - (advanceWidth + offset.X);
        var originY = -offset.Y;
        if (_isSideways)
        {
            originY += advanceWidth * SidewaysAscentRatio;
            var bottom = originY - leftBearing;
            var top = originY - advanceWidth + rightBearing;
            var left = originX + topBearing;
            var right = left + advanceHeight - topBearing - bottomBearing;
            return (left, top, right, bottom);
        }

        var horizontalLeft = originX + leftBearing;
        var horizontalRight = originX + advanceWidth - rightBearing;
        var horizontalBottom = originY + baseline;
        var horizontalTop = horizontalBottom - advanceHeight + topBearing + bottomBearing;
        return (horizontalLeft, horizontalTop, horizontalRight, horizontalBottom);
    }

    /// <inheritdoc/>
    void ISupportInitialize.BeginInit()
    {
        if (_initialized)
        {
            throw new InvalidOperationException("The object is already initialized and cannot be initialized again.");
        }

        if (_initializing)
        {
            throw new InvalidOperationException("The object is already being initialized.");
        }

        _initializing = true;
    }

    /// <inheritdoc/>
    void ISupportInitialize.EndInit()
    {
        CheckInitializing();
        var advances = _advances is null ? null : new GlyphRunAdvanceWidths(_renderingSize, _advances);
        var offsets = _offsets is null ? null : new GlyphRunOffsets(_renderingSize, _offsets);
        ValidateGlyphLists(advances, offsets);
        _advances = advances;
        _offsets = offsets;

        // WPF leaves initialization before checking text and orientation.
        _initializing = false;
        ValidateTextLists();
        ValidateOrientation();
        _initialized = true;
    }

    /// <summary>Validates the required glyph data in WPF order.</summary>
    /// <param name="advances">The advance list to validate.</param>
    /// <param name="offsets">The offset list to validate.</param>
    private void ValidateGlyphLists(IList<double> advances, IList<Point> offsets)
    {
        if (HasValidGlyphLists(advances, offsets))
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfEqual(_renderingSize, double.NaN, "renderingEmSize");
        ArgumentOutOfRangeException.ThrowIfNegative(_renderingSize, "renderingEmSize");
        ArgumentNullException.ThrowIfNull(_typeface, "glyphTypeface");
        ArgumentNullException.ThrowIfNull(_indices, GlyphIndicesParameter);
        if (_indices.Count is <= 0)
        {
            throw new ArgumentException(EmptyCollection, GlyphIndicesParameter);
        }

        if (_indices.Count > ushort.MaxValue)
        {
            throw new ArgumentException("The number of elements in this collection must be less than or equal to '65535'.", GlyphIndicesParameter);
        }

        ArgumentNullException.ThrowIfNull(advances, "advanceWidths");
        if (advances.Count != _indices.Count)
        {
            throw new ArgumentException($"The number of elements in this collection should equal '{_indices.Count}'.", "advanceWidths");
        }

        if (offsets is null || offsets.Count == _indices.Count)
        {
            return;
        }

        // WPF terminates the process for an empty non-null list; reject it instead.
        throw new ArgumentException($"The number of elements in this collection should equal '{_indices.Count}'.", "glyphOffsets");
    }

    /// <summary>Evaluates WPF's short-circuit validation path before producing argument diagnostics.</summary>
    /// <param name="advances">The advance list.</param>
    /// <param name="offsets">The offset list.</param>
    /// <returns>Whether the glyph lists meet the initial contract.</returns>
    private bool HasValidGlyphLists(IList<double> advances, IList<Point> offsets) =>
        _typeface is not null && _indices is not null && advances is not null && _renderingSize >= 0 &&
        _indices.Count > 0 && _indices.Count <= ushort.MaxValue && advances.Count == _indices.Count && HasValidOffsets(offsets);

    /// <summary>Evaluates the offset portion of WPF's short-circuit validation path.</summary>
    /// <param name="offsets">The offset list.</param>
    /// <returns>Whether offsets are absent or have one entry per glyph.</returns>
    private bool HasValidOffsets(IList<Point> offsets) => offsets is null || (offsets.Count != 0 && offsets.Count == _indices.Count);

    /// <summary>Rejects the unsupported combination of direction and orientation.</summary>
    private void ValidateOrientation()
    {
        if (!_isSideways || IsLeftToRight)
        {
            return;
        }

        throw new ArgumentException("Sideways right to left text is not supported.");
    }

    /// <summary>Validates the optional character, cluster and caret lists in WPF order.</summary>
    private void ValidateTextLists()
    {
        ValidateClusterMap();
        if (_caretStops is null || _caretStops.Count == 0)
        {
            return;
        }

        var count = GetTextCharacterCount() + 1;
        if (_caretStops.Count == count)
        {
            return;
        }

        throw new ArgumentException($"The number of elements in this collection should equal '{count}'.", "caretStops");
    }

    /// <summary>Reads the live caret list to determine whether hit testing is possible.</summary>
    /// <returns>Whether any caret stop is available, or no caret constraints were supplied.</returns>
    private bool HasCaretStop()
    {
        if (_caretStops is null || _caretStops.Count == 0)
        {
            return true;
        }

        foreach (var caret in _caretStops)
        {
            if (caret)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Validates character-to-glyph mapping when characters are present.</summary>
    private void ValidateClusterMap()
    {
        if (_characters is null || _characters.Count == 0)
        {
            return;
        }

        if (_clusterMap is null || _clusterMap.Count == 0)
        {
            if (_characters.Count != _indices.Count)
            {
                throw new ArgumentException($"The number of elements in this collection should equal '{_indices.Count}'.", ClusterMapParameter);
            }

            return;
        }

        if (_clusterMap.Count != _characters.Count)
        {
            throw new ArgumentException($"The number of elements in this collection should equal '{_characters.Count}'.", ClusterMapParameter);
        }

        ValidateClusterEntries();
    }

    /// <summary>Validates the origin, ordering and bounds of a populated cluster map.</summary>
    private void ValidateClusterEntries()
    {
        if (_clusterMap[0] != 0)
        {
            throw new ArgumentException("The first element in the cluster map must equal zero.", ClusterMapParameter);
        }

        for (var i = 1; i < _clusterMap.Count; i++)
        {
            if (_clusterMap[i] < _clusterMap[i - 1])
            {
                throw new ArgumentException("A cluster map entry must be greater than or equal to a previous entry.", ClusterMapParameter);
            }

            if (_clusterMap[i] >= _indices.Count)
            {
                throw new ArgumentException("A cluster map entry must point to a valid glyph indices element.", ClusterMapParameter);
            }
        }
    }

    /// <summary>Gets the character count used to validate caret stops.</summary>
    /// <returns>The count of the first populated character list, cluster map or glyph list.</returns>
    private int GetTextCharacterCount()
    {
        if (_characters is not null && _characters.Count != 0)
        {
            return _characters.Count;
        }

        return _clusterMap is not null && _clusterMap.Count != 0 ? _clusterMap.Count : _indices.Count;
    }

    /// <summary>Checks that initialization is active.</summary>
    private void CheckInitializing()
    {
        if (_initializing)
        {
            return;
        }

        throw new InvalidOperationException("The object is not being initialized.");
    }

    /// <summary>Checks that initialization has succeeded.</summary>
    private void CheckInitialized()
    {
        if (_initialized)
        {
            return;
        }

        throw new InvalidOperationException("The operation fails because the object is not fully initialized.");
    }
}
