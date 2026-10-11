// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/FormattedText.cs.
using System.Runtime.InteropServices;
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace System.Windows.Media;

/// <content>Metrics computed from the lines of the managed text formatter, as WPF computes them.</content>
public partial class FormattedText
{
    /// <summary>The widest paragraph the formatter accepts.</summary>
    private const double MaximumParagraphWidth = 0x3FFFFFFE * (1.0 / 300);

    /// <summary>The hinting size of the run properties of the text, which WPF fixes at 12 whatever the font size is; nothing reads it.</summary>
    private const double DefaultHintingEmSize = 12;

    /// <summary>The empty decorations that runs without decorations report, frozen so that texts on every thread can read them.</summary>
    private static readonly TextDecorationCollection NoDecorations = Frozen(new TextDecorationCollection());

    /// <summary>The empty effects that runs report, frozen so that texts on every thread can read them.</summary>
    private static readonly TextEffectCollection NoEffects = Frozen(new TextEffectCollection());

    /// <summary>The metrics of the formatter lines, or null when they are not available.</summary>
    private FormatterMetrics? _formatterMetrics;

    /// <summary>The measurer the formatter metrics were produced with.</summary>
    private ITextMeasurer? _formatterMeasurer;

    /// <summary>Whether the formatter metrics were computed for the current state.</summary>
    private bool _formatterMetricsKnown;

    /// <summary>The minimum width from the formatter, or null when it was not computed.</summary>
    private double? _formatterMinWidth;

    /// <summary>Gets a value indicating whether the registered measurer leaves the shaping to the formatter, so that the formatter lines describe the text.</summary>
    private static bool MeasurerAllowsFormatter => TextServices.Measurer is null or ITextGlyphProvider;

    /// <summary>Gets a value indicating whether a glyph-providing measurer is registered and the text is drawn from the formatter lines.</summary>
    private bool DrawsFormatterLines => !PrefersMeasurerLayout && TextServices.Measurer is ITextGlyphProvider;

    /// <summary>Freezes a shared empty collection.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="collection">The collection.</param>
    /// <returns>The frozen collection.</returns>
    private static T Frozen<T>(T collection)
        where T : Freezable
    {
        collection.Freeze();
        return collection;
    }

    /// <summary>Gets the metrics of the formatter lines when they describe the whole layout: no measurer is registered, or the text is drawn from them.</summary>
    /// <returns>The metrics, or null when the registered measurer determines the layout.</returns>
    private FormatterMetrics? GetFullFormatterMetrics() => TextServices.Measurer is null || DrawsFormatterLines ? GetFormatterMetrics() : null;

    /// <summary>Gets the metrics of the formatter lines when the formatter can shape the text.</summary>
    /// <returns>The metrics, or null when the registered measurer cannot be replaced by the formatter or a typeface has no font.</returns>
    private FormatterMetrics? GetFormatterMetrics()
    {
        var measurer = TextServices.Measurer;
        if (_formatterMetricsKnown && ReferenceEquals(_formatterMeasurer, measurer))
        {
            return _formatterMetrics;
        }

        _formatterMeasurer = measurer;
        _formatterMetricsKnown = true;
        _formatterMinWidth = null;
        ReleaseLines();
        _formatterMetrics = CanUseFormatter() ? TryComputeFormatterMetrics() : null;
        return _formatterMetrics;
    }

    /// <summary>Checks that the formatter can produce the lines of this text.</summary>
    /// <returns>Whether the typefaces allow the formatter: a glyph provider shapes every typeface, any other measurer or none needs a font file for each.</returns>
    private bool CanUseFormatter()
    {
        if ((ShapingOptions.HasDirectionOrFeatures && !IsLeftToRightAsResolved()) || Text.Length == 0)
        {
            return false;
        }

        if (TextServices.Measurer is ITextGlyphProvider)
        {
            return true;
        }

        Style? previous = null;
        for (var index = 0; index < _styles.Length; index++)
        {
            var style = _styles[index];
            if (ReferenceEquals(style, previous))
            {
                continue;
            }

            previous = style;
            if (!TextFaceResolver.TryResolve(style.Face, out _))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Formats the lines and measures them, or reports that the formatter cannot.</summary>
    /// <returns>The metrics, or null.</returns>
    private FormatterMetrics? TryComputeFormatterMetrics()
    {
        try
        {
            return ComputeFormatterMetrics();
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Computes the metrics of the lines the way <c>FormattedText.DrawAndCalculateMetrics</c> does, and keeps the lines for drawing.</summary>
    /// <returns>The metrics.</returns>
    private FormatterMetrics ComputeFormatterMetrics()
    {
        var metrics = new FormatterMetrics();
        var lines = FormatLines();
        _lines = lines;
        if (lines.Count == 0)
        {
            return metrics;
        }

        var left = double.MaxValue;
        var top = double.MaxValue;
        var right = double.MinValue;
        var bottom = double.MinValue;
        var lineStartOfLongestLine = double.MaxValue;
        double y = 0;
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var lineBottom = y + line.Height + line.OverhangAfter;
            left = Math.Min(left, line.Start + line.OverhangLeading);
            right = Math.Max(right, line.Start + line.Width - line.OverhangTrailing);
            bottom = Math.Max(bottom, lineBottom);
            top = Math.Min(top, lineBottom - line.Extent);
            metrics.OverhangAfter = line.OverhangAfter;
            metrics.Height += line.Height;
            metrics.Width = Math.Max(metrics.Width, line.Width);
            metrics.WidthIncludingTrailingWhitespace = Math.Max(metrics.WidthIncludingTrailingWhitespace, line.WidthIncludingTrailingWhitespace);
            lineStartOfLongestLine = Math.Min(lineStartOfLongestLine, line.Start);
            if (index == 0)
            {
                metrics.Baseline = line.Baseline;
            }

            y += line.Height;
        }

        metrics.Extent = bottom - top;
        metrics.OverhangLeading = left - lineStartOfLongestLine;
        metrics.OverhangTrailing = metrics.Width - (right - lineStartOfLongestLine);
        return metrics;
    }

    /// <summary>Checks whether the forced direction is the one the formatter resolves anyway.</summary>
    /// <remarks>That is left to right, without features, in a left-to-right paragraph of text without right-to-left characters.</remarks>
    /// <returns>Whether the formatter lines describe the text as the forced direction would.</returns>
    private bool IsLeftToRightAsResolved() =>
        ShapingOptions.IsRightToLeft == false && string.IsNullOrEmpty(ShapingOptions.Features) && _flowDirection == FlowDirection.LeftToRight && !Bidi.RequiresAnalysis(Text, rightToLeft: false);

    /// <summary>Gets the minimum width from the formatter.</summary>
    /// <returns>The width, or null when the formatter does not describe the text.</returns>
    private double? GetFormatterMinWidth()
    {
        if (GetFullFormatterMetrics() is null)
        {
            return null;
        }

        if (_formatterMinWidth is { } known)
        {
            return known;
        }

        try
        {
            using var formatter = TextFormatter.Create(_formattingMode);
            var source = new FormatterSource(this);
            _formatterMinWidth = formatter.FormatMinMaxParagraphWidth(source, 0, CreateParagraph(source)).MinWidth;
        }
        catch (NotSupportedException)
        {
            return null;
        }

        return _formatterMinWidth;
    }

    /// <summary>Creates the paragraph properties of the text.</summary>
    /// <param name="source">The text source.</param>
    /// <returns>The properties.</returns>
    private FormatterParagraph CreateParagraph(FormatterSource source) =>
        new(_flowDirection, TextAlignment, _lineHeight, source.GetProperties(StyleAt(0)));

    /// <summary>Gets the paragraph width of a line.</summary>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The width, where zero is unlimited.</returns>
    private double GetParagraphWidth(int lineIndex) => Math.Min(GetLimit(lineIndex), MaximumParagraphWidth);

    /// <summary>Formats the lines of the text as the line enumerator of WPF does, trimming where the text is cut.</summary>
    /// <returns>The lines; the caller disposes them.</returns>
    private List<TextLine> FormatLines()
    {
        List<TextLine> lines = [];
        if (Text.Length == 0)
        {
            return lines;
        }

        using var formatter = TextFormatter.Create(_formattingMode);
        var source = new FormatterSource(this);
        var cursor = new LineCursor(formatter, source, CreateParagraph(source));
        var current = FormatTrimmedLine(cursor, 0, null);
        if (current.Height > _maxTextHeight)
        {
            current.Dispose();
            return lines;
        }

        while (true)
        {
            var next = FormatFollowingLine(cursor, ref current);
            lines.Add(current);
            if (next is null)
            {
                return lines;
            }

            cursor.TotalHeight += current.Height;
            cursor.Position += current.Length;
            cursor.Index++;
            cursor.PreviousBreak = current.GetTextLineBreak();
            current = next;
        }
    }

    /// <summary>Formats the line after a line when it fits, and otherwise formats the line again without wrapping so that it ends with an ellipsis.</summary>
    /// <param name="cursor">The position in the text.</param>
    /// <param name="current">The line at the cursor; replaced by its trimmed version when the next line does not fit.</param>
    /// <returns>The next line, or null when there is none or it does not fit.</returns>
    private TextLine? FormatFollowingLine(LineCursor cursor, ref TextLine current)
    {
        if (cursor.Position + current.Length >= Text.Length)
        {
            return null;
        }

        if (cursor.Index + 1 < _maxLineCount)
        {
            var next = FormatTrimmedLine(cursor, cursor.Position + current.Length, current.GetTextLineBreak(), cursor.Index + 1);
            if (cursor.TotalHeight + current.Height + next.Height <= _maxTextHeight)
            {
                return next;
            }

            next.Dispose();
        }

        if (_trimming == TextTrimming.None || current.HasCollapsed)
        {
            return null;
        }

        current.Dispose();
        cursor.Paragraph.SetWrapping(TextWrapping.NoWrap);
        current = FormatTrimmedLine(cursor, cursor.Position, cursor.PreviousBreak);
        cursor.Paragraph.SetWrapping(TextWrapping.WrapWithOverflow);
        return null;
    }

    /// <summary>Formats a line and collapses it with an ellipsis when it overflows.</summary>
    /// <param name="cursor">The position in the text and the formatting state.</param>
    /// <param name="position">The first character of the line.</param>
    /// <param name="previousBreak">The break of the previous line.</param>
    /// <param name="lineIndex">The index of the line, or a negative number for the line at the cursor.</param>
    /// <returns>The line.</returns>
    private TextLine FormatTrimmedLine(LineCursor cursor, int position, TextLineBreak? previousBreak, int lineIndex = -1)
    {
        var width = GetParagraphWidth(lineIndex < 0 ? cursor.Index : lineIndex);
        var source = cursor.Source;
        var line = cursor.Formatter.FormatLine(source, position, width, cursor.Paragraph, previousBreak);
        if (_trimming == TextTrimming.None || !line.HasOverflowed || line.Length == 0)
        {
            return line;
        }

        var properties = source.GetProperties(StyleAt(Math.Min(position + line.Length - 1, Text.Length - 1)));
        TextCollapsingProperties ellipsis = _trimming == TextTrimming.CharacterEllipsis
            ? new TextTrailingCharacterEllipsis(width, properties)
            : new TextTrailingWordEllipsis(width, properties);
        var collapsed = line.Collapse(ellipsis);
        if (ReferenceEquals(collapsed, line))
        {
            return line;
        }

        line.Dispose();
        return collapsed;
    }

    /// <summary>The metrics of the formatter lines.</summary>
    private sealed class FormatterMetrics
    {
        /// <summary>Gets or sets the height of all lines.</summary>
        internal double Height { get; set; }

        /// <summary>Gets or sets the baseline of the first line.</summary>
        internal double Baseline { get; set; }

        /// <summary>Gets or sets the width of the longest line.</summary>
        internal double Width { get; set; }

        /// <summary>Gets or sets the width of the longest line including trailing whitespace.</summary>
        internal double WidthIncludingTrailingWhitespace { get; set; }

        /// <summary>Gets or sets the height of the ink box.</summary>
        internal double Extent { get; set; }

        /// <summary>Gets or sets the overhang of the ink below the last line.</summary>
        internal double OverhangAfter { get; set; }

        /// <summary>Gets or sets the overhang of the ink before the text.</summary>
        internal double OverhangLeading { get; set; }

        /// <summary>Gets or sets the overhang of the ink after the text.</summary>
        internal double OverhangTrailing { get; set; }
    }

    /// <summary>The run properties of one style of the text.</summary>
    /// <param name="style">The style.</param>
    private sealed class FormatterRunProperties(Style style) : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface => style.Face;

        /// <inheritdoc/>
        public override double FontRenderingEmSize => style.Size;

        /// <inheritdoc/>
        public override double FontHintingEmSize => DefaultHintingEmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => style.Decorations ?? NoDecorations;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => style.Foreground!;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override Globalization.CultureInfo CultureInfo => style.Culture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => NoEffects;

        /// <inheritdoc/>
        public override NumberSubstitution NumberSubstitution => style.Numbers!;
    }

    /// <summary>The paragraph properties of a formatted text.</summary>
    /// <param name="flowDirection">The flow direction.</param>
    /// <param name="alignment">The alignment.</param>
    /// <param name="lineHeight">The line height.</param>
    /// <param name="defaults">The properties of the first character.</param>
    private sealed class FormatterParagraph(FlowDirection flowDirection, TextAlignment alignment, double lineHeight, TextRunProperties defaults) : TextParagraphProperties
    {
        /// <summary>The wrapping.</summary>
        private TextWrapping _wrapping;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => flowDirection;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => alignment;

        /// <inheritdoc/>
        public override double LineHeight => lineHeight;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => false;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => defaults;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => _wrapping;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;

        /// <summary>Sets the wrapping, as <c>GenericTextParagraphProperties.SetTextWrapping</c> does.</summary>
        /// <param name="wrapping">The wrapping.</param>
        internal void SetWrapping(TextWrapping wrapping) => _wrapping = wrapping;
    }

    /// <summary>The text source that serves the runs of the text, one for each stretch of identical style.</summary>
    private sealed class FormatterSource : TextSource
    {
        /// <summary>The text.</summary>
        private readonly FormattedText _owner;

        /// <summary>The run properties of each style.</summary>
        private readonly Dictionary<Style, FormatterRunProperties> _properties = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Initializes a new instance of the <see cref="FormatterSource"/> class.</summary>
        /// <param name="owner">The formatted text.</param>
        internal FormatterSource(FormattedText owner)
        {
            _owner = owner;
            PixelsPerDip = owner._pixelsPerDip;
        }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            if (textSourceCharacterIndex >= _owner.Text.Length)
            {
                return new TextEndOfParagraph(1);
            }

            var style = _owner._styles[textSourceCharacterIndex];
            var end = textSourceCharacterIndex + 1;
            while (end < _owner._styles.Length && ReferenceEquals(_owner._styles[end], style))
            {
                end++;
            }

            return new TextCharacters(_owner.Text, textSourceCharacterIndex, end - textSourceCharacterIndex, GetProperties(style));
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
        {
            if (textSourceCharacterIndexLimit <= 0)
            {
                return new(0, new(null, CharacterBufferRange.Empty));
            }

            var style = _owner._styles[textSourceCharacterIndexLimit - 1];
            var start = textSourceCharacterIndexLimit - 1;
            while (start > 0 && ReferenceEquals(_owner._styles[start - 1], style))
            {
                start--;
            }

            var range = new CharacterBufferRange(_owner.Text, start, textSourceCharacterIndexLimit - start);
            return new(range.Length, new(style.Culture, range));
        }

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => throw new NotSupportedException();

        /// <summary>Gets the run properties of a style.</summary>
        /// <param name="style">The style.</param>
        /// <returns>The properties, created once for each style.</returns>
        internal FormatterRunProperties GetProperties(Style style)
        {
            ref var properties = ref CollectionsMarshal.GetValueRefOrAddDefault(_properties, style, out _);
            properties ??= new(style);
            properties.PixelsPerDip = PixelsPerDip;
            return properties;
        }
    }

    /// <summary>The position in the text and the state of the formatting of its lines.</summary>
    private sealed class LineCursor
    {
        /// <summary>Initializes a new instance of the <see cref="LineCursor"/> class.</summary>
        /// <param name="formatter">The formatter.</param>
        /// <param name="source">The text source.</param>
        /// <param name="paragraph">The paragraph properties.</param>
        internal LineCursor(TextFormatter formatter, FormatterSource source, FormatterParagraph paragraph)
        {
            Formatter = formatter;
            Source = source;
            Paragraph = paragraph;
        }

        /// <summary>Gets the formatter.</summary>
        internal TextFormatter Formatter { get; }

        /// <summary>Gets the text source.</summary>
        internal FormatterSource Source { get; }

        /// <summary>Gets the paragraph properties.</summary>
        internal FormatterParagraph Paragraph { get; }

        /// <summary>Gets or sets the first character of the current line.</summary>
        internal int Position { get; set; }

        /// <summary>Gets or sets the index of the current line.</summary>
        internal int Index { get; set; }

        /// <summary>Gets or sets the height of the lines before the current line.</summary>
        internal double TotalHeight { get; set; }

        /// <summary>Gets or sets the break of the line before the current line.</summary>
        internal TextLineBreak? PreviousBreak { get; set; }
    }
}
