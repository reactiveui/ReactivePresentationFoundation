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
            if (!IsControl(piece.Text[start]))
            {
                while (end < piece.Text.Length && piece.BidiStart + end < levels.Length && levels[piece.BidiStart + end] == level && !IsControl(piece.Text[end]))
                {
                    end++;
                }
            }

            ShapePart(context, segments, (piece, shapeText), start, end - start, level);
            start = end;
        }
    }

    /// <summary>Counts the leading space clusters in a shaped run.</summary>
    /// <param name="run">The shaped clusters.</param>
    /// <param name="text">The source text.</param>
    /// <param name="offset">The run start.</param>
    /// <returns>The number of initial spaces.</returns>
    private static int LeadingSpaces(ShapedRunData run, string text, int offset)
    {
        var spaces = 0;
        while (spaces < run.ClusterCount && text[offset + run.GetClusterStart(spaces)] is ' ' or '\u00A0')
        {
            spaces++;
        }

        return spaces;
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
        if (length == 1 && IsControl(text[0]))
        {
            var control = ShapeControl(text[0], properties, level);
            segments.Add(new(LineSegmentKind.Text, piece.Run, piece.Index + start, length, properties)
            {
                Text = text,
                Shaped = control,
                Effects = piece.Effects,
                Level = level,
            });
            return;
        }

        var input = ReferenceEquals(piece.Text, source.ShapeText) ? text : source.ShapeText.Substring(start, length);
        var shaped = LineShaping.Shape(input, properties, Bidi.IsRightToLeft(level), context.Units);
        var offset = 0;
        foreach (var run in shaped)
        {
            // Keep leading spaces separately addressable in indexed runs. A simple
            // drawing can use the unsplit shape if both parts stay on the line.
            var spaces = LeadingSpaces(run, text, offset);
            if (spaces > 0 && spaces < run.ClusterCount)
            {
                Append(run.Slice(0, spaces));
                segments[^1].UnsplitShape = run;
                Append(run.Slice(spaces, run.ClusterCount - spaces));
            }
            else
            {
                Append(run);
            }
        }

        void Append(ShapedRunData run)
        {
            var segment = new LineSegment(LineSegmentKind.Text, piece.Run, piece.Index + start + offset, run.Length, properties)
            {
                Text = run.Length == text.Length ? text : text.Substring(offset, run.Length),
                Shaped = run,
                Effects = piece.Effects,
                Level = level,
                Width = run.GetTotalWidth(),
            };
            segments.Add(segment);
            offset += run.Length;
        }
    }

    /// <summary>Preserves an invisible source position without a missing-glyph advance.</summary>
    /// <param name="value">The control.</param>
    /// <param name="properties">The text properties.</param>
    /// <param name="level">The embedding level.</param>
    /// <returns>The zero-width control run.</returns>
    private static ShapedRunData ShapeControl(char value, TextRunProperties properties, byte level)
    {
        _ = TextFaceResolver.TryResolve(properties.Typeface, out var face);
        GlyphData? glyphs = value != '\u00AD' && face is not null && face.CharacterToGlyphMap.TryGetValue(' ', out var space)
            ? new GlyphData([space], [0], [0])
            : null;
        return new(face, 1, Bidi.IsRightToLeft(level), [0], [0], glyphs);
    }

    /// <summary>Identifies standalone invisible controls with source positions of their own.</summary>
    /// <param name="value">The source character.</param>
    /// <returns>Whether to keep the control separate from the surrounding glyphs.</returns>
    private static bool IsControl(char value) => value is '\u00AD' or '\u200B' or '\u2060' or '\uFEFF';
}
