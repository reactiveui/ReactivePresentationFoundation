// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Resolves the direction of fetched pieces and shapes their text, producing the segments the line breaker works on.</summary>
internal static class LinePreparer
{
    /// <summary>Resolves embedding levels, splits text at level changes and shapes it.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="pieces">The fetched pieces in logical order.</param>
    /// <param name="bidiText">The text for the bidirectional analysis.</param>
    /// <returns>The shaped segments in logical order.</returns>
    internal static List<LineSegment> Prepare(LineContext context, List<LineSegment> pieces, string bidiText)
    {
        var paragraphLevel = context.IsRightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
        var levels = bidiText.Length == 0 ? [] : Bidi.GetLevels(bidiText, context.IsRightToLeft);
        List<LineSegment> segments = [with(pieces.Count)];
        foreach (var piece in pieces)
        {
            if (piece.Kind == LineSegmentKind.Text)
            {
                AddShaped(context, segments, piece, levels, paragraphLevel);
                continue;
            }

            piece.Level = piece.Kind is LineSegmentKind.Embedded or LineSegmentKind.Tab && piece.BidiStart < levels.Length ? levels[piece.BidiStart] : paragraphLevel;
            segments.Add(piece);
        }

        return segments;
    }

    /// <summary>Splits a text piece at level changes and shapes each part.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="segments">Receives the segments.</param>
    /// <param name="piece">The text piece.</param>
    /// <param name="levels">The embedding levels of the line.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    private static void AddShaped(LineContext context, List<LineSegment> segments, LineSegment piece, byte[] levels, byte paragraphLevel)
    {
        var shapeText = DigitSubstitution.Apply(piece.Text, piece.Properties!);
        var start = 0;
        while (start < piece.Text.Length)
        {
            var level = piece.BidiStart + start < levels.Length ? levels[piece.BidiStart + start] : paragraphLevel;
            var end = start + 1;
            while (end < piece.Text.Length && piece.BidiStart + end < levels.Length && levels[piece.BidiStart + end] == level)
            {
                end++;
            }

            ShapePart(context, segments, (piece, shapeText), start, end - start, level);
            start = end;
        }
    }

    /// <summary>Shapes a part of a text piece that has one level.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="segments">Receives the segments.</param>
    /// <param name="source">The text piece and the text that is shaped for it, which differs from its characters only in substituted digits.</param>
    /// <param name="start">The first character of the part.</param>
    /// <param name="length">The number of characters of the part.</param>
    /// <param name="level">The embedding level.</param>
    private static void ShapePart(LineContext context, List<LineSegment> segments, (LineSegment Piece, string ShapeText) source, int start, int length, byte level)
    {
        var piece = source.Piece;
        var whole = start == 0 && length == piece.Text.Length;
        var text = whole ? piece.Text : piece.Text.Substring(start, length);
        var properties = piece.Properties!;
        var shaped = LineShaping.Shape(whole ? source.ShapeText : source.ShapeText.Substring(start, length), properties, Bidi.IsRightToLeft(level), context.Units);
        var offset = 0;
        foreach (var run in shaped)
        {
            var segment = new LineSegment(LineSegmentKind.Text, piece.Run, piece.Index + start + offset, run.Length, properties)
            {
                Text = shaped.Count == 1 ? text : text.Substring(offset, run.Length),
                Shaped = run,
                Effects = piece.Effects,
                Level = level,
                Width = run.GetTotalWidth(),
            };
            segments.Add(segment);
            offset += run.Length;
        }
    }
}
