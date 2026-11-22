// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using TextEffectSnapshot = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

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

    /// <summary>Identifies the newest document layout invocation.</summary>
    private ulong _richLayoutInvocation;

    /// <summary>Provides BuildLayout.</summary>
    /// <param name = "width">The width value.</param>
    /// <returns>The operation result.</returns>
    private RichLayout BuildLayout(double width)
    {
        for (var pass = 0; pass < ScrollResolutionPasses; pass++)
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

            var invocation = ++_richLayoutInvocation;
            bool IsCurrent() => invocation == _richLayoutInvocation && IsRichSourceCurrent(document, key.Generation, measurer);
            var layout = new RichLayoutBuilder(document, width, measurer, IsCurrent).Build();
            if (layout is null || !IsCurrent())
            {
                continue;
            }

            if (document.HasActiveMutation)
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

        throw new InvalidOperationException("The document continuously changed during text layout.");
    }

    /// <summary>Rejects snapshots superseded by document replacement, mutation or a new measuring service.</summary>
    /// <param name="document">The captured document.</param>
    /// <param name="generation">Its captured layout generation.</param>
    /// <param name="measurer">The captured measuring service.</param>
    /// <returns>Whether callbacks may still publish this snapshot.</returns>
    private bool IsRichSourceCurrent(Documents.FlowDocument document, long generation, ITextMeasurer? measurer) =>
        ReferenceEquals(Document, document) && document.LayoutGeneration == generation && ReferenceEquals(TextServices.Measurer, measurer);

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
        _richLayoutInvocation++;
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

        /// <summary>Checks authority after callbacks.</summary>
        private readonly Func<bool> _isCurrent;

        /// <summary>Stores the measuring service captured for this layout.</summary>
        private readonly ITextMeasurer? _measurer;

        /// <summary>Stores the initial document generation.</summary>
        private readonly long _generation;

        /// <summary>Stores glyphs.</summary>
        private readonly List<RichGlyph> _glyphs = [];

        /// <summary>Stores chunks.</summary>
        private readonly List<RichChunk> _chunks = [];

        /// <summary>Captures resources once per effect identity.</summary>
        private TextEffectRenderSupport.TextEffectCapture? _effectCapture;

        /// <summary>Stores x.</summary>
        private double _x;

        /// <summary>Stores the active paragraph identity.</summary>
        private Documents.Paragraph? _paragraph;

        /// <summary>Stores the open list and list-item boxes around the active paragraph.</summary>
        private List<Documents.TextElement> _listPath = [];

        /// <summary>Stores the active line's left edge, including any first-line indentation.</summary>
        private double _lineStart;

        /// <summary>Stores the list ancestors' left inset for every line of the paragraph.</summary>
        private double _paragraphInset;

        /// <summary>Stores the right edge available to the active paragraph.</summary>
        private double _lineLimit;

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
        /// <param name="measurer">The captured measuring service.</param>
        /// <param name="isCurrent">The publication authority check.</param>
        internal RichLayoutBuilder(Documents.FlowDocument document, double width, ITextMeasurer? measurer, Func<bool> isCurrent)
        {
            _document = document;
            _generation = document.LayoutGeneration;
            _measurer = measurer;
            _isCurrent = isCurrent;
            _width = width;
            _lineLimit = width;
            _lineHeight = document.FontSize * RichLineHeightRatio;
        }

        /// <summary>Provides Build.</summary>
        /// <returns>The operation result.</returns>
        internal RichLayout? Build()
        {
            var segments = _document.GetSegments();
            for (var index = 0; index < segments.Count; index++)
            {
                var segment = segments[index];
                if (!ReferenceEquals(_paragraph, segment.Paragraph))
                {
                    _paragraph = segment.Paragraph;
                    MoveToListPath(_paragraph);
                    var insets = GetListInsets(_paragraph);
                    _paragraphInset = insets.Left;
                    _lineLimit = Math.Max(0, _width - insets.Right);
                    _lineStart = _paragraphInset + _paragraph.TextIndent;
                    _x = _lineStart;
                }

                _alignment = segment.Paragraph.TextAlignment;
                AppendSegment(segment, index == segments.Count - 1 && segment.IsParagraphBreak);
                if (!_isCurrent())
                {
                    return null;
                }
            }

            AlignLine(false);
            return new(_glyphs, _chunks, new(_x + GetLineShift(), _y), _lineHeight, GetTrailingListInset(), Math.Max(_maximum, _x), _document, _generation, _measurer);
        }

        /// <summary>Gets the vertical border and padding of a list box.</summary>
        /// <param name="element">The list or list item.</param>
        /// <returns>The explicit top and bottom insets.</returns>
        private static (double Top, double Bottom) VerticalInsets(Documents.TextElement element) => element switch
        {
            Documents.List list => VerticalInsets(list.BorderThickness, list.Padding),
            Documents.ListItem item => VerticalInsets(item.BorderThickness, item.Padding),
            _ => default,
        };

        /// <summary>Adds explicit vertical border and padding values.</summary>
        /// <param name="border">The border thickness.</param>
        /// <param name="padding">The inner padding.</param>
        /// <returns>The top and bottom insets.</returns>
        private static (double Top, double Bottom) VerticalInsets(Thickness border, Thickness padding) =>
            (border.Top + (double.IsNaN(padding.Top) ? 0 : padding.Top), border.Bottom + (double.IsNaN(padding.Bottom) ? 0 : padding.Bottom));

        /// <summary>Gets explicit horizontal box insets from containing lists and list items.</summary>
        /// <param name="paragraph">The paragraph being laid out.</param>
        /// <returns>The combined left and right insets in device-independent units.</returns>
        private static (double Left, double Right) GetListInsets(Documents.Paragraph paragraph)
        {
            if (paragraph.FlowDirection != FlowDirection.LeftToRight)
            {
                return default;
            }

            var left = 0.0;
            var right = 0.0;
            for (var parent = paragraph.Parent; parent is Documents.TextElement element; parent = element.Parent)
            {
                if (element is Documents.List list)
                {
                    var inset = BoxInsets(list.Margin, list.BorderThickness, list.Padding);
                    left += inset.Left;
                    right += inset.Right;
                }
                else if (element is Documents.ListItem item)
                {
                    var inset = BoxInsets(item.Margin, item.BorderThickness, item.Padding);
                    left += inset.Left;
                    right += inset.Right;
                }
            }

            return (left, right);
        }

        /// <summary>Adds finite horizontal margin, border and padding values.</summary>
        /// <param name="margin">The outer margin.</param>
        /// <param name="border">The border thickness.</param>
        /// <param name="padding">The inner padding.</param>
        /// <returns>The combined explicit insets.</returns>
        private static (double Left, double Right) BoxInsets(Thickness margin, Thickness border, Thickness padding) =>
            ((double.IsNaN(margin.Left) ? 0 : margin.Left) + border.Left + (double.IsNaN(padding.Left) ? 0 : padding.Left),
             (double.IsNaN(margin.Right) ? 0 : margin.Right) + border.Right + (double.IsNaN(padding.Right) ? 0 : padding.Right));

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

        /// <summary>Adds a partition edge only when it divides visible leaf content.</summary>
        /// <param name="edges">The local UTF-16 partition edges.</param>
        /// <param name="edge">The absolute effect edge mapped into the leaf.</param>
        /// <param name="text">The leaf's UTF-16 text.</param>
        private static void AddEffectEdge(List<int> edges, long edge, string text)
        {
            if (edge <= 0 || edge >= text.Length)
            {
                return;
            }

            var offset = (int)edge;
            if (text[offset - 1] == '\r' && text[offset] == '\n')
            {
                // A structural CRLF remains one break even when its invisible characters
                // have different effects. Resolve the following visible text at its own CP.
                offset++;
            }

            edges.Add(offset);
        }

        /// <summary>Enters and leaves list boxes before laying out a new paragraph.</summary>
        /// <param name="paragraph">The next paragraph.</param>
        private void MoveToListPath(Documents.Paragraph paragraph)
        {
            List<Documents.TextElement> next = [];
            for (var parent = paragraph.Parent; parent is Documents.TextElement element; parent = element.Parent)
            {
                if (element is Documents.List or Documents.ListItem)
                {
                    next.Add(element);
                }
            }

            next.Reverse();
            var common = 0;
            while (common < _listPath.Count && common < next.Count && ReferenceEquals(_listPath[common], next[common]))
            {
                common++;
            }

            for (var index = _listPath.Count - 1; index >= common; index--)
            {
                _y += VerticalInsets(_listPath[index]).Bottom;
            }

            for (var index = common; index < next.Count; index++)
            {
                _y += VerticalInsets(next[index]).Top;
            }

            _listPath = next;
        }

        /// <summary>Gets the bottom inset after the final paragraph without moving its caret.</summary>
        /// <returns>The remaining explicit bottom inset.</returns>
        private double GetTrailingListInset()
        {
            var inset = 0.0;
            foreach (var element in _listPath)
            {
                inset += VerticalInsets(element).Bottom;
            }

            return inset;
        }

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
                    Height = _lineHeight,
                    LineOriginX = shift,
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
        /// <param name="symbolStart">The token's absolute symbol start.</param>
        /// <param name="effects">The active effects covering the token.</param>
        private void AppendLongToken(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects)
        {
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(text);
            var first = 0;
            for (var index = 1; index <= boundaries.Length; index++)
            {
                var end = index < boundaries.Length ? boundaries[index] : text.Length;
                var fragment = text[boundaries[first]..end];
                var exceedsWidth = index > first + 1 && TextServices.MeasureFormatted(fragment, element.FontSize, face).Width > _lineLimit - _lineStart;
                if (!_isCurrent())
                {
                    return;
                }

                if (exceedsWidth)
                {
                    var split = boundaries[index - 1];
                    AppendToken(text[boundaries[first]..split], start + boundaries[first], element, face, false, symbolStart + boundaries[first], effects);
                    if (!_isCurrent())
                    {
                        return;
                    }

                    FinishLine(true);
                    first = index - 1;
                }
            }

            if (!_isCurrent())
            {
                return;
            }

            AppendToken(text[boundaries[first]..], start + boundaries[first], element, face, false, symbolStart + boundaries[first], effects);
        }

        /// <summary>Provides AppendSegment.</summary>
        /// <param name = "segment">The segment value.</param>
        /// <param name="terminalParagraph">Whether this is the document's terminal paragraph break.</param>
        private void AppendSegment(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph)
        {
            var symbolStart = _document.GetSymbolSnapshot().GetElementOffsets(segment.Element).ContentStart;
            var collection = segment.Element is Documents.Run ? segment.Element.TextEffects : null;
            if (collection is null || collection.Count == 0)
            {
                AppendSegmentRange(segment, terminalParagraph, 0, segment.Text.Length, symbolStart, []);
                return;
            }

            var capture = _effectCapture ??= new();
            capture.Position = symbolStart;
            var range = capture.Capture(collection);
            if (!_isCurrent())
            {
                return;
            }

            AppendEffectPartitions(segment, terminalParagraph, symbolStart, range);
        }

        /// <summary>Partitions the leaf at absolute effect boundaries before lexical shaping.</summary>
        /// <param name="segment">The document segment.</param>
        /// <param name="terminalParagraph">Whether this is the final paragraph break.</param>
        /// <param name="symbolStart">The absolute first content symbol.</param>
        /// <param name="range">The captured leaf effects.</param>
        private void AppendEffectPartitions(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph, int symbolStart, TextEffectRenderSupport.TextEffectRange range)
        {
            List<int> edges = [0, segment.Text.Length];
            foreach (var effect in range.Effects)
            {
                if (effect.End > effect.Start)
                {
                    AddEffectEdge(edges, (long)effect.Start - symbolStart, segment.Text);
                    AddEffectEdge(edges, (long)effect.End - symbolStart, segment.Text);
                }
            }

            edges.Sort();
            for (var index = 1; index < edges.Count && _isCurrent(); index++)
            {
                var start = edges[index - 1];
                var end = edges[index];
                if (end > start)
                {
                    var active = TextEffectRenderSupport.GetActive(range, start);
                    AppendSegmentRange(segment, terminalParagraph, start, end - start, symbolStart + start, active);
                }
            }
        }

        /// <summary>Measures and shapes a leaf partition with a uniform active effect set.</summary>
        /// <param name="segment">The visible document segment.</param>
        /// <param name="terminalParagraph">Whether this is the terminal paragraph break.</param>
        /// <param name="leafOffset">The partition offset within the leaf.</param>
        /// <param name="length">The partition length.</param>
        /// <param name="symbolStart">The partition's absolute symbol start.</param>
        /// <param name="effects">The ordered active effects.</param>
        private void AppendSegmentRange(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph, int leafOffset, int length, int symbolStart, TextEffectSnapshot[] effects)
        {
            var text = segment.Text.Substring(leafOffset, length);
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(text);
            var face = new Typeface(segment.Element.FontFamily, segment.Element.FontStyle, segment.Element.FontWeight, segment.Element.FontStretch);
            var index = 0;
            while (index < boundaries.Length)
            {
                var start = boundaries[index];
                var next = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
                var first = text[start..next];
                if (IsBreak(first))
                {
                    AppendBreak(segment.Start + leafOffset + start, first.Length, segment.Element, face, terminalParagraph);

                    index++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(first))
                {
                    index = FindWordEnd(text, boundaries, index);
                    next = index < boundaries.Length ? boundaries[index] : text.Length;
                }
                else
                {
                    index++;
                }

                AppendToken(text[start..next], segment.Start + leafOffset + start, segment.Element, face, true, symbolStart + start, effects);
                if (!_isCurrent())
                {
                    return;
                }
            }
        }

        /// <summary>Appends the editor projection of a paragraph or explicit line break.</summary>
        /// <param name="start">The editor UTF-16 offset.</param>
        /// <param name="length">The projected break length.</param>
        /// <param name="element">The owning leaf or paragraph.</param>
        /// <param name="face">The captured font face.</param>
        /// <param name="terminalParagraph">Whether this is the final paragraph break.</param>
        private void AppendBreak(int start, int length, Documents.TextElement element, Typeface face, bool terminalParagraph)
        {
            _glyphs.Add(new(start, length, string.Empty, _x, _y, 1, _lineHeight, element, face, _lineOrdinal, false));
            if (terminalParagraph)
            {
                return;
            }

            FinishLine(false);
        }

        /// <summary>Provides AppendToken.</summary>
        /// <param name = "text">The text value.</param>
        /// <param name = "start">The start value.</param>
        /// <param name = "element">The element value.</param>
        /// <param name = "face">The face value.</param>
        /// <param name = "canSplit">The canSplit value.</param>
        /// <param name="symbolStart">The token's absolute symbol start.</param>
        /// <param name="effects">The active effects covering the token.</param>
        private void AppendToken(string text, int start, Documents.TextElement element, Typeface face, bool canSplit, int symbolStart, TextEffectSnapshot[] effects)
        {
            var size = MeasureGlyph(text, element, face, Math.Max(0, _lineLimit - _paragraphInset));
            if (!_isCurrent())
            {
                return;
            }

            if (_glyphs.Count > _glyphLineStart && _x + size.Width > _lineLimit && !string.IsNullOrWhiteSpace(text))
            {
                FinishLine(true);
            }

            if (canSplit && size.Width > _lineLimit - _lineStart && text.Length > 1)
            {
                AppendLongToken(text, start, element, face, symbolStart, effects);
                return;
            }

            _lineHeight = Math.Max(_lineHeight, size.Height);
            if (element is Documents.InlineUIContainer)
            {
                _glyphs.Add(new(start, text.Length, text, _x, _y, size.Width, _lineHeight, element, face, _lineOrdinal, false));
            }
            else
            {
                AppendTextGlyphs(text, start, element, face, symbolStart, effects, size);
            }

            _x += size.Width;
        }

        /// <summary>Captures shaped cluster geometry and one uniformly effected drawing chunk.</summary>
        /// <param name="text">The text partition.</param>
        /// <param name="start">Its editor UTF-16 offset.</param>
        /// <param name="element">The owning text leaf.</param>
        /// <param name="face">The captured font face.</param>
        /// <param name="symbolStart">Its absolute symbol offset.</param>
        /// <param name="effects">The active ordered effects.</param>
        /// <param name="size">The measured partition size.</param>
        private void AppendTextGlyphs(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects, Size size)
        {
            var clusters = TextServices.ShapeFormatted(text, element.FontSize, face);
            if (!_isCurrent())
            {
                return;
            }

            foreach (var cluster in clusters)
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

            _chunks.Add(new(text, _x, _y, size.Width, _lineHeight, element, face, symbolStart, effects, element.FontSize, TextEffectRenderSupport.ResolveForeground(element.Foreground, effects)));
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
            _x = _paragraphInset;
            _lineStart = _paragraphInset;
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
            if (!justify || _alignment != TextAlignment.Justify || !double.IsFinite(_lineLimit))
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

            return spaces == 0 ? 0 : Math.Max(0, _lineLimit - _x) / spaces;
        }

        /// <summary>Computes the current line's alignment offset.</summary>
        /// <returns>The horizontal alignment offset.</returns>
        private double GetLineShift()
        {
            return !double.IsFinite(_lineLimit) ? 0 : _alignment switch
            {
                TextAlignment.Center => Math.Max(0, _lineLimit - _x) * HalfLine,
                TextAlignment.Right => Math.Max(0, _lineLimit - _x),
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

                _x = Math.Max(_lineStart, _x - glyph.Width);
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
    /// <param name="SymbolStart">The absolute document symbol start.</param>
    /// <param name="Effects">The ordered active glyph effects.</param>
    /// <param name="FontSize">The captured font size.</param>
    /// <param name="Foreground">The resolved glyph foreground.</param>
    private sealed record RichChunk(
        string Text,
        double X,
        double Y,
        double Width,
        double Height,
        Documents.TextElement Element,
        Typeface Face,
        int SymbolStart,
        TextEffectSnapshot[] Effects,
        double FontSize,
        Brush Foreground)
    {
        /// <summary>Gets the horizontal origin of the containing line visual.</summary>
        internal double LineOriginX { get; init; }
    }

    /// <summary>Provides RichLayout.</summary>
    /// <param name = "Glyphs">The Glyphs value.</param>
    /// <param name = "Chunks">The Chunks value.</param>
    /// <param name = "End">The End value.</param>
    /// <param name = "EndHeight">The EndHeight value.</param>
    /// <param name="TrailingInset">The explicit bottom inset after the final line.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name="Document">The captured source document.</param>
    /// <param name="Generation">The captured source generation.</param>
    /// <param name="Measurer">The captured measurement service.</param>
    private sealed record RichLayout(
        List<RichGlyph> Glyphs,
        List<RichChunk> Chunks,
        Point End,
        double EndHeight,
        double TrailingInset,
        double Width,
        Documents.FlowDocument Document,
        long Generation,
        ITextMeasurer? Measurer)
    {
        /// <summary>Gets the document height including the final list-box inset.</summary>
        internal double ExtentHeight => End.Y + EndHeight + TrailingInset;
    }
}
