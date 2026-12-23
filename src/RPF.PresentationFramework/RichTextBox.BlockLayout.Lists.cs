// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out lists and the markers of their items.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the list items and their markers.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The share of the line height that separates a marker from the text when the list gives no marker offset.</summary>
        private const double DefaultMarkerOffsetShare = 0.5;

        /// <summary>The marker that the next paragraph places on its first line, or null.</summary>
        private PendingMarker? _pendingMarker;

        /// <summary>Gets the left edge that a marker hangs from: the border box of its list item, as ListParaClient anchors it.</summary>
        /// <param name="marker">The marker.</param>
        /// <param name="lineLeft">The left end of the first line, which stands in when the item gave no edge.</param>
        /// <returns>The left edge.</returns>
        private static double AnchorLeft(PendingMarker marker, double lineLeft) => double.IsFinite(marker.ItemLeft) ? marker.ItemLeft : lineLeft;

        /// <summary>Gets the right edge that a marker of a right to left list hangs from: the border box of its list item.</summary>
        /// <param name="marker">The marker.</param>
        /// <param name="lineRight">The right end of the first line, which stands in when the item gave no edge.</param>
        /// <returns>The right edge.</returns>
        private static double AnchorRight(PendingMarker marker, double lineRight) => double.IsFinite(marker.ItemRight) ? marker.ItemRight : lineRight;

        /// <summary>Places the marker of a list item on the first line of the paragraph that was laid out first in the item.</summary>
        /// <param name="builder">The line layout of the paragraph.</param>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="contentX">The left edge of the content of the paragraph.</param>
        /// <param name="contentY">The top of the content of the paragraph.</param>
        /// <param name="contentWidth">The width of the content of the paragraph.</param>
        /// <param name="rightToLeft">Whether the paragraph flows from right to left.</param>
        private void PlaceMarker(RichLayoutBuilder builder, Paragraph paragraph, double contentX, double contentY, double contentWidth, bool rightToLeft)
        {
            if (_pendingMarker is null || builder.Glyphs.Count == 0)
            {
                return;
            }

            var lineHeight = builder.Glyphs[0].Height;
            var lineLeft = rightToLeft ? contentX : contentX + paragraph.TextIndent;
            var lineRight = rightToLeft ? contentX + contentWidth - paragraph.TextIndent : contentX + contentWidth;
            var baseline = builder.FirstLineBaseline;
            if (baseline < 0)
            {
                for (var index = 0; index < builder.Chunks.Count && builder.Chunks[index].Y == 0; index++)
                {
                    var chunk = builder.Chunks[index];
                    baseline = Math.Max(baseline, TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face));
                }
            }

            CreateMarker(_pendingMarker, lineLeft, lineRight, contentY, lineHeight, rightToLeft, baseline > 0 ? baseline : -1);
        }

        /// <summary>Places the pending marker at a place that is not on a text line, when the first block of an item is not a paragraph.</summary>
        /// <param name="left">The left edge of the content of the item.</param>
        /// <param name="top">The top of the content of the item.</param>
        /// <param name="baseline">Distance from the top to the bottom of an embedded block, when present.</param>
        private void FlushMarker(double left, double top, double baseline = -1)
        {
            if (_pendingMarker is not { } marker)
            {
                return;
            }

            var lineHeight = FlowBlockMetrics.GetLineHeight(marker.List);
            var rightToLeft = IsRightToLeft(marker.List);
            CreateMarker(marker, left, double.IsFinite(_width) ? _width : left, top, lineHeight, rightToLeft, baseline);
        }

        /// <summary>Creates the marker of a list item.</summary>
        /// <param name="marker">The pending marker.</param>
        /// <param name="lineLeft">The left end of the first line.</param>
        /// <param name="lineRight">The right end of the first line.</param>
        /// <param name="lineY">The top of the first line.</param>
        /// <param name="lineHeight">The height of the first line.</param>
        /// <param name="rightToLeft">Whether the list flows from right to left.</param>
        /// <param name="baseline">The baseline of the first text line, when present.</param>
        private void CreateMarker(PendingMarker marker, double lineLeft, double lineRight, double lineY, double lineHeight, bool rightToLeft, double baseline = -1)
        {
            _pendingMarker = null;
            var list = marker.List;
            var style = list.MarkerStyle;
            if (style == TextMarkerStyle.None)
            {
                return;
            }

            var offset = double.IsNaN(list.MarkerOffset) ? FlowBlockMetrics.GetLineHeight(list) * DefaultMarkerOffsetShare : list.MarkerOffset;
            var text = FlowListMarkers.GetText(style, marker.Number);
            var symbol = text.Length == 0;
            if (symbol)
            {
                text = FlowListMarkers.GetSymbolText(style);
            }

            var face = symbol ? FlowListMarkers.GetSymbolTypeface(list) : new Typeface(list.FontFamily, list.FontStyle, list.FontWeight, list.FontStretch);
            var width = symbol ? FlowListMarkers.GetSymbolWidth(list) : TextServices.MeasureFormatted(text, list.FontSize, face).Width;
            var markerX = rightToLeft ? AnchorRight(marker, lineRight) + offset : AnchorLeft(marker, lineLeft) - offset - width;
            var markerY = baseline >= 0 ? lineY + baseline - TextServices.MeasureBaseline(text, list.FontSize, face) : lineY;
            var bounds = new Rect(markerX, markerY, width, lineHeight);
            marker.Placed = new FlowListMarker(style, text, bounds);
            if (text.Length == 0)
            {
                return;
            }

            _chunks.Add(new(text, markerX, markerY, width, lineHeight, list, face, 0, [], list.FontSize, list.Foreground) { LineOriginX = markerX });
        }

        /// <summary>A marker that waits for the first line of its item.</summary>
        /// <param name="list">The list.</param>
        /// <param name="number">The number of the item.</param>
        private sealed class PendingMarker(List list, int number)
        {
            /// <summary>Gets the list.</summary>
            internal List List { get; } = list;

            /// <summary>Gets the number of the item.</summary>
            internal int Number { get; } = number;

            /// <summary>Gets or sets the left edge of the border box of the item, or not a number before the item is open.</summary>
            internal double ItemLeft { get; set; } = double.NaN;

            /// <summary>Gets or sets the right edge of the border box of the item, or not a number before the item is open.</summary>
            internal double ItemRight { get; set; } = double.NaN;

            /// <summary>Gets or sets the marker once it was placed.</summary>
            internal FlowListMarker? Placed { get; set; }
        }
    }
}
