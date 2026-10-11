// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.Utility;

#nullable disable annotations

namespace System.Windows.Documents;

/// <summary>Renders a run of glyphs described by a font URI, indices and a Unicode string.</summary>
public sealed class Glyphs : FrameworkElement, IUriContext
{
    /// <summary>Identifies the <see cref="Fill"/> dependency property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill),
        typeof(Brush),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None, OnFillChanged));

    /// <summary>Identifies the <see cref="Indices"/> dependency property.</summary>
    public static readonly DependencyProperty IndicesProperty = DependencyProperty.Register(
        nameof(Indices),
        typeof(string),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(string.Empty, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="UnicodeString"/> dependency property.</summary>
    public static readonly DependencyProperty UnicodeStringProperty = DependencyProperty.Register(
        nameof(UnicodeString),
        typeof(string),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(string.Empty, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="CaretStops"/> dependency property.</summary>
    public static readonly DependencyProperty CaretStopsProperty = DependencyProperty.Register(
        nameof(CaretStops),
        typeof(string),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="FontRenderingEmSize"/> dependency property.</summary>
    public static readonly DependencyProperty FontRenderingEmSizeProperty = DependencyProperty.Register(
        nameof(FontRenderingEmSize),
        typeof(double),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(0.0, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="OriginX"/> dependency property.</summary>
    public static readonly DependencyProperty OriginXProperty = DependencyProperty.Register(
        nameof(OriginX),
        typeof(double),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(double.NaN, MeasureAndRender, OnOriginChanged));

    /// <summary>Identifies the <see cref="OriginY"/> dependency property.</summary>
    public static readonly DependencyProperty OriginYProperty = DependencyProperty.Register(
        nameof(OriginY),
        typeof(double),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(double.NaN, MeasureAndRender, OnOriginChanged));

    /// <summary>Identifies the <see cref="FontUri"/> dependency property.</summary>
    public static readonly DependencyProperty FontUriProperty = DependencyProperty.Register(
        nameof(FontUri),
        typeof(Uri),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(null, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="StyleSimulations"/> dependency property.</summary>
    public static readonly DependencyProperty StyleSimulationsProperty = DependencyProperty.Register(
        nameof(StyleSimulations),
        typeof(StyleSimulations),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(StyleSimulations.None, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="IsSideways"/> dependency property.</summary>
    public static readonly DependencyProperty IsSidewaysProperty = DependencyProperty.Register(
        nameof(IsSideways),
        typeof(bool),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(false, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="BidiLevel"/> dependency property.</summary>
    public static readonly DependencyProperty BidiLevelProperty = DependencyProperty.Register(
        nameof(BidiLevel),
        typeof(int),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(0, MeasureAndRender, OnRunPropertyChanged));

    /// <summary>Identifies the <see cref="DeviceFontName"/> dependency property.</summary>
    public static readonly DependencyProperty DeviceFontNameProperty = DependencyProperty.Register(
        nameof(DeviceFontName),
        typeof(string),
        typeof(Glyphs),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnRunPropertyChanged));

    /// <summary>The scale from hundredths of an em to em units.</summary>
    private const double EmMultiplier = 100.0;

    /// <summary>The metadata options shared by most properties.</summary>
    private const FrameworkPropertyMetadataOptions MeasureAndRender = FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender;

    /// <summary>The parsed run data, or null when it must be rebuilt.</summary>
    private RunData _data;

    /// <summary>The cached glyph run.</summary>
    private GlyphRun _glyphRun;

    /// <summary>The computed origin of the glyph run.</summary>
    private Point _origin;

    /// <summary>Gets or sets the brush used to fill the glyphs.</summary>
    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>Gets or sets the glyph indices specification.</summary>
    public string Indices
    {
        get => (string)GetValue(IndicesProperty);
        set => SetValue(IndicesProperty, value);
    }

    /// <summary>Gets or sets the Unicode string.</summary>
    public string UnicodeString
    {
        get => (string)GetValue(UnicodeStringProperty);
        set => SetValue(UnicodeStringProperty, value);
    }

    /// <summary>Gets or sets the caret stops as a string of hexadecimal digits.</summary>
    public string CaretStops
    {
        get => (string)GetValue(CaretStopsProperty);
        set => SetValue(CaretStopsProperty, value);
    }

    /// <summary>Gets or sets the rendering em size.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    public double FontRenderingEmSize
    {
        get => (double)GetValue(FontRenderingEmSizeProperty);
        set => SetValue(FontRenderingEmSizeProperty, value);
    }

    /// <summary>Gets or sets the horizontal origin.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double OriginX
    {
        get => (double)GetValue(OriginXProperty);
        set => SetValue(OriginXProperty, value);
    }

    /// <summary>Gets or sets the vertical origin.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double OriginY
    {
        get => (double)GetValue(OriginYProperty);
        set => SetValue(OriginYProperty, value);
    }

    /// <summary>Gets or sets the font URI.</summary>
    public Uri FontUri
    {
        get => (Uri)GetValue(FontUriProperty);
        set => SetValue(FontUriProperty, value);
    }

    /// <summary>Gets or sets the style simulations.</summary>
    public StyleSimulations StyleSimulations
    {
        get => (StyleSimulations)GetValue(StyleSimulationsProperty);
        set => SetValue(StyleSimulationsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether glyphs are rotated and use vertical metrics.</summary>
    public bool IsSideways
    {
        get => (bool)GetValue(IsSidewaysProperty);
        set => SetValue(IsSidewaysProperty, value);
    }

    /// <summary>Gets or sets the bidirectional level.</summary>
    public int BidiLevel
    {
        get => (int)GetValue(BidiLevelProperty);
        set => SetValue(BidiLevelProperty, value);
    }

    /// <summary>Gets or sets the device font name.</summary>
    public string DeviceFontName
    {
        get => (string)GetValue(DeviceFontNameProperty);
        set => SetValue(DeviceFontNameProperty, value);
    }

    /// <inheritdoc/>
    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <summary>Creates a glyph run from the properties of this element.</summary>
    /// <returns>The glyph run, or null when no font URI is set.</returns>
    public GlyphRun ToGlyphRun()
    {
        ComputeGlyphRun();
        return _glyphRun;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _ = base.ArrangeOverride(finalSize);
        _ = _glyphRun?.ComputeInkBoundingBox();
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (_data is null || _glyphRun is null)
        {
            return;
        }

        drawingContext.PushGuidelineSet(new(null, [_origin.Y]));
        try
        {
            drawingContext.DrawGlyphRun(Fill, _glyphRun);
        }
        finally
        {
            drawingContext.Pop();
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        ComputeGlyphRun();
        if (_glyphRun is null)
        {
            return default;
        }

        var box = _glyphRun.ComputeAlignmentBox();
        box.Offset(_origin.X, _origin.Y);
        return new(Math.Max(0, box.Right), Math.Max(0, box.Bottom));
    }

    /// <summary>Counts the caret stops required for a run.</summary>
    /// <param name="data">The run data.</param>
    /// <param name="glyphCount">The glyph count.</param>
    /// <returns>The caret stop count.</returns>
    private static int CountCaretStops(RunData data, int glyphCount)
    {
        if (data.HasCharacters)
        {
            return data.CharacterCount + 1;
        }

        return (data.ClusterMapLength > 0 ? data.ClusterMapLength : glyphCount) + 1;
    }

    /// <summary>Invalidates the visual when the fill changes.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change arguments.</param>
    private static void OnFillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((UIElement)d).InvalidateVisual();

    /// <summary>Discards the parsed data when a run property changes.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change arguments.</param>
    private static void OnRunPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var glyphs = (Glyphs)d;
        glyphs._data = null;
        glyphs._glyphRun = null;
    }

    /// <summary>Discards the positioned run when an origin changes.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change arguments.</param>
    private static void OnOriginChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Glyphs)d)._glyphRun = null;

    /// <summary>Builds the glyph run and origin when needed.</summary>
    private void ComputeGlyphRun()
    {
        if (_data is null)
        {
            _glyphRun = null;
            _data = ParseRunData();
        }
        else if (_glyphRun is not null)
        {
            return;
        }

        if (_data is null)
        {
            return;
        }

        var leftToRight = (BidiLevel & 1) == 0;
        var hasX = !double.IsNaN(OriginX);
        var hasY = !double.IsNaN(OriginY);
        if (hasX && hasY && leftToRight)
        {
            _origin = new(OriginX, OriginY);
            _glyphRun = _data.CreateRun(_origin, Language);
            return;
        }

        var box = _data.CreateRun(default, Language).ComputeAlignmentBox();
        var x = leftToRight ? 0 : box.Width;
        _origin = new(hasX ? OriginX : x, hasY ? OriginY : -box.Y);
        _glyphRun = _data.CreateRun(_origin, Language);
    }

    /// <summary>Parses the glyph properties into run data.</summary>
    /// <returns>The run data, or null when no font URI is set.</returns>
    private RunData ParseRunData()
    {
        var uri = FontUri;
        if (uri is null)
        {
            return null;
        }

        var unicode = UnicodeString;
        if (string.IsNullOrEmpty(unicode) && string.IsNullOrEmpty(Indices))
        {
            throw new ArgumentException("Glyphs Indices and UnicodeString properties cannot both be empty.");
        }

        if (!uri.IsAbsoluteUri)
        {
            uri = BindUriHelper.GetResolvedUri(BaseUriHelper.GetBaseUri(this), uri);
        }

        // Inside an XPS package the font must come from the same package.
        XpsLoadingContext.EnforcePackageRelativeUri(BaseUriHelper.GetBaseUri(this), uri);

        var typeface = new GlyphTypeface(uri, StyleSimulations);
        var parser = new GlyphsParser(typeface, unicode, IsSideways);
        parser.Parse(Indices);

        var glyphs = parser.Glyphs;
        var data = new RunData(typeface, glyphs.Count, string.IsNullOrEmpty(unicode) ? null : unicode.ToCharArray(), parser.ClusterMap)
        {
            DeviceFontName = DeviceFontName,
            Sideways = IsSideways,
            BidiLevel = BidiLevel,
            EmSize = FontRenderingEmSize,
            PixelsPerDip = (float)VisualTreeHelper.GetDpi(this).PixelsPerDip,
        };
        data.SetCaretStops(GlyphsParser.ParseCaretStops(CaretStops, CountCaretStops(data, glyphs.Count)));
        var scale = data.EmSize / EmMultiplier;
        for (var i = 0; i < glyphs.Count; i++)
        {
            var glyph = glyphs[i];
            data.GlyphIndices[i] = glyph.GlyphIndex;
            data.Advances[i] = glyph.Advance * scale;
            if (glyph.OffsetX != 0 || glyph.OffsetY != 0)
            {
                data.SetOffset(i, glyph.OffsetX * scale, glyph.OffsetY * scale);
            }
        }

        return data;
    }

    /// <summary>Holds the parsed values needed to create a glyph run.</summary>
    private sealed class RunData
    {
        /// <summary>The font face.</summary>
        private readonly GlyphTypeface _typeface;

        /// <summary>The characters, or null.</summary>
        private readonly char[] _characters;

        /// <summary>The cluster map, or null.</summary>
        private readonly ushort[] _clusterMap;

        /// <summary>The offsets, or null when all are zero.</summary>
        private Point[] _offsets;

        /// <summary>The caret stops, or null.</summary>
        private bool[] _caretStops;

        /// <summary>Initializes a new instance of the <see cref="RunData"/> class.</summary>
        /// <param name="typeface">The font face.</param>
        /// <param name="glyphCount">The glyph count.</param>
        /// <param name="characters">The characters, or null.</param>
        /// <param name="clusterMap">The cluster map, or null.</param>
        internal RunData(GlyphTypeface typeface, int glyphCount, char[] characters, ushort[] clusterMap)
        {
            _typeface = typeface;
            _characters = characters;
            _clusterMap = clusterMap;
            GlyphIndices = new ushort[glyphCount];
            Advances = new double[glyphCount];
        }

        /// <summary>Gets a value indicating whether the run has characters.</summary>
        internal bool HasCharacters => _characters is not null;

        /// <summary>Gets the number of characters.</summary>
        internal int CharacterCount => _characters?.Length ?? 0;

        /// <summary>Gets the cluster map length.</summary>
        internal int ClusterMapLength => _clusterMap?.Length ?? 0;

        /// <summary>Gets the glyph indices.</summary>
        internal ushort[] GlyphIndices { get; }

        /// <summary>Gets the advances.</summary>
        internal double[] Advances { get; }

        /// <summary>Gets or sets the device font name.</summary>
        internal string DeviceFontName { get; set; }

        /// <summary>Gets or sets a value indicating whether glyphs are sideways.</summary>
        internal bool Sideways { get; set; }

        /// <summary>Gets or sets the bidi level.</summary>
        internal int BidiLevel { get; set; }

        /// <summary>Gets or sets the em size.</summary>
        internal double EmSize { get; set; }

        /// <summary>Gets or sets the pixels per DIP.</summary>
        internal float PixelsPerDip { get; set; }

        /// <summary>Sets the caret stops.</summary>
        /// <param name="stops">The stops; empty means none.</param>
        internal void SetCaretStops(bool[] stops) => _caretStops = stops.Length == 0 ? null : stops;

        /// <summary>Sets the offset of a glyph.</summary>
        /// <param name="index">The glyph index.</param>
        /// <param name="x">The horizontal offset.</param>
        /// <param name="y">The vertical offset.</param>
        internal void SetOffset(int index, double x, double y)
        {
            _offsets ??= new Point[GlyphIndices.Length];
            _offsets[index] = new(x, y);
        }

        /// <summary>Creates a glyph run at an origin.</summary>
        /// <param name="origin">The baseline origin.</param>
        /// <param name="language">The run language.</param>
        /// <returns>The glyph run.</returns>
        internal GlyphRun CreateRun(Point origin, XmlLanguage language) =>
            new(_typeface, BidiLevel, Sideways, EmSize, PixelsPerDip, GlyphIndices, origin, Advances, _offsets, _characters, DeviceFontName, _clusterMap, _caretStops, language);
    }
}
