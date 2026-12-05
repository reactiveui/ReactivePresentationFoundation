// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;
using TextEffectSnapshot = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

namespace System.Windows.Controls;

/// <summary>The rich text editor, line layout part: hyphenation and total-fit planning of paragraphs.</summary>
public partial class RichTextBox
{
    /// <summary>The line layout builder, line breaking part: hyphenation of words and the plan of total-fit breaking.</summary>
    private sealed partial class RichLayoutBuilder
    {
        /// <summary>The number of ideal units of the total-fit breaker for each device independent unit.</summary>
        private const double IdealUnits = 300;

        /// <summary>The text of the hyphen a hyphenated line ends with.</summary>
        private const string HyphenText = "-";

        /// <summary>The document positions where the plan of the paragraph starts a line, or null when the paragraph is not planned.</summary>
        private HashSet<int>? _plannedLineStarts;

        /// <summary>The document positions inside words where the plan breaks the line with a hyphen.</summary>
        private HashSet<int>? _plannedHyphens;

        /// <summary>The material of the hard line the planner is collecting.</summary>
        private ParagraphItems _planItems = new();

        /// <summary>The document position of the start of every cluster of the hard line the planner is collecting, by source offset.</summary>
        private Dictionary<int, int> _planStarts = [];

        /// <summary>The source offsets of the hard line where a break needs a hyphen.</summary>
        private HashSet<int> _planHyphenOffsets = [];

        /// <summary>Whether the planner has seen text with content on the hard line.</summary>
        private bool _planHasContent;

        /// <summary>Whether the planner is collecting the first hard line of the paragraph.</summary>
        private bool _planFirstLine;

        /// <summary>Gets a value indicating whether the text of the current paragraph is hyphenated.</summary>
        private bool UsesHyphenation => _document.IsHyphenationEnabled || (_paragraph is { } paragraph && Documents.Block.GetIsHyphenationEnabled(paragraph));

        /// <summary>Gets the specific culture of the language of an element.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The culture, or null when the language is not valid.</returns>
        private static CultureInfo? GetCulture(Documents.TextElement element)
        {
            try
            {
                return element.Language.GetSpecificCulture();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <summary>Converts a width to the units of the total-fit breaker.</summary>
        /// <param name="value">The width.</param>
        /// <returns>The width in ideal units.</returns>
        private static int ToIdeal(double value) => (int)Math.Round(value * IdealUnits);

        /// <summary>Plans the lines of the paragraph that the segments hold with total-fit breaking when the document asks for it.</summary>
        /// <param name="segments">The segments of the document.</param>
        /// <param name="from">The index of the first segment of the paragraph.</param>
        /// <param name="to">The index after the last segment of the paragraph.</param>
        private void PlanParagraph(List<Documents.FlowDocument.DocumentSegment> segments, int from, int to)
        {
            if (!_document.IsOptimalParagraphEnabled || _exclusions.Count > 0 || _anchors is not null || !double.IsFinite(_width) || _width <= 0)
            {
                return;
            }

            _plannedLineStarts = [];
            _plannedHyphens = [];
            _planFirstLine = true;
            ResetPlan();
            for (var index = from; index < to && _isCurrent(); index++)
            {
                CollectSegment(segments[index]);
            }

            FlushPlan();
        }

        /// <summary>Starts collecting a new hard line.</summary>
        private void ResetPlan()
        {
            _planItems = new();
            _planStarts = [];
            _planHyphenOffsets = [];
            _planHasContent = false;
        }

        /// <summary>Adds the tokens of a segment to the hard line the planner collects, using the tokens the layout will append.</summary>
        /// <param name="segment">The segment.</param>
        private void CollectSegment(Documents.FlowDocument.DocumentSegment segment)
        {
            var text = segment.Text;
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
                    _planItems.AddLength(first.Length);
                    FlushPlan();
                    index++;
                    continue;
                }

                var space = string.IsNullOrWhiteSpace(first);
                if (!space)
                {
                    index = FindWordEnd(text, boundaries, index);
                    next = index < boundaries.Length ? boundaries[index] : text.Length;
                }
                else
                {
                    index++;
                }

                CollectToken(text[start..next], segment.Start + start, segment.Element, face, space);
            }
        }

        /// <summary>Adds a token, as one box for each part between hyphenation opportunities.</summary>
        /// <param name="token">The text of the token.</param>
        /// <param name="documentStart">The document position of the token.</param>
        /// <param name="element">The element of the token.</param>
        /// <param name="face">The typeface.</param>
        /// <param name="space">Whether the token is white space.</param>
        private void CollectToken(string token, int documentStart, Documents.TextElement element, Typeface face, bool space)
        {
            if (space)
            {
                AddPlanCluster(MeasureGlyph(token, element, face, _width).Width, (token.Length, documentStart), true, false, 0);
                return;
            }

            var breaks = UsesHyphenation && GetCulture(element) is { } culture ? LineHyphenation.FindWordBreaks(token, culture, PatternHyphenator.Instance) : [];
            var hyphenWidth = breaks.Length == 0 ? 0 : ToIdeal(MeasureGlyph(HyphenText, element, face, _width).Width);
            var pieceStart = 0;
            for (var index = 0; index <= breaks.Length; index++)
            {
                var pieceEnd = index < breaks.Length ? breaks[index] : token.Length;
                var piece = token[pieceStart..pieceEnd];
                var width = MeasureGlyph(piece, element, face, _width).Width;
                AddPlanCluster(width, (piece.Length, documentStart + pieceStart), false, index == 0 && _planHasContent, index == 0 ? 0 : hyphenWidth);
                pieceStart = pieceEnd;
            }

            _planHasContent = true;
        }

        /// <summary>Adds a box or a space to the hard line the planner collects.</summary>
        /// <param name="width">The width.</param>
        /// <param name="place">The number of characters and the document position.</param>
        /// <param name="space">Whether it is white space.</param>
        /// <param name="breakBefore">Whether a line may end before it.</param>
        /// <param name="hyphenWidth">The width of the hyphen when a line may end before it only with a hyphen.</param>
        private void AddPlanCluster(double width, (int Length, int Start) place, bool space, bool breakBefore, int hyphenWidth)
        {
            _planItems.AddCluster(ToIdeal(width), place.Length, space, breakBefore, hyphenWidth);
            var offset = _planItems.GetOffset(_planItems.Count - 1);
            _planStarts[offset] = place.Start;
            _ = hyphenWidth > 0 && _planHyphenOffsets.Add(offset);
        }

        /// <summary>Breaks the collected hard line and records where the lines start.</summary>
        private void FlushPlan()
        {
            if (_planItems.Count > 0 && _plannedLineStarts is not null && _plannedHyphens is not null)
            {
                var indent = _planFirstLine ? ToIdeal(_paragraph?.TextIndent ?? 0) : 0;
                var width = ToIdeal(_width);
                foreach (var offset in new TotalFitBreaker(_planItems, width, width - indent).Solve())
                {
                    if (!_planStarts.TryGetValue(offset, out var documentStart))
                    {
                        continue;
                    }

                    _ = _plannedLineStarts.Add(documentStart);
                    if (_planHyphenOffsets.Contains(offset))
                    {
                        _ = _plannedHyphens.Add(documentStart);
                    }
                }
            }

            _planFirstLine = false;
            ResetPlan();
        }

        /// <summary>Ends the layout of a token that a hyphen splits (at a break the plan of the paragraph makes, or where the word does not fit), or that was cancelled.</summary>
        /// <param name="text">The text of the token.</param>
        /// <param name="start">The document position of the token.</param>
        /// <param name="style">The element of the token and its typeface.</param>
        /// <param name="origin">The text effect position of the token and the active text effects.</param>
        /// <param name="measure">Whether the token may be split and the width of the whole token.</param>
        /// <returns>True when the token was laid out in two parts or the layout is no longer current.</returns>
        private bool TryBreakToken(
            string text,
            int start,
            (Documents.TextElement Element, Typeface Face) style,
            (int SymbolStart, TextEffectSnapshot[] Effects) origin,
            (bool CanSplit, double Width) measure)
        {
            if (!_isCurrent())
            {
                return true;
            }

            ApplyPlannedBreak(text, start);
            if (TryApplyPlannedHyphen(text, start, style.Element, style.Face, origin.SymbolStart, origin.Effects))
            {
                return true;
            }

            var overflows = _x + measure.Width > _lineRight && !string.IsNullOrWhiteSpace(text) && text.Length > 1;
            return measure.CanSplit && overflows && TryHyphenate(text, start, style.Element, style.Face, origin.SymbolStart, origin.Effects);
        }

        /// <summary>Starts a new line before a token when the plan of the paragraph says so.</summary>
        /// <param name="text">The text of the token.</param>
        /// <param name="start">The document position of the token.</param>
        private void ApplyPlannedBreak(string text, int start)
        {
            if (_plannedLineStarts is not { } starts || !starts.Contains(start) || _glyphs.Count <= _glyphLineStart || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            FinishLine(true);
        }

        /// <summary>Splits a token at a hyphen of the plan of the paragraph.</summary>
        /// <param name="text">The text of the token.</param>
        /// <param name="start">The document position of the token.</param>
        /// <param name="element">The element of the token.</param>
        /// <param name="face">The typeface.</param>
        /// <param name="symbolStart">The text effect position of the token.</param>
        /// <param name="effects">The active text effects.</param>
        /// <returns>True when the token was laid out in two parts.</returns>
        private bool TryApplyPlannedHyphen(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects)
        {
            if (_plannedHyphens is not { Count: > 0 } hyphens)
            {
                return false;
            }

            for (var position = 1; position < text.Length; position++)
            {
                if (hyphens.Contains(start + position))
                {
                    AppendHyphenated(text, position, (start, symbolStart), element, face, effects);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Hyphenates a word that does not fit at the last position where its head and a hyphen still fit.</summary>
        /// <param name="text">The text of the token.</param>
        /// <param name="start">The document position of the token.</param>
        /// <param name="element">The element of the token.</param>
        /// <param name="face">The typeface.</param>
        /// <param name="symbolStart">The text effect position of the token.</param>
        /// <param name="effects">The active text effects.</param>
        /// <returns>True when the token was laid out in two parts.</returns>
        private bool TryHyphenate(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects)
        {
            if (!UsesHyphenation || GetCulture(element) is not { } culture)
            {
                return false;
            }

            var breaks = LineHyphenation.FindWordBreaks(text, culture, PatternHyphenator.Instance);
            for (var index = breaks.Length - 1; index >= 0; index--)
            {
                var head = string.Concat(text.AsSpan(0, breaks[index]), HyphenText);
                if (_x + MeasureGlyph(head, element, face, _width).Width > _lineRight)
                {
                    continue;
                }

                AppendHyphenated(text, breaks[index], (start, symbolStart), element, face, effects);
                return true;
            }

            return false;
        }

        /// <summary>Appends the head of a token, a hyphen, ends the line and appends the rest of the token.</summary>
        /// <param name="text">The text of the token.</param>
        /// <param name="position">The index in the token where the hyphen stands.</param>
        /// <param name="origin">The document position and the text effect position of the token.</param>
        /// <param name="element">The element of the token.</param>
        /// <param name="face">The typeface.</param>
        /// <param name="effects">The active text effects.</param>
        private void AppendHyphenated(string text, int position, (int Start, int SymbolStart) origin, Documents.TextElement element, Typeface face, TextEffectSnapshot[] effects)
        {
            AppendToken(text[..position], origin.Start, element, face, false, origin.SymbolStart, effects);
            if (!_isCurrent())
            {
                return;
            }

            var size = MeasureGlyph(HyphenText, element, face, _width);
            var options = OptionsFor(element);
            var foreground = TextEffectRenderSupport.ResolveForeground(element.Foreground, effects);
            var fontSize = options.ScriptFontSize(HyphenText, element.FontSize, face);
            RichChunk chunk = new(HyphenText, _x, _y, size.Width, _lineHeight, element, face, origin.SymbolStart + position, effects, fontSize, foreground)
            {
                TextStart = origin.Start + position,
                Options = options,
            };
            _chunks.Add(chunk);
            _x += size.Width;
            FinishLine(true);
            AppendToken(text[position..], origin.Start + position, element, face, true, origin.SymbolStart + position, effects);
        }
    }
}
