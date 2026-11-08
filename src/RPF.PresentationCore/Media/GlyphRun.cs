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

    /// <summary>The ratio of sideways ascent to the full character cell height.</summary>
    private const double SidewaysAscentRatio = 0.5;

    /// <summary>The tolerance used by WPF to identify blank glyph metrics.</summary>
    private const double InkMetricsEpsilon = 0.0000001;

    /// <summary>The scaling factor used for WPF's ink-bounds inflation.</summary>
    private const double InkInflationDivisor = 7.0;

    /// <summary>The font face being initialized.</summary>
    private GlyphTypeface _typeface;

    /// <summary>The glyph indices being initialized.</summary>
    private IList<ushort> _indices;

    /// <summary>The glyph advance widths.</summary>
    private IList<double> _advances;

    /// <summary>The optional glyph offsets.</summary>
    private IList<Point> _offsets;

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

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class.</summary>
    [SuppressMessage("Style", "SST2310", Justification = "WPF retains this obsolete constructor for compatibility.")]
    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphRun"/> class.</summary>
    /// <param name="pixelsPerDip">The display scale.</param>
    public GlyphRun(float pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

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
            return field;
        }

        set
        {
            CheckInitializing();
            field = value;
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
            return field;
        }

        set
        {
            CheckInitializing();
            field = value;
        }
    }

    /// <summary>Gets or sets the device font for which the glyph run is optimized.</summary>
    public string DeviceFontName
    {
        get
        {
            CheckInitialized();
            return field;
        }

        set
        {
            CheckInitializing();
            field = value;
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
        ArgumentOutOfRangeException.ThrowIfEqual(_renderingSize, double.NaN, "renderingEmSize");
        ArgumentOutOfRangeException.ThrowIfNegative(_renderingSize, "renderingEmSize");
        ArgumentNullException.ThrowIfNull(_typeface, "glyphTypeface");
        ArgumentNullException.ThrowIfNull(_indices, GlyphIndicesParameter);
        if (_indices.Count == 0)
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

        if (offsets is not null && offsets.Count != _indices.Count)
        {
            // WPF terminates the process for an empty non-null list; reject it instead.
            throw new ArgumentException($"The number of elements in this collection should equal '{_indices.Count}'.", "glyphOffsets");
        }

        _advances = advances;
        _offsets = offsets;

        // WPF leaves initialization before checking the combination of direction and orientation.
        _initializing = false;
        if (_isSideways && !IsLeftToRight)
        {
            throw new ArgumentException("Sideways right to left text is not supported.");
        }

        _initialized = true;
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
