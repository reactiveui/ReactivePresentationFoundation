// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out the paragraphs of the block tree.</content>
public partial class RichTextBox
{
    /// <summary>Lays out one paragraph.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>Checks whether every line of a paragraph has exactly its line height.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <returns>Whether the line height is explicit and the line stacking strategy is the line height of the block.</returns>
        private static bool IsExactLineHeight(Paragraph paragraph) =>
            !double.IsNaN(paragraph.LineHeight) && paragraph.LineStackingStrategy == LineStackingStrategy.BlockLineHeight;

        /// <summary>Gets the alignment of the lines of a paragraph relative to the left: left and right swap in a right to left paragraph.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="rightToLeft">Whether the paragraph flows from right to left.</param>
        /// <returns>The alignment.</returns>
        private static TextAlignment GetLineAlignment(Paragraph paragraph, bool rightToLeft)
        {
            var alignment = FlowBlockMetrics.GetTextAlignment(paragraph);
            return !rightToLeft ? alignment : alignment switch
            {
                TextAlignment.Left => TextAlignment.Right,
                TextAlignment.Right => TextAlignment.Left,
                _ => alignment,
            };
        }

        /// <summary>Checks whether a paragraph is another paragraph or lies in a floater or figure anchored in it.</summary>
        /// <param name="candidate">The paragraph or block container to check.</param>
        /// <param name="owner">The other paragraph.</param>
        /// <returns>Whether the candidate belongs to the text of the owner.</returns>
        private static bool IsPartOf(TextElement candidate, Paragraph owner)
        {
            if (ReferenceEquals(candidate, owner))
            {
                return true;
            }

            for (var parent = candidate.Parent; parent is not null; parent = (parent as TextElement)?.Parent)
            {
                if (ReferenceEquals(parent, owner))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Lays out a paragraph: its box model around the line layout of its text.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="parent">The box that receives the box of the paragraph.</param>
        /// <param name="x">The left edge of the area of the paragraph.</param>
        /// <param name="width">The width of the area of the paragraph.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void LayoutParagraph(Paragraph paragraph, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            var box = CreateBox(paragraph, FlowBlockKind.Paragraph);
            var placeIndependent = _exclusions.Count == 0 && _pendingMarker is null;
            var margin = box.Margin;
            var border = box.Border;
            var padding = box.Padding;
            pending = Math.Max(pending, margin.Top);
            y += TakePending(pending);
            y = ClearFloaters(paragraph.ClearFloaters, y);
            pending = 0;
            var top = y;
            var left = x + margin.Left;
            var boxWidth = Math.Max(0, width - margin.Left - margin.Right);
            var insetLeft = border.Left + padding.Left;
            var insetRight = border.Right + padding.Right;
            var contentX = left + insetLeft;
            var contentWidth = Math.Max(0, boxWidth - insetLeft - insetRight);
            var contentY = top + border.Top + padding.Top;
            var from = _segmentIndex;
            var to = FindParagraphEnd(paragraph);
            var firstLine = _lineOrdinal;
            var rightToLeft = IsRightToLeft(paragraph);
            var anchors = HasAnchors(from, to) ? new ParagraphAnchors(this, box, contentX, contentY, contentWidth) : null;
            var builder = new RichLayoutBuilder(_document, _symbols, contentWidth, _isCurrent, firstLine, GetExclusions(contentX, contentY), anchors);
            builder.SetHostPixelsPerDip(_pixelsPerDip);
            if (!builder.BuildRange(_segments, from, to, paragraph.LineHeight, IsExactLineHeight(paragraph), GetLineAlignment(paragraph, rightToLeft)))
            {
                _cancelled = true;
                return;
            }

            _segmentIndex = to;
            _lineOrdinal = builder.NextLineOrdinal;
            AppendLines(builder, contentX, contentY, anchors);
            PlaceMarker(builder, paragraph, contentX, contentY, contentWidth, rightToLeft);
            y = contentY + builder.ContentHeight + padding.Bottom + border.Bottom;
            pending = margin.Bottom;
            box.Bounds = new(left, top, double.IsFinite(boxWidth) ? boxWidth : builder.MaxWidth + insetLeft + insetRight, y - top);
            box.TextStart = _segments[from].Start;
            box.TextEnd = _segments[to - 1].Start + _segments[to - 1].Text.Length;
            box.FirstLine = firstLine;
            box.LineCount = _lineOrdinal - firstLine;
            if (placeIndependent && anchors is null)
            {
                box.LocalHeight = builder.ContentHeight;
                box.LocalEndY = builder.EndY;
            }

            _extentWidth = Math.Max(_extentWidth, contentX + builder.MaxWidth + insetRight);
            RememberEnd(builder, to, contentX, contentY);
            parent.Children.Add(box);
        }

        /// <summary>Finds the index after the last segment of a paragraph.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <returns>The index.</returns>
        private int FindParagraphEnd(Paragraph paragraph)
        {
            var to = _segmentIndex;
            while (to < _segments.Count && IsPartOf(_segments[to].Element as BlockUIContainer ?? (TextElement)_segments[to].Paragraph, paragraph))
            {
                to++;
            }

            return to;
        }

        /// <summary>Remembers where the text of the document ends when the paragraph holds its last segment.</summary>
        /// <param name="builder">The line layout of the paragraph.</param>
        /// <param name="to">The index after the last segment of the paragraph.</param>
        /// <param name="contentX">The left edge of the content of the paragraph.</param>
        /// <param name="contentY">The top of the content of the paragraph.</param>
        private void RememberEnd(RichLayoutBuilder builder, int to, double contentX, double contentY)
        {
            if (to != _segments.Count)
            {
                return;
            }

            _end = new(contentX + builder.EndX, contentY + builder.EndY);
            _endHeight = builder.EndLineHeight;
        }

        /// <summary>Moves the lines of a paragraph to their place in the document.</summary>
        /// <param name="builder">The line layout of the paragraph.</param>
        /// <param name="offsetX">The left edge of the content of the paragraph.</param>
        /// <param name="offsetY">The top of the content of the paragraph.</param>
        /// <param name="anchors">The floaters and figures anchored in the paragraph, whose glyphs are added where their anchors are, or null.</param>
        private void AppendLines(RichLayoutBuilder builder, double offsetX, double offsetY, ParagraphAnchors? anchors)
        {
            var batches = anchors?.Batches;
            var next = 0;
            foreach (var glyph in builder.Glyphs)
            {
                next = AppendBatches(batches, next, glyph.Start);
                glyph.Translate(offsetX, offsetY);
                _glyphs.Add(glyph);
            }

            _ = AppendBatches(batches, next, int.MaxValue);

            foreach (var chunk in builder.Chunks)
            {
                _chunks.Add(chunk with { X = chunk.X + offsetX, Y = chunk.Y + offsetY, LocalY = chunk.Y, LineOriginX = chunk.LineOriginX + offsetX });
            }
        }
    }
}
