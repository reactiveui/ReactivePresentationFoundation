// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes text with a font face and brush.</summary>
/// <remarks>
/// With no registered measurer, or with one that provides glyphs, the sizes, the ink metrics, the drawing and the geometries come from the
/// lines of the managed text formatter, as in WPF, when the typefaces resolve to font files (a glyph provider shapes every typeface); the
/// lines and the commands that draw them are kept until a property changes. With another registered measurer, an RPF seam for hosts and
/// tests without glyphs, the measurer decides the layout and the drawing, and <see cref="Extent"/> and the overhangs still come from the
/// formatter lines when the typefaces resolve to font files (otherwise the overhangs are zero and <see cref="Extent"/> equals
/// <see cref="Height"/>). Without a font file and without a glyph provider, single-style text is recorded as one text command that the
/// renderer lays out.
/// </remarks>
public partial class FormattedText
{
    /// <summary>The per-character styles.</summary>
    private readonly Style[] _styles;

    /// <summary>The style shared by every character that has not been restyled.</summary>
    private Style _baseStyle;

    /// <summary>The per-line width limits, if any.</summary>
    private double[]? _maxTextWidths;

    /// <summary>The cached layout.</summary>
    private Layout? _layout;

    /// <summary>The measurer the cached layout was produced with.</summary>
    private ITextMeasurer? _layoutMeasurer;

    /// <summary>The cached minimum width.</summary>
    private double? _minWidth;

    /// <summary>The flow direction.</summary>
    private FlowDirection _flowDirection;

    /// <summary>The text trimming.</summary>
    private TextTrimming _trimming = TextTrimming.WordEllipsis;

    /// <summary>The maximum text width.</summary>
    private double _maxTextWidth;

    /// <summary>The maximum text height.</summary>
    private double _maxTextHeight = double.MaxValue;

    /// <summary>The maximum line count.</summary>
    private int _maxLineCount = int.MaxValue;

    /// <summary>The line height.</summary>
    private double _lineHeight;

    /// <summary>The display scale.</summary>
    private double _pixelsPerDip = 1;

    /// <summary>The metrics mode of the text.</summary>
    private TextFormattingMode _formattingMode;

    /// <summary>Initializes a new instance of the <see cref = "FormattedText"/> class.</summary>
    /// <param name = "textToFormat">The textToFormat value.</param>
    /// <param name = "culture">The culture value.</param>
    /// <param name = "flowDirection">The flowDirection value.</param>
    /// <param name = "typeface">The typeface value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "foreground">The foreground value.</param>
    public FormattedText(string textToFormat, Globalization.CultureInfo culture, FlowDirection flowDirection, Typeface typeface, double fontSize, Brush foreground)
    {
        ArgumentNullException.ThrowIfNull(textToFormat);
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(typeface);
        ArgumentNullException.ThrowIfNull(foreground);
        ValidateFontSize(fontSize);
        ValidateFlowDirection(flowDirection);

        Text = textToFormat;
        Culture = culture;
        _flowDirection = flowDirection;
        Typeface = typeface;
        FontSize = fontSize;
        Foreground = foreground;
        _baseStyle = new(typeface, fontSize, culture, null, foreground, null);
        _styles = new Style[textToFormat.Length];
        Array.Fill(_styles, _baseStyle);
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="pixelsPerDip">The pixels-per-device-independent-pixel scale.</param>
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        double pixelsPerDip)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground)
    {
        ValidatePixelsPerDip(pixelsPerDip);
        _pixelsPerDip = pixelsPerDip;
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="numberSubstitution">The number substitution.</param>
    /// <param name="pixelsPerDip">The pixels-per-device-independent-pixel scale.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "Exact WPF constructor signature.")]
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        double pixelsPerDip)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground, pixelsPerDip)
    {
        SetNumberSubstitutionIfAny(numberSubstitution);
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="numberSubstitution">The number substitution.</param>
    /// <param name="textFormattingMode">The text formatting mode.</param>
    /// <param name="pixelsPerDip">The pixels-per-device-independent-pixel scale.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "Exact WPF constructor signature.")]
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        TextFormattingMode textFormattingMode,
        double pixelsPerDip)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground, numberSubstitution, pixelsPerDip)
    {
        SetFormattingMode(textFormattingMode);
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="numberSubstitution">The number substitution.</param>
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        NumberSubstitution numberSubstitution)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground)
    {
        SetNumberSubstitutionIfAny(numberSubstitution);
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="numberSubstitution">The number substitution.</param>
    /// <param name="textFormattingMode">The text formatting mode.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "Exact WPF constructor signature.")]
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        TextFormattingMode textFormattingMode)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground, numberSubstitution)
    {
        SetFormattingMode(textFormattingMode);
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; }

    /// <summary>Gets the culture.</summary>
    public Globalization.CultureInfo Culture { get; }

    /// <summary>Gets or sets the flow direction.</summary>
    public FlowDirection FlowDirection
    {
        get => _flowDirection;
        set
        {
            ValidateFlowDirection(value);
            _flowDirection = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets the font face.</summary>
    public Typeface Typeface { get; }

    /// <summary>Gets the font size.</summary>
    public double FontSize { get; }

    /// <summary>Gets the foreground.</summary>
    public Brush Foreground { get; }

    /// <summary>Gets or sets the alignment of text within the column.</summary>
    public TextAlignment TextAlignment
    {
        get;
        set
        {
            field = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets the line height, where zero is the default height.</summary>
    public double LineHeight
    {
        get => _lineHeight;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _lineHeight = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets the maximum text width, where zero is unlimited.</summary>
    public double MaxTextWidth
    {
        get => _maxTextWidth;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxTextWidth = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets the maximum height of the text column.</summary>
    public double MaxTextHeight
    {
        get => _maxTextHeight;
        set
        {
            if (value <= 0 || double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _maxTextHeight = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets the maximum number of lines.</summary>
    public int MaxLineCount
    {
        get => _maxLineCount;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _maxLineCount = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets how omitted text is indicated.</summary>
    public TextTrimming Trimming
    {
        get => _trimming;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ComponentModel.InvalidEnumArgumentException(nameof(value), (int)value, typeof(TextTrimming));
            }

            _trimming = value;
            InvalidateLayout();
        }
    }

    /// <summary>Gets or sets the display scale.</summary>
    public double PixelsPerDip
    {
        get => _pixelsPerDip;
        set
        {
            // The glyph runs of the lines carry the scale, so the kept lines are formatted again.
            _pixelsPerDip = value;
            ReleaseLines();
            ApplyFormattingMode();
        }
    }

    /// <summary>Gets the measured width, excluding trailing whitespace on wrapped lines.</summary>
    public double Width => GetFullFormatterMetrics()?.Width ?? GetLayout().Width;

    /// <summary>Gets the width including trailing whitespace.</summary>
    public double WidthIncludingTrailingWhitespace => GetFullFormatterMetrics()?.WidthIncludingTrailingWhitespace ?? GetLayout().WidthIncludingTrailingWhitespace;

    /// <summary>Gets the measured height.</summary>
    public double Height => GetFullFormatterMetrics()?.Height ?? GetLayout().Height;

    /// <summary>Gets the distance from the top of the first line to the bottom of the last line.</summary>
    public double Extent => GetFormatterMetrics()?.Extent ?? GetLayout().Height;

    /// <summary>Gets the distance from the line's top to its baseline.</summary>
    public double Baseline => GetFullFormatterMetrics()?.Baseline ?? GetLayout().Baseline;

    /// <summary>Gets the distance from the bottom of the last line to the extent bottom.</summary>
    public double OverhangAfter => GetFormatterMetrics()?.OverhangAfter ?? 0;

    /// <summary>Gets the leading overhang of the lines.</summary>
    public double OverhangLeading => GetFormatterMetrics()?.OverhangLeading ?? 0;

    /// <summary>Gets the trailing overhang of the lines.</summary>
    public double OverhangTrailing => GetFormatterMetrics()?.OverhangTrailing ?? 0;

    /// <summary>Gets the minimum line width that can be used without breaking any word.</summary>
    public double MinWidth
    {
        get
        {
            if (GetFormatterMinWidth() is { } formatterWidth)
            {
                return formatterWidth;
            }

            _ = GetLayout();
            return _minWidth ??= MeasureLongestWord();
        }
    }

    /// <summary>Sets the maximum width applied to each line in turn; the last entry repeats.</summary>
    /// <param name="maxTextWidths">The widths.</param>
    public void SetMaxTextWidths(double[] maxTextWidths)
    {
        if (maxTextWidths is null || maxTextWidths.Length == 0)
        {
            throw new ArgumentNullException(nameof(maxTextWidths));
        }

        _maxTextWidths = maxTextWidths;
        InvalidateLayout();
    }

    /// <summary>Gets a copy of the per-line maximum widths.</summary>
    /// <returns>The widths, or null.</returns>
    public double[] GetMaxTextWidths() => _maxTextWidths is null ? null! : (double[])_maxTextWidths.Clone();

    /// <summary>Sets the foreground brush of the whole text.</summary>
    /// <param name="foregroundBrush">The brush.</param>
    public void SetForegroundBrush(Brush foregroundBrush) => SetForegroundBrush(foregroundBrush, 0, Text.Length);

    /// <summary>Sets the foreground brush of a character range.</summary>
    /// <param name="foregroundBrush">The brush.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetForegroundBrush(Brush foregroundBrush, int startIndex, int count) =>
        Restyle(startIndex, count, style => style with { Foreground = foregroundBrush });

    /// <summary>Sets the font family of the whole text.</summary>
    /// <param name="fontFamily">The family.</param>
    public void SetFontFamily(FontFamily fontFamily) => SetFontFamily(fontFamily, 0, Text.Length);

    /// <summary>Sets the font family of a character range.</summary>
    /// <param name="fontFamily">The family.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontFamily(FontFamily fontFamily, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);
        Restyle(startIndex, count, style => style with { Face = new(fontFamily, style.Face.Style, style.Face.Weight, style.Face.Stretch) });
    }

    /// <summary>Sets the font family of the whole text.</summary>
    /// <param name="fontFamily">The family name.</param>
    public void SetFontFamily(string fontFamily) => SetFontFamily(fontFamily, 0, Text.Length);

    /// <summary>Sets the font family of a character range.</summary>
    /// <param name="fontFamily">The family name.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontFamily(string fontFamily, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);
        SetFontFamily(new FontFamily(fontFamily), startIndex, count);
    }

    /// <summary>Sets the font size of the whole text.</summary>
    /// <param name="emSize">The size.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "Exact WPF parameter name.")]
    public void SetFontSize(double emSize) => SetFontSize(emSize, 0, Text.Length);

    /// <summary>Sets the font size of a character range.</summary>
    /// <param name="emSize">The size.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "Exact WPF parameter name.")]
    public void SetFontSize(double emSize, int startIndex, int count)
    {
        ValidateFontSize(emSize);
        Restyle(startIndex, count, style => style with { Size = emSize });
    }

    /// <summary>Sets the culture of the whole text.</summary>
    /// <param name="culture">The culture.</param>
    public void SetCulture(Globalization.CultureInfo culture) => SetCulture(culture, 0, Text.Length);

    /// <summary>Sets the culture of a character range.</summary>
    /// <param name="culture">The culture.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetCulture(Globalization.CultureInfo culture, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(culture);
        Restyle(startIndex, count, style => style with { Culture = culture });
    }

    /// <summary>Sets the number substitution of the whole text.</summary>
    /// <param name="numberSubstitution">The substitution.</param>
    public void SetNumberSubstitution(NumberSubstitution numberSubstitution) => SetNumberSubstitution(numberSubstitution, 0, Text.Length);

    /// <summary>Sets the number substitution of a character range.</summary>
    /// <param name="numberSubstitution">The substitution.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetNumberSubstitution(NumberSubstitution numberSubstitution, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(numberSubstitution);
        var wasPlain = AllStylesAreBase();
        Restyle(startIndex, count, style => style with { Numbers = numberSubstitution });
        AdoptWholeTextStyle(wasPlain && startIndex == 0 && count == Text.Length);
    }

    /// <summary>Sets the font weight of the whole text.</summary>
    /// <param name="weight">The weight.</param>
    public void SetFontWeight(FontWeight weight) => SetFontWeight(weight, 0, Text.Length);

    /// <summary>Sets the font weight of a character range.</summary>
    /// <param name="weight">The weight.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontWeight(FontWeight weight, int startIndex, int count) =>
        Restyle(startIndex, count, style => style with { Face = new(style.Face.FontFamily, style.Face.Style, weight, style.Face.Stretch) });

    /// <summary>Sets the font style of the whole text.</summary>
    /// <param name="style">The style.</param>
    public void SetFontStyle(FontStyle style) => SetFontStyle(style, 0, Text.Length);

    /// <summary>Sets the font style of a character range.</summary>
    /// <param name="style">The style.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontStyle(FontStyle style, int startIndex, int count) =>
        Restyle(startIndex, count, current => current with { Face = new(current.Face.FontFamily, style, current.Face.Weight, current.Face.Stretch) });

    /// <summary>Sets the font stretch of the whole text.</summary>
    /// <param name="stretch">The stretch.</param>
    public void SetFontStretch(FontStretch stretch) => SetFontStretch(stretch, 0, Text.Length);

    /// <summary>Sets the font stretch of a character range.</summary>
    /// <param name="stretch">The stretch.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontStretch(FontStretch stretch, int startIndex, int count) =>
        Restyle(startIndex, count, style => style with { Face = new(style.Face.FontFamily, style.Face.Style, style.Face.Weight, stretch) });

    /// <summary>Sets the typeface of the whole text.</summary>
    /// <param name="typeface">The typeface.</param>
    public void SetFontTypeface(Typeface typeface) => SetFontTypeface(typeface, 0, Text.Length);

    /// <summary>Sets the typeface of a character range.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetFontTypeface(Typeface typeface, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(typeface);
        Restyle(startIndex, count, style => style with { Face = typeface });
    }

    /// <summary>Sets the text decorations of the whole text.</summary>
    /// <param name="textDecorations">The decorations.</param>
    public void SetTextDecorations(TextDecorationCollection textDecorations) => SetTextDecorations(textDecorations, 0, Text.Length);

    /// <summary>Sets the text decorations of a character range.</summary>
    /// <param name="textDecorations">The decorations.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    public void SetTextDecorations(TextDecorationCollection textDecorations, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(textDecorations);
        Restyle(startIndex, count, style => style with { Decorations = textDecorations });
    }

    /// <summary>Builds the geometry of the glyphs, underlines and strikethroughs.</summary>
    /// <param name="origin">The top-left origin of the geometry.</param>
    /// <returns>The combined geometry, or <see cref="Geometry.Empty"/>.</returns>
    public Geometry BuildGeometry(Point origin) => BuildLineGeometry(origin) ?? CreateGlyphGeometry(origin);

    /// <summary>Builds a highlight geometry for the whole text.</summary>
    /// <param name="origin">The origin of the highlight region.</param>
    /// <returns>The geometry surrounding the text, or null when empty.</returns>
    public Geometry BuildHighlightGeometry(Point origin) => BuildHighlightGeometry(origin, 0, Text.Length);

    /// <summary>Builds a highlight geometry for a character range.</summary>
    /// <param name="origin">The origin of the highlight region.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    /// <returns>The geometry surrounding the range, or null when empty.</returns>
    public Geometry BuildHighlightGeometry(Point origin, int startIndex, int count)
    {
        ValidateRange(startIndex, count);
        return TryBuildLineHighlight(origin, startIndex, count, out var lines) ? lines! : CreateHighlightGeometry(origin, startIndex, count)!;
    }

    /// <summary>Validates a font size.</summary>
    /// <param name="fontSize">The size.</param>
    private static void ValidateFontSize(double fontSize)
    {
        if (double.IsFinite(fontSize) && fontSize > 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(fontSize));
    }

    /// <summary>Validates a flow direction.</summary>
    /// <param name="flowDirection">The direction.</param>
    private static void ValidateFlowDirection(FlowDirection flowDirection)
    {
        if (Enum.IsDefined(flowDirection))
        {
            return;
        }

        throw new ComponentModel.InvalidEnumArgumentException(nameof(flowDirection), (int)flowDirection, typeof(FlowDirection));
    }

    /// <summary>Validates a display scale.</summary>
    /// <param name="pixelsPerDip">The display scale.</param>
    private static void ValidatePixelsPerDip(double pixelsPerDip)
    {
        if (pixelsPerDip > 0 && double.IsFinite(pixelsPerDip))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(pixelsPerDip));
    }

    /// <summary>Applies a number substitution when one was supplied.</summary>
    /// <param name="numberSubstitution">The substitution.</param>
    private void SetNumberSubstitutionIfAny(NumberSubstitution? numberSubstitution)
    {
        if (numberSubstitution is null)
        {
            return;
        }

        SetNumberSubstitution(numberSubstitution);
    }

    /// <summary>Validates a character range.</summary>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    private void ValidateRange(int startIndex, int count)
    {
        var startValid = startIndex >= 0 && startIndex <= Text.Length;
        if (startValid && count >= 0 && count <= Text.Length - startIndex)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(startValid ? nameof(count) : nameof(startIndex));
    }

    /// <summary>Replaces the style of every character in a range.</summary>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    /// <param name="change">Produces the new style.</param>
    private void Restyle(int startIndex, int count, Func<Style, Style> change)
    {
        ValidateRange(startIndex, count);
        Style? previousOld = null;
        Style? replacement = null;
        for (var index = startIndex; index < startIndex + count; index++)
        {
            var old = _styles[index];
            if (!ReferenceEquals(old, previousOld))
            {
                previousOld = old;
                replacement = change(old);
            }

            _styles[index] = replacement!;
        }

        InvalidateLayout();
    }

    /// <summary>Discards the cached layout.</summary>
    private void InvalidateLayout()
    {
        _layout = null;
        _minWidth = null;
        _formatterMetricsKnown = false;
        _formatterMinWidth = null;
        _levelsResolved = false;
        ReleaseLines();
    }
}
