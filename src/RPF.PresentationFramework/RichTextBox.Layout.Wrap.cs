// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lets the lines of a paragraph flow around the floaters and figures anchored in it and in the paragraphs before it.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the floaters and figures that are anchored in the text of a paragraph.</summary>
    private interface IAnchorHost
    {
        /// <summary>Lays out a floater or figure whose anchor the line layout reached.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <param name="segmentIndex">The index of the segment of the anchor.</param>
        /// <param name="top">The top of the block relative to the content of the paragraph.</param>
        /// <param name="exclusions">Receives the areas of the block, or of each piece of a floater, relative to the content of the paragraph.</param>
        /// <returns>The index of the first segment after the content of the block.</returns>
        int Place(AnchoredBlock block, int segmentIndex, double top, List<FlowExclusion> exclusions);
    }

    /// <summary>Lays out the lines of a paragraph.</summary>
    private sealed partial class RichLayoutBuilder
    {
        /// <summary>Stores the areas that text flows around.</summary>
        private readonly List<FlowExclusion> _exclusions = [];

        /// <summary>Stores the host that lays out anchored floaters and figures, or null when the paragraph has none.</summary>
        private readonly IAnchorHost? _anchors;

        /// <summary>Stores the left edge of the current line.</summary>
        private double _lineLeft;

        /// <summary>Stores the right edge of the current line.</summary>
        private double _lineRight;

        /// <summary>The next fragment beside a centered floater, or NaN.</summary>
        private double _nextFragment = double.NaN;

        /// <summary>Chooses the side of an area where text flows: the wider of the sides that the wrap direction allows and that are wide enough.</summary>
        /// <param name="wrap">The sides text may flow around.</param>
        /// <param name="leftWidth">The width left of the area.</param>
        /// <param name="rightWidth">The width right of the area.</param>
        /// <param name="minimum">The narrowest width that is used.</param>
        /// <returns>Left, right, or none when no side can be used.</returns>
        private static WrapDirection ChooseSide(WrapDirection wrap, double leftWidth, double rightWidth, double minimum)
        {
            var useLeft = wrap is WrapDirection.Left or WrapDirection.Both && leftWidth >= minimum;
            var useRight = wrap is WrapDirection.Right or WrapDirection.Both && rightWidth >= minimum;
            if (useLeft && useRight)
            {
                return rightWidth >= leftWidth ? WrapDirection.Right : WrapDirection.Left;
            }

            if (useLeft)
            {
                return WrapDirection.Left;
            }

            return useRight ? WrapDirection.Right : WrapDirection.None;
        }

        /// <summary>Starts the next horizontal fragment after a centered floater, respecting every active obstacle.</summary>
        /// <returns>Whether another fragment is available on this row.</returns>
        private bool BeginNextFragment()
        {
            if (double.IsNaN(_nextFragment))
            {
                return false;
            }

            var left = _nextFragment;
            var right = _width;
            _nextFragment = double.NaN;
            for (var index = 0; index < _exclusions.Count; index++)
            {
                var exclusion = _exclusions[index];
                if (exclusion.Top < _y + _lineHeight && exclusion.Bottom > _y && !Narrow(exclusion, ref left, ref right))
                {
                    _nextFragment = double.NaN;
                    return false;
                }
            }

            _lineLeft = left;
            _lineRight = right;
            _lineStart = left;
            _x = left;
            _glyphLineStart = _glyphs.Count;
            _chunkLineStart = _chunks.Count;
            return true;
        }

        /// <summary>Starts a line: it finds the space the line has beside floaters and figures and moves the position to its start.</summary>
        /// <param name="indent">The indent of the line.</param>
        private void BeginLine(double indent)
        {
            ResolveLineSpan();
            _lineStart = _lineLeft + indent;
            _x = _lineStart;
        }

        /// <summary>Starts the paragraph of a segment when it is not the paragraph that is being laid out.</summary>
        /// <param name="paragraph">The paragraph of the segment.</param>
        private void EnterParagraph(Paragraph paragraph)
        {
            if (ReferenceEquals(_paragraph, paragraph))
            {
                return;
            }

            _paragraph = paragraph;
            BeginLine(paragraph.TextIndent);
        }

        /// <summary>Handles a segment that belongs to a floater or figure: the content of a block is skipped, and the anchor of a block is laid out.</summary>
        /// <param name="segments">The text segments of the document.</param>
        /// <param name="index">The index of the segment, which moves to the last segment of an anchored block.</param>
        /// <param name="owner">The paragraph that is being laid out.</param>
        /// <returns>Whether the segment was handled and is not text of the paragraph.</returns>
        private bool ConsumeAnchored(List<FlowDocument.DocumentSegment> segments, ref int index, Paragraph owner)
        {
            if (_anchors is null)
            {
                return false;
            }

            var segment = segments[index];
            if (!ReferenceEquals(segment.Paragraph, owner))
            {
                return true;
            }

            if (segment.Element is not AnchoredBlock anchored)
            {
                return false;
            }

            EnterParagraph(segment.Paragraph);
            index = PlaceAnchor(anchored, index) - 1;
            return true;
        }

        /// <summary>Lays out a floater or figure whose anchor was reached.</summary>
        /// <param name="anchored">The floater or figure.</param>
        /// <param name="index">The index of the segment of the anchor.</param>
        /// <returns>The index of the first segment after the content of the block.</returns>
        private int PlaceAnchor(AnchoredBlock anchored, int index)
        {
            if (_anchors is null)
            {
                return index + 1;
            }

            var empty = _glyphs.Count <= _glyphLineStart;
            var top = empty ? _y : _y + _lineHeight;
            var next = _anchors.Place(anchored, index, top, _exclusions);
            if (empty)
            {
                BeginLine(_lineStart - _lineLeft);
            }

            return next;
        }

        /// <summary>Moves a word below an anchor before resorting to an emergency break.</summary>
        /// <param name="text">The unsplit token.</param>
        /// <param name="width">The measured width of the token.</param>
        private void FitBesideAnchors(string text, double width)
        {
            if (_exclusions.Count == 0 || width <= _lineRight - _lineStart ||
                (_lineLeft <= 0 && _lineRight >= _width) || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            var indent = _lineStart - _lineLeft;
            ResolveLineSpan(width + indent);
            _lineStart = _lineLeft + indent;
            _x = _lineStart;
        }

        /// <summary>Finds the space of the line at the current position; a line that has no room beside the areas moves below them.</summary>
        /// <param name="minimum">Space required for the next word, when known.</param>
        private void ResolveLineSpan(double minimum = double.Epsilon)
        {
            _nextFragment = double.NaN;
            _lineLeft = 0;
            _lineRight = _width;
            if (_exclusions.Count == 0 || !double.IsFinite(_width))
            {
                return;
            }

            for (var pass = 0; pass <= _exclusions.Count; pass++)
            {
                _nextFragment = double.NaN;
                if (TryNarrowLine(minimum, out var left, out var right))
                {
                    _lineLeft = left;
                    _lineRight = right;
                    return;
                }
            }
        }

        /// <summary>Narrows the line by the areas it overlaps.</summary>
        /// <param name="minimum">The width required beside each obstacle.</param>
        /// <param name="left">Receives the left edge of the line.</param>
        /// <param name="right">Receives the right edge of the line.</param>
        /// <returns>False when an area left no room for text, after the position moved below that area.</returns>
        private bool TryNarrowLine(double minimum, out double left, out double right)
        {
            left = 0;
            right = _width;
            var bottom = _y + _baseLineHeight;
            foreach (var exclusion in _exclusions)
            {
                if (exclusion.Top >= bottom || exclusion.Bottom <= _y)
                {
                    continue;
                }

                if (!Narrow(exclusion, ref left, ref right, minimum))
                {
                    _y = exclusion.Bottom;
                    return false;
                }
            }

            return true;
        }

        /// <summary>Narrows the space of a line to the side of an area where text may flow, the wider one when both are allowed.</summary>
        /// <param name="exclusion">The area.</param>
        /// <param name="left">The left edge of the space.</param>
        /// <param name="right">The right edge of the space.</param>
        /// <param name="minimum">The width required for text to fit.</param>
        /// <returns>False when no side is wide enough for text.</returns>
        private bool Narrow(in FlowExclusion exclusion, ref double left, ref double right, double minimum = double.Epsilon)
        {
            if (exclusion.Right <= left || exclusion.Left >= right)
            {
                return true;
            }

            var leftWidth = Math.Max(0, Math.Min(exclusion.Left, right) - left);
            var rightWidth = Math.Max(0, right - Math.Max(exclusion.Right, left));
            if (exclusion.BothSides)
            {
                if (leftWidth < minimum || rightWidth < minimum)
                {
                    return false;
                }

                _nextFragment = Math.Max(double.IsNaN(_nextFragment) ? 0 : _nextFragment, exclusion.Right);
                right = left + leftWidth;
                return true;
            }

            var side = ChooseSide(exclusion.Wrap, leftWidth, rightWidth, minimum);
            if (side == WrapDirection.Left)
            {
                right = left + leftWidth;
            }
            else if (side == WrapDirection.Right)
            {
                left = right - rightWidth;
            }

            return side != WrapDirection.None;
        }
    }
}
