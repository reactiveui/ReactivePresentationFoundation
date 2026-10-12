// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides RichTextBox.</summary>
public partial class RichTextBox
{
    /// <summary>Stores the latest reusable document geometry.</summary>
    private RichLayout? _cachedLayout;

    /// <summary>Stores the document that produced the reusable geometry.</summary>
    private Documents.FlowDocument? _cachedLayoutDocument;

    /// <summary>Stores the measurement service that produced the reusable geometry.</summary>
    private ITextMeasurer? _cachedLayoutMeasurer;

    /// <summary>Stores the inputs captured before building reusable geometry.</summary>
    private RichLayoutKey _cachedLayoutKey;

    /// <summary>Stores the measured state of hosted inline visuals.</summary>
    private List<RichInlineMeasureState>? _cachedInlineMeasureStates;

    /// <summary>Provides BuildLayout.</summary>
    /// <param name = "width">The width value.</param>
    /// <returns>The operation result.</returns>
    private RichLayout BuildLayout(double width)
    {
        var document = Document;
        var measurer = TextServices.Measurer;
        RichLayoutKey key = new(
            document.LayoutGeneration,
            BitConverter.DoubleToInt64Bits(width),
            document.FontFamily,
            BitConverter.DoubleToInt64Bits(document.FontSize),
            document.FontWeight,
            document.FontStyle,
            document.FontStretch);
        if (_cachedLayout is { } cached && CanReuseLayout(document, measurer, key))
        {
            return cached;
        }

        // Capture the inputs before callbacks can mutate the document or measurement service.
        var layout = new RichLayoutBuilder(document, width).Build();
        if (document.HasActiveMutation || key.Generation != document.LayoutGeneration)
        {
            return layout;
        }

        List<RichInlineMeasureState>? inlineStates = null;
        foreach (var glyph in layout.Glyphs)
        {
            if (glyph.Element is Documents.InlineUIContainer { Child: { } child })
            {
                inlineStates ??= [];
                inlineStates.Add(new(child, BitConverter.DoubleToInt64Bits(child.DesiredSize.Width), BitConverter.DoubleToInt64Bits(child.DesiredSize.Height)));
            }
        }

        _cachedLayoutDocument = document;
        _cachedLayoutMeasurer = measurer;
        _cachedLayoutKey = key;
        _cachedInlineMeasureStates = inlineStates;
        _cachedLayout = layout;
        return layout;
    }

    /// <summary>Checks whether retained geometry matches stable document and measurement inputs.</summary>
    /// <param name="document">The document being queried.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="key">The inputs captured before layout callbacks.</param>
    /// <returns>Whether the retained geometry can be reused.</returns>
    private bool CanReuseLayout(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key) =>
        !document.HasActiveMutation && ReferenceEquals(document, _cachedLayoutDocument) && ReferenceEquals(measurer, _cachedLayoutMeasurer)
        && key == _cachedLayoutKey && AreInlineMeasurementsCurrent();

    /// <summary>Discards geometry when a measure pass must observe mutable inputs.</summary>
    private void InvalidateRichLayout()
    {
        _cachedLayout = null;
        _cachedLayoutDocument = null;
        _cachedLayoutMeasurer = null;
        _cachedInlineMeasureStates = null;
    }

    /// <summary>Checks whether hosted visuals still have their measured dimensions.</summary>
    /// <returns>Whether the retained inline measurements remain valid.</returns>
    private bool AreInlineMeasurementsCurrent()
    {
        if (_cachedInlineMeasureStates is not { } states)
        {
            return true;
        }

        foreach (var state in states)
        {
            if (!state.Child.IsMeasureValid || BitConverter.DoubleToInt64Bits(state.Child.DesiredSize.Width) != state.WidthBits
                || BitConverter.DoubleToInt64Bits(state.Child.DesiredSize.Height) != state.HeightBits)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures document layout inputs independently of mutable services.</summary>
    /// <param name="Generation">The document content and formatting generation.</param>
    /// <param name="WidthBits">The available width bits.</param>
    /// <param name="FontFamily">The inherited font family.</param>
    /// <param name="FontSizeBits">The inherited font size bits.</param>
    /// <param name="FontWeight">The inherited font weight.</param>
    /// <param name="FontStyle">The inherited font style.</param>
    /// <param name="FontStretch">The inherited font stretch.</param>
    private readonly record struct RichLayoutKey(long Generation, long WidthBits, FontFamily FontFamily, long FontSizeBits, FontWeight FontWeight, FontStyle FontStyle, FontStretch FontStretch);

    /// <summary>Captures the desired dimensions of an inline visual.</summary>
    /// <param name="Child">The measured visual.</param>
    /// <param name="WidthBits">The desired width bits.</param>
    /// <param name="HeightBits">The desired height bits.</param>
    private readonly record struct RichInlineMeasureState(UIElement Child, long WidthBits, long HeightBits);

    /// <summary>Provides RichLayoutBuilder.</summary>
    private sealed class RichLayoutBuilder
    {
        /// <summary>Stores document.</summary>
        private readonly Documents.FlowDocument _document;

        /// <summary>Stores width.</summary>
        private readonly double _width;

        /// <summary>Stores glyphs.</summary>
        private readonly List<RichGlyph> _glyphs = [];

        /// <summary>Stores chunks.</summary>
        private readonly List<RichChunk> _chunks = [];

        /// <summary>Stores x.</summary>
        private double _x;

        /// <summary>Stores y.</summary>
        private double _y;

        /// <summary>Stores lineHeight.</summary>
        private double _lineHeight;

        /// <summary>Stores maximum.</summary>
        private double _maximum;

        /// <summary>Stores glyphLineStart.</summary>
        private int _glyphLineStart;

        /// <summary>Stores chunkLineStart.</summary>
        private int _chunkLineStart;

        /// <summary>Stores the current visual line identity.</summary>
        private int _lineOrdinal;

        /// <summary>Stores alignment.</summary>
        private TextAlignment _alignment;

        /// <summary>Initializes a new instance of the <see cref = "RichLayoutBuilder"/> class.</summary>
        /// <param name = "document">The document value.</param>
        /// <param name = "width">The width value.</param>
        internal RichLayoutBuilder(Documents.FlowDocument document, double width)
        {
            _document = document;
            _width = width;
            _lineHeight = document.FontSize * RichLineHeightRatio;
        }

        /// <summary>Provides Build.</summary>
        /// <returns>The operation result.</returns>
        internal RichLayout Build()
        {
            var segments = _document.GetSegments();
            for (var index = 0; index < segments.Count; index++)
            {
                var segment = segments[index];
                _alignment = segment.Paragraph.TextAlignment;
                AppendSegment(segment, index == segments.Count - 1 && segment.IsParagraphBreak);
            }

            AlignLine(false);
            return new(_glyphs, _chunks, new(_x + GetLineShift(), _y), _lineHeight, Math.Max(_maximum, _x));
        }

        /// <summary>Finds the first text element after a word.</summary>
        /// <param name="text">The text.</param>
        /// <param name="boundaries">The text element boundaries.</param>
        /// <param name="index">The word's first boundary.</param>
        /// <returns>The boundary after the word.</returns>
        private static int FindWordEnd(string text, int[] boundaries, int index)
        {
            index++;
            while (index < boundaries.Length)
            {
                var end = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
                if (string.IsNullOrWhiteSpace(text[boundaries[index]..end]))
                {
                    break;
                }

                index++;
            }

            return index;
        }

        /// <summary>Recognizes a paragraph or line break.</summary>
        /// <param name="text">The text element.</param>
        /// <returns>Whether the element ends the line.</returns>
        private static bool IsBreak(string text) => text is "\r\n" or "\r" or "\n";

        /// <summary>Provides AlignLine.</summary>
        /// <param name = "justify">The justify value.</param>
        private void AlignLine(bool justify)
        {
            var shift = GetLineShift();
            var spacing = GetJustificationSpacing(justify);
            var extra = 0.0;
            for (var index = _glyphLineStart; index < _glyphs.Count; index++)
            {
                var glyph = _glyphs[index];
                _glyphs[index] = glyph with
                {
                    X = glyph.X + shift + extra,
                    Height = _lineHeight,
                    Width = glyph.Width + (string.IsNullOrWhiteSpace(glyph.Text) ? spacing : 0),
                };
                if (string.IsNullOrWhiteSpace(glyph.Text) && glyph.Text.Length > 0)
                {
                    extra += spacing;
                }
            }

            extra = 0;
            for (var index = _chunkLineStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                _chunks[index] = chunk with
                {
                    X = chunk.X + shift + extra,
                    Height = _lineHeight
                };
                if (string.IsNullOrWhiteSpace(chunk.Text))
                {
                    extra += spacing;
                }
            }
        }

        /// <summary>Provides AppendLongToken.</summary>
        /// <param name = "text">The text value.</param>
        /// <param name = "start">The start value.</param>
        /// <param name = "element">The element value.</param>
        /// <param name = "face">The face value.</param>
        private void AppendLongToken(string text, int start, Documents.TextElement element, Typeface face)
        {
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(text);
            var first = 0;
            for (var index = 1; index <= boundaries.Length; index++)
            {
                var end = index < boundaries.Length ? boundaries[index] : text.Length;
                var fragment = text[boundaries[first]..end];
                if (index > first + 1 && TextServices.MeasureFormatted(fragment, element.FontSize, face).Width > _width)
                {
                    var split = boundaries[index - 1];
                    AppendToken(text[boundaries[first]..split], start + boundaries[first], element, face, false);
                    FinishLine(true);
                    first = index - 1;
                }
            }

            AppendToken(text[boundaries[first]..], start + boundaries[first], element, face, false);
        }

        /// <summary>Provides AppendSegment.</summary>
        /// <param name = "segment">The segment value.</param>
        /// <param name="terminalParagraph">Whether this is the document's terminal paragraph break.</param>
        private void AppendSegment(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph)
        {
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(segment.Text);
            var face = new Typeface(segment.Element.FontFamily, segment.Element.FontStyle, segment.Element.FontWeight, segment.Element.FontStretch);
            var index = 0;
            while (index < boundaries.Length)
            {
                var start = boundaries[index];
                var next = index + 1 < boundaries.Length ? boundaries[index + 1] : segment.Text.Length;
                var first = segment.Text[start..next];
                if (IsBreak(first))
                {
                    _glyphs.Add(new(segment.Start + start, first.Length, string.Empty, _x, _y, 1, _lineHeight, segment.Element, face, _lineOrdinal, false));
                    if (!terminalParagraph)
                    {
                        FinishLine(false);
                    }

                    index++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(first))
                {
                    index = FindWordEnd(segment.Text, boundaries, index);
                    next = index < boundaries.Length ? boundaries[index] : segment.Text.Length;
                }
                else
                {
                    index++;
                }

                AppendToken(segment.Text[start..next], segment.Start + start, segment.Element, face, true);
            }
        }

        /// <summary>Provides AppendToken.</summary>
        /// <param name = "text">The text value.</param>
        /// <param name = "start">The start value.</param>
        /// <param name = "element">The element value.</param>
        /// <param name = "face">The face value.</param>
        /// <param name = "canSplit">The canSplit value.</param>
        private void AppendToken(string text, int start, Documents.TextElement element, Typeface face, bool canSplit)
        {
            var size = MeasureGlyph(text, element, face, _width);
            if (_x > 0 && _x + size.Width > _width && !string.IsNullOrWhiteSpace(text))
            {
                FinishLine(true);
            }

            if (canSplit && size.Width > _width && text.Length > 1)
            {
                AppendLongToken(text, start, element, face);
                return;
            }

            _lineHeight = Math.Max(_lineHeight, size.Height);
            if (element is Documents.InlineUIContainer)
            {
                _glyphs.Add(new(start, text.Length, text, _x, _y, size.Width, _lineHeight, element, face, _lineOrdinal, false));
            }
            else
            {
                foreach (var cluster in TextServices.ShapeFormatted(text, element.FontSize, face))
                {
                    var glyph = new RichGlyph(
                        start + cluster.Start,
                        cluster.Length,
                        text.Substring(cluster.Start, cluster.Length),
                        _x + cluster.X,
                        _y,
                        cluster.Width,
                        _lineHeight,
                        element,
                        face,
                        _lineOrdinal,
                        cluster.IsRightToLeft);
                    _glyphs.Add(glyph);
                }

                _chunks.Add(new(text, _x, _y, size.Width, _lineHeight, element, face));
            }

            _x += size.Width;
        }

        /// <summary>Provides FinishLine.</summary>
        /// <param name = "justify">The justify value.</param>
        private void FinishLine(bool justify)
        {
            if (justify)
            {
                TrimTrailingWhitespace();
            }

            AlignLine(justify);
            _maximum = Math.Max(_maximum, _x);
            _y += _lineHeight;
            _x = 0;
            _lineHeight = _document.FontSize * RichLineHeightRatio;
            _glyphLineStart = _glyphs.Count;
            _chunkLineStart = _chunks.Count;
            _lineOrdinal++;
        }

        /// <summary>Provides GetJustificationSpacing.</summary>
        /// <param name = "justify">The justify value.</param>
        /// <returns>The operation result.</returns>
        private double GetJustificationSpacing(bool justify)
        {
            if (!justify || _alignment != TextAlignment.Justify || !double.IsFinite(_width))
            {
                return 0;
            }

            var spaces = 0;
            var lastText = GetLastTextGlyphIndex();
            for (var index = _glyphLineStart; index < lastText; index++)
            {
                if (string.IsNullOrWhiteSpace(_glyphs[index].Text) && _glyphs[index].Text.Length > 0)
                {
                    spaces++;
                }
            }

            return spaces == 0 ? 0 : Math.Max(0, _width - _x) / spaces;
        }

        /// <summary>Computes the current line's alignment offset.</summary>
        /// <returns>The horizontal alignment offset.</returns>
        private double GetLineShift()
        {
            return !double.IsFinite(_width) ? 0 : _alignment switch
            {
                TextAlignment.Center => (_width - _x) * HalfLine,
                TextAlignment.Right => _width - _x,
                _ => 0,
            };
        }

        /// <summary>Finds the final non-whitespace glyph on the active line.</summary>
        /// <returns>The glyph index, or the line start for an empty line.</returns>
        private int GetLastTextGlyphIndex()
        {
            for (var index = _glyphs.Count - 1; index >= _glyphLineStart; index--)
            {
                if (!string.IsNullOrWhiteSpace(_glyphs[index].Text))
                {
                    return index;
                }
            }

            return _glyphLineStart;
        }

        /// <summary>Excludes wrapping whitespace from line alignment.</summary>
        private void TrimTrailingWhitespace()
        {
            for (var index = _glyphs.Count - 1; index >= _glyphLineStart; index--)
            {
                var glyph = _glyphs[index];
                if (glyph.Text.Length == 0 || !string.IsNullOrWhiteSpace(glyph.Text))
                {
                    break;
                }

                _x = Math.Max(0, _x - glyph.Width);
            }
        }
    }

    /// <summary>Provides RichGlyph.</summary>
    /// <param name = "Start">The Start value.</param>
    /// <param name = "Length">The Length value.</param>
    /// <param name = "Text">The Text value.</param>
    /// <param name = "X">The X value.</param>
    /// <param name = "Y">The Y value.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name = "Height">The Height value.</param>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "Face">The Face value.</param>
    /// <param name = "LineOrdinal">The visual line identity.</param>
    /// <param name = "IsRightToLeft">The IsRightToLeft value.</param>
    private sealed record RichGlyph(
        int Start,
        int Length,
        string Text,
        double X,
        double Y,
        double Width,
        double Height,
        Documents.TextElement Element,
        Typeface Face,
        int LineOrdinal,
        bool IsRightToLeft);

    /// <summary>Provides RichChunk.</summary>
    /// <param name = "Text">The Text value.</param>
    /// <param name = "X">The X value.</param>
    /// <param name = "Y">The Y value.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name = "Height">The Height value.</param>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "Face">The Face value.</param>
    private sealed record RichChunk(string Text, double X, double Y, double Width, double Height, Documents.TextElement Element, Typeface Face);

    /// <summary>Provides RichLayout.</summary>
    /// <param name = "Glyphs">The Glyphs value.</param>
    /// <param name = "Chunks">The Chunks value.</param>
    /// <param name = "End">The End value.</param>
    /// <param name = "EndHeight">The EndHeight value.</param>
    /// <param name = "Width">The Width value.</param>
    private sealed record RichLayout(List<RichGlyph> Glyphs, List<RichChunk> Chunks, Point End, double EndHeight, double Width);
}
