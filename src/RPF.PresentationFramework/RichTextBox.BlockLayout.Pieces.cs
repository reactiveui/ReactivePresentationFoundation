// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FloaterParagraph.cs.
using System.Runtime.InteropServices;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Formats a floater that the paginator cut again in each column: every piece has its own width, edges, place and area that text flows around.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the pieces of floaters.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The divisor that finds the middle between two coordinates.</summary>
        private const double Middle = 2;

        /// <summary>The scratch list of the pieces of the floater that is being split, which is reused for every floater.</summary>
        private readonly List<PieceSpan> _pieces = [];

        /// <summary>The ordinal of the next floater in document order, which identifies a floater between layouts of the same document.</summary>
        private int _floaterOrdinal;

        /// <summary>Checks whether the boxes of the content of a floater can be cut between two lines: only paragraphs and the boxes that hold them.</summary>
        /// <param name="box">The box of the floater or of a box inside it.</param>
        /// <returns>Whether every box inside is a paragraph, section, list or list item, and no paragraph holds a floater or figure.</returns>
        private static bool CanBeCut(FlowBlockBox box)
        {
            for (var index = 0; index < box.Children.Count; index++)
            {
                var child = box.Children[index];
                var allowed = child.Kind switch
                {
                    FlowBlockKind.Paragraph => child.Children.Count == 0,
                    FlowBlockKind.Section or FlowBlockKind.List or FlowBlockKind.ListItem => CanBeCut(child),
                    _ => false,
                };
                if (!allowed)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Finds the piece that a line belongs to, starting at the piece of the line before.</summary>
        /// <param name="spans">The pieces.</param>
        /// <param name="piece">The index of the piece to start at.</param>
        /// <param name="line">The identity of the line.</param>
        /// <returns>The index of the piece.</returns>
        private static int FindPiece(ReadOnlySpan<PieceSpan> spans, int piece, int line)
        {
            var found = piece;
            while (found + 1 < spans.Length && line >= spans[found + 1].FirstLine)
            {
                found++;
            }

            return found;
        }

        /// <summary>Copies the part of a box that lies in the lines of a piece.</summary>
        /// <param name="source">The box of the content of the floater in one piece.</param>
        /// <param name="cut">The lines of the piece and where its box lies.</param>
        /// <param name="startsHere">Receives whether the first line of the source is in the piece.</param>
        /// <param name="endsHere">Receives whether the last line of the source is in the piece.</param>
        /// <returns>The copy moved to the place of the piece, or null when none of the lines of the source is in the piece.</returns>
        private static FlowBlockBox? CopyRange(FlowBlockBox source, in PieceCut cut, out bool startsHere, out bool endsHere)
        {
            if (source.Kind == FlowBlockKind.Paragraph)
            {
                return CopyParagraph(source, in cut, out startsHere, out endsHere);
            }

            var container = new FlowBlockBox(source.Kind, source.Source);
            CopyChildren(source, in cut, container, out startsHere, out endsHere);
            if (container.Children.Count == 0)
            {
                return null;
            }

            FillCopy(container, source);
            var top = startsHere ? source.Bounds.Y + cut.Dy : container.Children[0].Bounds.Y;
            var bottom = endsHere ? source.Bounds.Bottom + cut.Dy : container.Children[^1].Bounds.Bottom;
            container.Bounds = new(source.Bounds.X + cut.Dx, top, source.Bounds.Width, bottom - top);
            container.Marker = startsHere ? MoveMarker(source.Marker, in cut) : null;
            return container;
        }

        /// <summary>Moves the marker of a list item to the place of a piece.</summary>
        /// <param name="marker">The marker, or null.</param>
        /// <param name="cut">The lines of the piece and where its box lies.</param>
        /// <returns>The marker at its new place, or null when the item has none.</returns>
        private static FlowListMarker? MoveMarker(FlowListMarker? marker, in PieceCut cut) =>
            marker is { } value ? value with { Bounds = new(value.Bounds.X + cut.Dx, value.Bounds.Y + cut.Dy, value.Bounds.Width, value.Bounds.Height) } : null;

        /// <summary>Copies the boxes inside a box that lie in the lines of a piece.</summary>
        /// <param name="source">The box.</param>
        /// <param name="cut">The lines of the piece and where its box lies.</param>
        /// <param name="container">The copy of the box, which receives the copies of the boxes inside.</param>
        /// <param name="startsHere">Receives whether the first box inside starts in the piece.</param>
        /// <param name="endsHere">Receives whether the last box inside ends in the piece.</param>
        private static void CopyChildren(FlowBlockBox source, in PieceCut cut, FlowBlockBox container, out bool startsHere, out bool endsHere)
        {
            startsHere = false;
            endsHere = false;
            var last = source.Children.Count - 1;
            for (var index = 0; index <= last; index++)
            {
                if (CopyRange(source.Children[index], in cut, out var childStarts, out var childEnds) is not { } copy)
                {
                    continue;
                }

                startsHere |= index == 0 && childStarts;
                endsHere = index == last && childEnds;
                container.Children.Add(copy);
            }
        }

        /// <summary>Copies the part of a paragraph box that lies in the lines of a piece.</summary>
        /// <param name="source">The paragraph box.</param>
        /// <param name="cut">The lines of the piece and where its box lies.</param>
        /// <param name="startsHere">Receives whether the first line of the paragraph is in the piece.</param>
        /// <param name="endsHere">Receives whether the last line of the paragraph is in the piece.</param>
        /// <returns>The copy, or null when no line of the paragraph is in the piece.</returns>
        private static FlowBlockBox? CopyParagraph(FlowBlockBox source, in PieceCut cut, out bool startsHere, out bool endsHere)
        {
            var end = source.FirstLine + source.LineCount;
            startsHere = source.FirstLine >= cut.FromLine;
            endsHere = end <= cut.ToLine;
            if (end <= cut.FromLine || source.FirstLine >= cut.ToLine)
            {
                return null;
            }

            var copy = new FlowBlockBox(FlowBlockKind.Paragraph, source.Source);
            FillCopy(copy, source);
            var firstLine = Math.Max(source.FirstLine, cut.FromLine);
            copy.FirstLine = firstLine;
            copy.LineCount = Math.Min(end, cut.ToLine) - firstLine;
            copy.TextStart = startsHere ? source.TextStart : cut.TextStart;
            copy.TextEnd = endsHere ? source.TextEnd : cut.TextEnd;
            var top = startsHere ? source.Bounds.Y : cut.LineTop;
            var bottom = endsHere ? source.Bounds.Bottom : cut.LineBottom;
            copy.Bounds = new(source.Bounds.X + cut.Dx, top + cut.Dy, source.Bounds.Width, bottom - top);
            return copy;
        }

        /// <summary>Copies the box model of a box.</summary>
        /// <param name="copy">The box that receives it.</param>
        /// <param name="source">The box.</param>
        private static void FillCopy(FlowBlockBox copy, FlowBlockBox source)
        {
            copy.Margin = source.Margin;
            copy.Border = source.Border;
            copy.Padding = source.Padding;
            copy.Background = source.Background;
            copy.BorderBrush = source.BorderBrush;
            copy.TextStart = source.TextStart;
            copy.TextEnd = source.TextEnd;
        }

        /// <summary>Narrows the boxes inside a piece that is narrower than the content laid out in one piece, so that none reaches past the content area of the piece.</summary>
        /// <param name="box">The box.</param>
        /// <param name="right">The right edge of the content area of the piece.</param>
        private static void ClampRight(FlowBlockBox box, double right)
        {
            for (var index = 0; index < box.Children.Count; index++)
            {
                var child = box.Children[index];
                if (child.Bounds.Right > right)
                {
                    child.Bounds = new(child.Bounds.X, child.Bounds.Y, Math.Max(0, right - child.Bounds.X), child.Bounds.Height);
                }

                ClampRight(child, right);
            }
        }

        /// <summary>Finds the place of each piece: its left edge, its top in its column, its height and how far its content moves.</summary>
        /// <param name="spans">The pieces, whose lines and widths are known.</param>
        /// <param name="set">The floater that is split.</param>
        /// <param name="contentBottom">The bottom of the content of the floater in one piece.</param>
        private static void PlacePieces(Span<PieceSpan> spans, in PieceSet set, double contentBottom)
        {
            var tall = set.Tall;
            var margin = tall.Margin;
            var edges = tall.Border.Top + tall.Padding.Top;
            var below = tall.Padding.Bottom + tall.Border.Bottom;
            var previousBottom = double.NegativeInfinity;
            for (var index = 0; index < spans.Length; index++)
            {
                ref var span = ref spans[index];
                span.Left = set.Placement.GetLeft(span.Width + set.InsetWidth + margin.Left + margin.Right);
                span.Dx = span.Left + margin.Left - tall.Bounds.X;
                var end = index == spans.Length - 1 ? contentBottom : span.LineBottom;
                if (index == 0)
                {
                    span.Top = tall.Bounds.Y - margin.Top;
                    span.Height = end - tall.Bounds.Y + below;
                }
                else
                {
                    span.Top = Math.Max(span.Boundary, previousBottom);
                    span.Dy = span.Top + margin.Top + edges - span.LineTop;
                    span.Height = edges + (end - span.LineTop) + below;
                }

                span.Bottom = span.Top + margin.Top + span.Height + margin.Bottom;
                previousBottom = span.Bottom;
            }
        }

        /// <summary>Finds the first line, at or after a text offset, among the glyphs of a floater.</summary>
        /// <param name="from">The index of the first glyph of the floater.</param>
        /// <param name="offset">The text offset.</param>
        /// <returns>The lowest line identity of a glyph that starts at or after the offset, or the largest integer when there is none.</returns>
        private int FindLineAt(int from, int offset)
        {
            var line = int.MaxValue;
            for (var index = from; index < _glyphs.Count; index++)
            {
                var glyph = _glyphs[index];
                if (glyph.Start >= offset && glyph.LineOrdinal < line)
                {
                    line = glyph.LineOrdinal;
                }
            }

            return line;
        }

        /// <summary>Splits the content of a floater at the cuts the paginator made, so that each piece gets its own box, width, edges and place.</summary>
        /// <param name="context">The paragraph the floater is anchored in.</param>
        /// <param name="tall">The box of the floater with all its content laid out in one piece.</param>
        /// <param name="placement">How the floater is sized and where it sits.</param>
        /// <param name="content">Where the content of the floater is in the glyphs and chunks and how far it reaches.</param>
        /// <param name="hints">The hints that hold the cuts.</param>
        /// <param name="firstBreak">The index of the first cut of the floater.</param>
        /// <param name="exclusions">Receives the areas of the pieces relative to the content of the paragraph.</param>
        /// <returns>Whether the floater was split; false when no cut falls between two lines of the content.</returns>
        private bool TryPlacePieces(
            ParagraphAnchors context,
            FlowBlockBox tall,
            in FlowAnchorPlacement placement,
            in LaidOutContent content,
            FlowFigureHints hints,
            int firstBreak,
            List<FlowExclusion> exclusions)
        {
            if (!FindPieces(tall, content.GlyphStart, hints, firstBreak))
            {
                return false;
            }

            var set = new PieceSet(context, tall, placement, exclusions);
            var spans = CollectionsMarshal.AsSpan(_pieces);
            MeasurePieces(spans, in set, content.GlyphStart, double.IsNaN(placement.ContentWidth));
            PlacePieces(spans, in set, content.Bottom);
            MovePieceGlyphs(spans, content.GlyphStart);
            MovePieceChunks(spans, content.ChunkStart);
            for (var index = 0; index < spans.Length; index++)
            {
                AddPiece(in set, spans, index);
            }

            return true;
        }

        /// <summary>Finds the lines at which the cuts of a floater fall and lists the pieces they make.</summary>
        /// <param name="tall">The box of the floater with its content in one piece.</param>
        /// <param name="glyphStart">The index of the first glyph of the floater.</param>
        /// <param name="hints">The hints that hold the cuts.</param>
        /// <param name="firstBreak">The index of the first cut of the floater.</param>
        /// <returns>Whether at least one cut falls between two lines.</returns>
        private bool FindPieces(FlowBlockBox tall, int glyphStart, FlowFigureHints hints, int firstBreak)
        {
            var pieces = _pieces;
            pieces.Clear();
            if (_glyphs.Count <= glyphStart)
            {
                return false;
            }

            var line = _glyphs[glyphStart].LineOrdinal;
            pieces.Add(new() { FirstLine = line, Offset = tall.TextStart });
            for (var index = firstBreak; index < hints.BreakCount; index++)
            {
                var cut = hints.GetBreak(index);
                if (cut.Floater != tall.FloaterOrdinal)
                {
                    break;
                }

                var offset = tall.FloaterContent + cut.Offset;
                var next = FindLineAt(glyphStart, offset);
                if (next == int.MaxValue || next <= line)
                {
                    continue;
                }

                pieces.Add(new() { FirstLine = next, Offset = offset, Boundary = cut.Boundary });
                line = next;
            }

            return pieces.Count > 1;
        }

        /// <summary>Finds the extent of the lines of each piece and the width of the piece.</summary>
        /// <param name="spans">The pieces.</param>
        /// <param name="set">The floater that is split.</param>
        /// <param name="glyphStart">The index of the first glyph of the floater.</param>
        /// <param name="autoWidth">Whether each piece is as wide as its widest line.</param>
        private void MeasurePieces(Span<PieceSpan> spans, in PieceSet set, int glyphStart, bool autoWidth)
        {
            var contentLeft = set.ContentLeft;
            for (var index = 0; index < spans.Length; index++)
            {
                spans[index].LineTop = double.PositiveInfinity;
                spans[index].LineBottom = double.NegativeInfinity;
                spans[index].Right = contentLeft;
            }

            var piece = 0;
            for (var index = glyphStart; index < _glyphs.Count; index++)
            {
                var glyph = _glyphs[index];
                piece = FindPiece(spans, piece, glyph.LineOrdinal);
                ref var span = ref spans[piece];
                span.LineTop = Math.Min(span.LineTop, glyph.Y);
                span.LineBottom = Math.Max(span.LineBottom, glyph.Y + glyph.Height);
                if (!glyph.IsWhitespace)
                {
                    span.Right = Math.Max(span.Right, glyph.X + glyph.Width);
                }
            }

            for (var index = 0; index < spans.Length; index++)
            {
                spans[index].Width = autoWidth ? Math.Max(1, Math.Min(set.ContentWidth, spans[index].Right - contentLeft)) : set.ContentWidth;
            }
        }

        /// <summary>Moves the glyphs of the pieces to the place of their piece.</summary>
        /// <param name="spans">The pieces.</param>
        /// <param name="glyphStart">The index of the first glyph of the floater.</param>
        private void MovePieceGlyphs(ReadOnlySpan<PieceSpan> spans, int glyphStart)
        {
            var piece = 0;
            for (var index = glyphStart; index < _glyphs.Count; index++)
            {
                var glyph = _glyphs[index];
                piece = FindPiece(spans, piece, glyph.LineOrdinal);
                if (spans[piece].Dx != 0 || spans[piece].Dy != 0)
                {
                    glyph.Translate(spans[piece].Dx, spans[piece].Dy);
                }
            }
        }

        /// <summary>Moves the drawn text of the pieces to the place of their piece: a chunk belongs to the piece whose lines are nearest above its middle.</summary>
        /// <param name="spans">The pieces.</param>
        /// <param name="chunkStart">The index of the first drawn text chunk of the floater.</param>
        private void MovePieceChunks(ReadOnlySpan<PieceSpan> spans, int chunkStart)
        {
            for (var index = chunkStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                var piece = 0;
                while (piece + 1 < spans.Length && chunk.Y >= (spans[piece].LineBottom + spans[piece + 1].LineTop) / Middle)
                {
                    piece++;
                }

                var dx = spans[piece].Dx;
                var dy = spans[piece].Dy;
                if (dx != 0 || dy != 0)
                {
                    _chunks[index] = chunk with { X = chunk.X + dx, Y = chunk.Y + dy, LineOriginX = chunk.LineOriginX + dx };
                }
            }
        }

        /// <summary>Creates the box of one piece of a floater, adds it to the paragraph and registers the area that text flows around.</summary>
        /// <param name="set">The floater that is split.</param>
        /// <param name="spans">All the pieces.</param>
        /// <param name="index">The index of the piece.</param>
        private void AddPiece(in PieceSet set, ReadOnlySpan<PieceSpan> spans, int index)
        {
            var span = spans[index];
            var tall = set.Tall;
            var last = index == spans.Length - 1;
            var margin = tall.Margin;
            var piece = new FlowBlockBox(FlowBlockKind.Floater, tall.Source)
            {
                Margin = margin,
                Border = tall.Border,
                Padding = tall.Padding,
                Background = tall.Background,
                BorderBrush = tall.BorderBrush,
                Bounds = new(span.Left + margin.Left, span.Top + margin.Top, span.Width + set.InsetWidth, span.Height),
                TextStart = span.Offset,
                TextEnd = last ? tall.TextEnd : spans[index + 1].Offset,
                AnchorOffset = tall.AnchorOffset,
                AnchorTop = tall.AnchorTop,
                FloaterOrdinal = tall.FloaterOrdinal,
                FloaterContent = tall.FloaterContent,
                IsContinuation = index > 0,
                PieceDy = span.Dy,
            };
            var cut = new PieceCut(span.FirstLine, last ? int.MaxValue : spans[index + 1].FirstLine, span.LineTop, span.LineBottom, span.Dx, span.Dy, span.Offset, piece.TextEnd);
            for (var child = 0; child < tall.Children.Count; child++)
            {
                if (CopyRange(tall.Children[child], in cut, out _, out _) is { } copy)
                {
                    piece.Children.Add(copy);
                }
            }

            if (span.Width < set.ContentWidth)
            {
                ClampRight(piece, piece.Bounds.Right - tall.Border.Right - tall.Padding.Right);
            }

            var area = new FlowExclusion(
                span.Top,
                span.Bottom,
                span.Left,
                span.Left + span.Width + set.InsetWidth + margin.Left + margin.Right,
                set.Placement.Wrap,
                set.Placement.Alignment,
                BothSides: set.Placement.Alignment == HorizontalAlignment.Center);
            piece.AnchorArea = area;
            _exclusions.Add(area);
            set.Exclusions.Add(area.Offset(-set.Context.ContentX, -set.Context.ContentY));
            _anchoredBottom = Math.Max(_anchoredBottom, span.Bottom);
            set.Context.ParagraphBox.Children.Add(piece);
        }

        /// <summary>One piece of a floater while it is split: its lines, size and place.</summary>
        private struct PieceSpan
        {
            /// <summary>Gets or sets the identity of the first line of the piece.</summary>
            internal int FirstLine { get; set; }

            /// <summary>Gets or sets the first UTF-16 offset of the piece.</summary>
            internal int Offset { get; set; }

            /// <summary>Gets or sets the top of the margin box the paginator asked for, which is not set for the first piece.</summary>
            internal double Boundary { get; set; }

            /// <summary>Gets or sets the top of the first line, in the coordinates of the content in one piece.</summary>
            internal double LineTop { get; set; }

            /// <summary>Gets or sets the bottom of the last line, in the coordinates of the content in one piece.</summary>
            internal double LineBottom { get; set; }

            /// <summary>Gets or sets the right edge of the widest line, in the coordinates of the content in one piece.</summary>
            internal double Right { get; set; }

            /// <summary>Gets or sets the width of the content area.</summary>
            internal double Width { get; set; }

            /// <summary>Gets or sets the left edge of the margin box.</summary>
            internal double Left { get; set; }

            /// <summary>Gets or sets the top of the margin box.</summary>
            internal double Top { get; set; }

            /// <summary>Gets or sets the bottom of the margin box.</summary>
            internal double Bottom { get; set; }

            /// <summary>Gets or sets the height of the border box.</summary>
            internal double Height { get; set; }

            /// <summary>Gets or sets the distance the content moves to the right.</summary>
            internal double Dx { get; set; }

            /// <summary>Gets or sets the distance the content moves down.</summary>
            internal double Dy { get; set; }
        }

        /// <summary>The floater that is split into pieces.</summary>
        /// <param name="Context">The paragraph the floater is anchored in.</param>
        /// <param name="Tall">The box of the floater with its content in one piece.</param>
        /// <param name="Placement">How the floater is sized and where it sits.</param>
        /// <param name="Exclusions">Receives the areas of the pieces relative to the content of the paragraph.</param>
        private readonly record struct PieceSet(ParagraphAnchors Context, FlowBlockBox Tall, FlowAnchorPlacement Placement, List<FlowExclusion> Exclusions)
        {
            /// <summary>Gets the width of the border and padding on both sides.</summary>
            internal double InsetWidth => Tall.Border.Left + Tall.Border.Right + Tall.Padding.Left + Tall.Padding.Right;

            /// <summary>Gets the left edge of the content of the floater in one piece.</summary>
            internal double ContentLeft => Tall.Bounds.X + Tall.Border.Left + Tall.Padding.Left;

            /// <summary>Gets the width of the content of the floater in one piece.</summary>
            internal double ContentWidth => Tall.Bounds.Width - InsetWidth;
        }

        /// <summary>The lines of one piece and where its content moves.</summary>
        /// <param name="FromLine">The identity of the first line of the piece.</param>
        /// <param name="ToLine">The identity of the first line after the piece.</param>
        /// <param name="LineTop">The top of the first line of the piece in the coordinates of the content in one piece.</param>
        /// <param name="LineBottom">The bottom of the last line of the piece in the coordinates of the content in one piece.</param>
        /// <param name="Dx">The distance the content moves to the right.</param>
        /// <param name="Dy">The distance the content moves down.</param>
        /// <param name="TextStart">The first UTF-16 offset of the piece.</param>
        /// <param name="TextEnd">The UTF-16 offset after the piece.</param>
        private readonly record struct PieceCut(int FromLine, int ToLine, double LineTop, double LineBottom, double Dx, double Dy, int TextStart, int TextEnd);
    }
}
