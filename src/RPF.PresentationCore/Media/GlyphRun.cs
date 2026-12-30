// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Caret hit testing adapted from dotnet/wpf v10.0.13 GlyphRun.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Windows.Markup;
using System.Windows.Media.Converters;
using System.Windows.Media.TextFormatting;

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

    /// <summary>Whether the run was drawn once, so that a further drawing keeps its outlines.</summary>
    private bool _drawn;

    /// <summary>The frozen outlines that every drawing after the first one shares, or null before the second drawing.</summary>
    private Geometry _drawingGeometry;

    /// <summary>The baseline origin.</summary>
    private Point _baselineOrigin;

    /// <summary>The optional run language.</summary>
    private XmlLanguage _language;

    /// <summary>The optional device font name.</summary>
    private string _deviceFontName;

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class with the system display scale.</summary>
    [SuppressMessage("Style", "SST2310", Justification = "WPF retains this obsolete constructor for compatibility.")]
    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun() => _pixelsPerDip = (float)TextDpi.DefaultPixelsPerDip;

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class.</summary>
    /// <param name="pixelsPerDip">The display scale.</param>
    public GlyphRun(float pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class from caller-owned glyph and text lists.</summary>
    /// <remarks>The display scale is the system scale the platform published for the process, or one before a platform did.</remarks>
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
        : this(
            glyphTypeface,
            bidiLevel,
            isSideways,
            renderingEmSize,
            (float)TextDpi.DefaultPixelsPerDip,
            glyphIndices,
            baselineOrigin,
            advanceWidths,
            glyphOffsets,
            characters,
            deviceFontName,
            clusterMap,
            caretStops,
            language)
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

    /// <summary>
    /// Given a character hit, computes the offset from the leading edge of the glyph run
    /// to the leading or trailing edge of a caret stop containing the character hit.
    /// If the glyph run is not hit testable, the distance of 0.0 is returned.
    /// </summary>
    /// <param name="characterHit">Character hit to compute the distance to.</param>
    /// <returns>The offset from the leading edge of the glyph run
    /// to the leading or trailing edge of a caret stop containing the character hit.</returns>
    /// <exception cref="System.ArgumentOutOfRangeException">
    /// The input character hit is outside of the range specified by the glyph run Unicode string.
    /// </exception>
    public double GetDistanceFromCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = GetCaretStopView();
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > GetTextCharacterCount())
        {
            throw new ArgumentOutOfRangeException(nameof(characterHit));
        }

        FindNearestCaretStop(characterHit.FirstCharacterIndex, caretStops, out var caretStopIndex, out var nextStopLength);
        if (caretStopIndex == -1 || (nextStopLength == -1 && characterHit.TrailingLength != 0))
        {
            return 0.0;
        }

        return MeasureCaretCodePoint(characterHit.TrailingLength == 0 ? caretStopIndex : caretStopIndex + nextStopLength);
    }

    /// <summary>
    /// Given an offset from the leading edge of the glyph run, computes the caret character hit
    /// that contains the offset. The out bool IsInside parameter describes whether the character hit
    /// is inside the glyph run. If the hit is outside the glyph run, the character hit represents
    /// the closest caret character hit within the glyph run.
    /// </summary>
    /// <param name="distance">Distance to compute character hit for.</param>
    /// <param name="isInside">isInside is set to true when the character hit
    /// is inside the glyph run, and to false otherwise.</param>
    /// <returns>The character hit that is closest to the input distance.</returns>
    public CharacterHit GetCaretCharacterHitFromDistance(double distance, out bool isInside)
    {
        CheckInitialized();
        var caretStops = GetCaretStopView();
        var (firstIndex, firstAdvance, secondIndex, secondAdvance) = FindCaretStopsAroundDistance(distance, caretStops);
        isInside = false;
        if (firstIndex == -1 && secondIndex == -1)
        {
            return new(caretStops[caretStops.Count - 1] ? caretStops.Count - 1 : 0, 0);
        }

        if (firstIndex == -1)
        {
            return new(secondIndex, 0);
        }

        if (secondIndex == -1)
        {
            return new(firstIndex, caretStops.Count - 1 - firstIndex);
        }

        isInside = true;
        return new(firstIndex, distance <= (firstAdvance + secondAdvance) * SidewaysAscentRatio ? 0 : secondIndex - firstIndex);
    }

    /// <summary>
    /// Computes the next valid caret character hit in the logical direction.
    /// If no further navigation is possible, the returned hit result is the same as input value.
    /// </summary>
    /// <param name="characterHit">The character hit to compute next hit value for.</param>
    /// <returns>The next valid caret character hit in the logical direction, or
    /// the input value if no further navigation is possible.</returns>
    public CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = GetCaretStopView();
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > GetTextCharacterCount())
        {
            throw new ArgumentOutOfRangeException(nameof(characterHit));
        }

        FindNearestCaretStop(
            characterHit.FirstCharacterIndex,
            caretStops,
            out var caretStopIndex,
            out var codePointsUntilNextStop);

        // Not a hit testable run, or no next caret code point.
        if (caretStopIndex == -1 || codePointsUntilNextStop == -1)
        {
            return characterHit;
        }

        // If we are at the leading edge, move to the trailing edge of the same code point.
        if (characterHit.TrailingLength == 0)
        {
            return new(caretStopIndex, codePointsUntilNextStop);
        }

        // If the next caret stop is within the glyph run,
        // move to the trailing edge of it.
        FindNearestCaretStop(
            caretStopIndex + codePointsUntilNextStop,
            caretStops,
            out var nextCaretStopIndex,
            out var nextCodePointsUntilNextStop);

        // See if the next caret stop is within the glyph run.
        // If not, no navigation is possible.
        return nextCodePointsUntilNextStop == -1 ? characterHit : new(nextCaretStopIndex, nextCodePointsUntilNextStop);
    }

    /// <summary>
    /// Computes the previous valid caret character hit in the logical direction.
    /// If no further navigation is possible, the returned hit result is the same as input value.
    /// </summary>
    /// <param name="characterHit">The character hit to compute previous hit value for.</param>
    /// <returns>The previous valid caret character hit in the logical direction, or
    /// the input value if no further navigation is possible.</returns>
    public CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = GetCaretStopView();
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > GetTextCharacterCount())
        {
            throw new ArgumentOutOfRangeException(nameof(characterHit));
        }

        FindNearestCaretStop(
            characterHit.FirstCharacterIndex,
            caretStops,
            out var caretStopIndex,
            out _);

        if (caretStopIndex == -1)
        {
            return characterHit;
        }

        // If we are at the trailing edge, move to the leading edge of the same code point.
        if (characterHit.TrailingLength != 0)
        {
            return new(caretStopIndex, 0);
        }

        // Find the previous caret stop.
        FindNearestCaretStop(
            caretStopIndex - 1,
            caretStops,
            out var previousCaretStopIndex,
            out _);

        // No previous hit, return the original one.
        return previousCaretStopIndex == -1 || previousCaretStopIndex == caretStopIndex ? characterHit : new(previousCaretStopIndex, 0);
    }

    /// <summary>Obtains the combined vector outlines of the glyphs at their baseline positions.</summary>
    /// <returns>A nonzero-fill geometry group, or <see cref="Geometry.Empty"/> when the run has no outlines.</returns>
    /// <remarks>
    /// Upright glyph outlines are those of <see cref="GlyphTypeface.GetGlyphOutline"/>. Sideways TrueType italic simulation uses the rotated design-point shear.
    /// Simple convex contours retain cubic segments. General winding resolution approximates curves at finite precision. Outlines that normalize to empty, such as
    /// degenerate or cancelling contours, add nothing to the geometry.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The glyph run is not fully initialized.</exception>
    public Geometry BuildGeometry()
    {
        const double relativeFlatteningTolerance = 0.01;
        CheckInitialized();
        GeometryGroup accumulatedGeometry = null;
        var accumulatedAdvance = 0.0;
        for (var i = 0; i < _indices.Count; i++)
        {
            var glyphIndex = _indices[i];
            var originX = IsLeftToRight
                ? accumulatedAdvance + GetGeometryGlyphOffset(i).X
                : -accumulatedAdvance - ((_typeface.AdvanceWidths[glyphIndex] * _renderingSize) + GetGeometryGlyphOffset(i).X);
            accumulatedAdvance += _advances[i];
            var originY = -GetGeometryGlyphOffset(i).Y;

            var geometry = _typeface.GetRunGlyphOutline(glyphIndex, _renderingSize, _isSideways);
            if (geometry.IsEmpty())
            {
                continue;
            }

            if (_isSideways)
            {
                var metrics = _typeface.GetInkMetrics(glyphIndex, _renderingSize);
                var verticalOrigin = metrics.Height - metrics.Bottom - metrics.Baseline;
                geometry.Transform = new MatrixTransform(
                    0,
                    -1,
                    1,
                    0,
                    originX + _baselineOrigin.X + verticalOrigin,
                    originY + _baselineOrigin.Y + (metrics.Width * SidewaysAscentRatio));
            }
            else
            {
                geometry.Transform = new TranslateTransform(originX + _baselineOrigin.X, originY + _baselineOrigin.Y);
            }

            var outlinedGeometry = GlyphContour.Normalize(geometry) ?? geometry.GetOutlinedPathGeometry(relativeFlatteningTolerance, ToleranceType.Relative);
            if (outlinedGeometry.IsEmpty())
            {
                // A degenerate or cancelling contour leaves no area; the glyph adds nothing to the run geometry.
                continue;
            }

            accumulatedGeometry ??= new GeometryGroup { FillRule = FillRule.Nonzero };
            accumulatedGeometry.Children.Add(outlinedGeometry);
        }

        return accumulatedGeometry?.IsEmpty() != false ? Geometry.Empty : accumulatedGeometry;
    }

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

    /// <summary>Gets the outlines that a drawing context records for the run.</summary>
    /// <param name="kept">Whether the drawing is kept and replayed, as a formatted text keeps the commands that drew its lines.</param>
    /// <returns>
    /// A fresh geometry of <see cref="BuildGeometry"/> for the first drawing that is not kept; for a kept drawing and every later drawing, one
    /// frozen geometry with the same figures that the drawings share.
    /// </returns>
    /// <remarks>
    /// The glyph data of an initialized run do not change, so a run that is drawn again, such as the run of a <c>Glyphs</c> element of a page that
    /// is drawn again, is kept, as WPF realizes a run once for rendering. A run that is drawn once and not kept keeps nothing. The shared geometry
    /// builds its figures when a consumer first reads them, such as bounds, hit testing or a writer of outlines; a renderer that draws the glyphs
    /// of the run from their outlines does not read them, so recording a run outlines nothing.
    /// </remarks>
    internal Geometry GetDrawingGeometry(bool kept)
    {
        CheckInitialized();
        if (Volatile.Read(ref _drawingGeometry) is { } cached)
        {
            return cached;
        }

        if (!kept && !_drawn)
        {
            _drawn = true;
            return BuildGeometry();
        }

        Geometry shared = StreamGeometry.CreateDeferred(BuildSharedOutlines, this, FillRule.Nonzero);
        return Interlocked.CompareExchange(ref _drawingGeometry, shared, null) ?? shared;
    }

    /// <summary>Builds the figures of the geometry that the drawings of a run share.</summary>
    /// <param name="state">The glyph run.</param>
    /// <returns>The outlines of <see cref="BuildGeometry"/>, with adjacent lines and curves packed by segment type.</returns>
    private static PathGeometry BuildSharedOutlines(object state)
    {
        var geometry = ((GlyphRun)state).BuildGeometry();
        return PackOutlines(geometry) is { } packed ? packed.GetPathGeometry() : geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);
    }

    /// <summary>Writes the vector outlines of <see cref="BuildGeometry"/> into one frozen stream with the same figures and fill rule.</summary>
    /// <param name="geometry">The outlines of the run.</param>
    /// <returns>The frozen stream, or null when the outlines are not plain untransformed line figures.</returns>
    /// <remarks>
    /// Freezing visits every freezable of a graph, and an outlined glyph holds one segment for each edge. Consecutive line segments of a figure
    /// become one polyline segment of the stream, so the shared geometry holds a few freezables for each contour instead of one for each edge.
    /// </remarks>
    private static StreamGeometry PackOutlines(Geometry geometry)
    {
        if (geometry is not GeometryGroup group || !IsIdentity(group) || !CanPack(group))
        {
            return null;
        }

        var stream = new StreamGeometry { FillRule = group.FillRule };
        using (var context = stream.Open())
        {
            var children = group.Children;
            for (var i = 0; i < children.Count; i++)
            {
                var figures = ((PathGeometry)children[i]).Figures;
                for (var j = 0; j < figures.Count; j++)
                {
                    var figure = figures[j];
                    context.BeginFigure(figure.StartPoint, figure.IsFilled, figure.IsClosed);
                    var segments = figure.Segments;
                    for (var k = 0; k < segments.Count; k++)
                    {
                        var segment = segments[k];
                        if (segment is LineSegment line)
                        {
                            context.LineTo(line.Point, line.IsStroked, line.IsSmoothJoin);
                        }
                        else if (segment is PolyLineSegment lines)
                        {
                            context.PolyLineTo(lines.Points, lines.IsStroked, lines.IsSmoothJoin);
                        }
                        else if (segment is BezierSegment curve)
                        {
                            context.BezierTo(curve.Point1, curve.Point2, curve.Point3, curve.IsStroked, curve.IsSmoothJoin);
                        }
                        else
                        {
                            var curves = (PolyBezierSegment)segment;
                            context.PolyBezierTo(curves.Points, curves.IsStroked, curves.IsSmoothJoin);
                        }
                    }
                }
            }
        }

        stream.Freeze();
        return stream;
    }

    /// <summary>Checks that a geometry has no transform or an identity transform.</summary>
    /// <param name="geometry">The checked geometry.</param>
    /// <returns>Whether the geometry places its figures unchanged.</returns>
    private static bool IsIdentity(Geometry geometry) => geometry.Transform is not { } transform || transform.Value.IsIdentity;

    /// <summary>Checks that every child of a group is an untransformed path of lines and cubic segments.</summary>
    /// <param name="group">The outlines of the run.</param>
    /// <returns>Whether <see cref="PackOutlines"/> keeps every figure.</returns>
    private static bool CanPack(GeometryGroup group)
    {
        var children = group.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is not PathGeometry path || !IsIdentity(path))
            {
                return false;
            }

            var figures = path.Figures;
            for (var j = 0; j < figures.Count; j++)
            {
                var segments = figures[j].Segments;
                for (var k = 0; k < segments.Count; k++)
                {
                    if (segments[k] is not (LineSegment or PolyLineSegment or BezierSegment or PolyBezierSegment))
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    /// <summary>Finds a stop at or before the character, falling forward when necessary.</summary>
    /// <param name="characterIndex">The starting character position.</param>
    /// <param name="caretStops">The current caret flags.</param>
    /// <param name="caretStopIndex">The selected stop or minus one.</param>
    /// <param name="codePointsUntilNextStop">The distance to the following stop or minus one.</param>
    private static void FindNearestCaretStop(int characterIndex, CaretStopView caretStops, out int caretStopIndex, out int codePointsUntilNextStop)
    {
        caretStopIndex = -1;
        codePointsUntilNextStop = -1;
        if (characterIndex < 0 || characterIndex >= caretStops.Count)
        {
            return;
        }

        caretStopIndex = FindCaretStop(caretStops, characterIndex, -1);
        if (caretStopIndex == -1)
        {
            caretStopIndex = FindCaretStop(caretStops, characterIndex + 1, 1);
        }

        if (caretStopIndex == -1)
        {
            return;
        }

        var next = FindCaretStop(caretStops, caretStopIndex + 1, 1);
        codePointsUntilNextStop = next == -1 ? -1 : next - caretStopIndex;
    }

    /// <summary>Scans caret flags in a logical direction.</summary>
    /// <param name="caretStops">The caret flags.</param>
    /// <param name="start">The first index to inspect.</param>
    /// <param name="step">The direction of the scan.</param>
    /// <returns>The first valid stop or minus one.</returns>
    private static int FindCaretStop(CaretStopView caretStops, int start, int step)
    {
        for (var i = start; step < 0 ? i >= 0 : i < caretStops.Count; i += step)
        {
            if (caretStops[i])
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Updates the left stop or identifies the first right stop.</summary>
    /// <param name="isStop">Whether this position is a caret stop.</param>
    /// <param name="index">The character index.</param>
    /// <param name="distance">The requested distance.</param>
    /// <param name="advance">The current advance.</param>
    /// <param name="firstIndex">The last stop on the left.</param>
    /// <param name="firstAdvance">Its corresponding advance.</param>
    /// <returns>Whether this is the first right stop.</returns>
    private static bool UpdateCaretStop(bool isStop, int index, double distance, double advance, ref int firstIndex, ref double firstAdvance)
    {
        if (!isStop)
        {
            return false;
        }

        if (!(advance <= distance))
        {
            return true;
        }

        firstIndex = index;
        firstAdvance = advance;
        return false;
    }

    /// <summary>Reads a live geometry offset, treating cleared retained lists as absent.</summary>
    /// <param name="index">The glyph position.</param>
    /// <returns>The current offset or the default origin.</returns>
    private Point GetGeometryGlyphOffset(int index) => _offsets is { Count: > 0 } ? _offsets[index] : default;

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

    /// <summary>Selects explicit caret flags before evaluating the default character count.</summary>
    /// <returns>The current caret view.</returns>
    private CaretStopView GetCaretStopView() => _caretStops is not null && _caretStops.Count != 0 ? new(_caretStops, 0) : new(null, GetTextCharacterCount());

    /// <summary>Finds the caret stops that enclose an advance distance.</summary>
    /// <param name="distance">The requested advance distance.</param>
    /// <param name="caretStops">The current caret flags.</param>
    /// <returns>The enclosing stop indices and their advances.</returns>
    private (int FirstIndex, double FirstAdvance, int SecondIndex, double SecondAdvance) FindCaretStopsAroundDistance(double distance, CaretStopView caretStops)
    {
        var clusterMap = new ClusterMapView(_clusterMap, _clusterMap is null ? GetTextCharacterCount() : 0);
        var firstIndex = -1;
        var firstAdvance = 0.0;
        var currentAdvance = 0.0;
        var clusterStart = 0;
        for (var i = 1; i < caretStops.Count; i++)
        {
            if (i < clusterMap.Count && clusterMap[i] == clusterMap[clusterStart])
            {
                continue;
            }

            var lastGlyph = i < clusterMap.Count ? clusterMap[i] : (ushort)AdvanceWidths.Count;
            var clusterAdvance = SumCaretAdvances(clusterMap[clusterStart], lastGlyph) / (i - clusterStart);
            for (var j = clusterStart; j < i; j++)
            {
                if (UpdateCaretStop(caretStops[j], j, distance, currentAdvance, ref firstIndex, ref firstAdvance))
                {
                    return (firstIndex, firstAdvance, j, currentAdvance);
                }

                currentAdvance += clusterAdvance;
            }

            clusterStart = i;
        }

        var secondIndex = caretStops[caretStops.Count - 1] && currentAdvance > distance ? caretStops.Count - 1 : -1;
        return (firstIndex, firstAdvance, secondIndex, currentAdvance);
    }

    /// <summary>Sums the current advances for a cluster.</summary>
    /// <param name="start">The first glyph index.</param>
    /// <param name="end">The exclusive glyph index.</param>
    /// <returns>The cluster advance.</returns>
    private double SumCaretAdvances(int start, int end)
    {
        var advance = 0.0;
        for (var i = start; i < end; i++)
        {
            advance += _advances[i];
        }

        return advance;
    }

    /// <summary>Measures a character position by dividing each glyph cluster evenly.</summary>
    /// <param name="codePoint">The target character position.</param>
    /// <returns>The distance from the leading edge.</returns>
    private double MeasureCaretCodePoint(int codePoint)
    {
        var map = new ClusterMapView(_clusterMap, _clusterMap is null ? GetTextCharacterCount() : 0);
        var start = 0;
        var distance = 0.0;
        for (var current = 1;; current++)
        {
            if (current < map.Count && map[current] == map[start])
            {
                continue;
            }

            var glyphEnd = current >= map.Count ? _advances.Count : map[current];
            var width = SumCaretAdvances(map[start], glyphEnd);
            if (codePoint < current || current >= map.Count)
            {
                return distance + (width * ((double)(codePoint - start) / (current - start)));
            }

            distance += width;
            start = current;
        }
    }

    /// <summary>Reads live caret flags with WPF's constant-space default.</summary>
    /// <param name="stops">The optional caret flags.</param>
    /// <param name="characterCount">The default character count.</param>
    private readonly struct CaretStopView(IList<bool> stops, int characterCount)
    {
        /// <summary>The explicit flags selected when the view was created.</summary>
        private readonly IList<bool> _stops = stops;

        /// <summary>Gets the number of caret flags.</summary>
        public int Count => _stops?.Count ?? (characterCount + 1);

        /// <summary>Gets the flag at a caret position.</summary>
        /// <param name="index">The caret position.</param>
        /// <returns>The flag or the unconstrained default.</returns>
        public bool this[int index] => _stops?[index] ?? true;
    }

    /// <summary>Reads live clusters with WPF's constant-space one-to-one default.</summary>
    /// <param name="clusters">The optional cluster map.</param>
    /// <param name="characterCount">The default character count.</param>
    private readonly struct ClusterMapView(IList<ushort> clusters, int characterCount)
    {
        /// <summary>Gets the number of character mappings.</summary>
        public int Count => clusters?.Count ?? characterCount;

        /// <summary>Gets the first glyph mapped to a character.</summary>
        /// <param name="index">The character position.</param>
        /// <returns>The cluster glyph or the unchecked one-to-one default.</returns>
        public ushort this[int index] => clusters is null ? (ushort)index : clusters[index];
    }
}
