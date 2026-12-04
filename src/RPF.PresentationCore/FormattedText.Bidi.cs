// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/FormattedText.cs.
namespace System.Windows.Media;

/// <content>Bidirectional line order, right-to-left placement from the right edge and the shaping options of runs.</content>
public partial class FormattedText
{
    /// <summary>The resolved embedding levels, or null when every level is zero.</summary>
    private byte[]? _levels;

    /// <summary>Whether <see cref="_levels"/> belongs to the current text and flow direction.</summary>
    private bool _levelsResolved;

    /// <summary>Gets or sets the shaping options of every run; a direction makes the text one run that is not analyzed.</summary>
    internal TextShapingOptions ShapingOptions
    {
        get;
        set
        {
            field = value;
            _levelsResolved = false;
            InvalidateLayout();
        }
    }

    /// <summary>Gets the level of the paragraphs.</summary>
    private byte ParagraphLevel => _flowDirection == FlowDirection.RightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;

    /// <summary>Gets whether the lines are ordered by the bidirectional algorithm, which is also the case for every right-to-left paragraph.</summary>
    private bool UsesBidiLayout => ShapingOptions.IsRightToLeft is null && (_flowDirection == FlowDirection.RightToLeft || GetLevels() is not null);

    /// <summary>Gets the left edge of a plain text: right-to-left text ends at the origin, as WPF places a line formatted with a paragraph width of zero.</summary>
    /// <param name="origin">The origin passed to the drawing context.</param>
    /// <returns>The top-left corner of the drawn run.</returns>
    internal Point GetPlainOrigin(Point origin) =>
        _flowDirection == FlowDirection.RightToLeft ? new(origin.X - WidthIncludingTrailingWhitespace, origin.Y) : origin;

    /// <summary>Gets the shaping options of a plain text, with the direction of its single run.</summary>
    /// <returns>The options.</returns>
    internal TextShapingOptions GetPlainShapingOptions()
    {
        if (!UsesBidiLayout)
        {
            return WithLanguage(ShapingOptions, _baseStyle);
        }

        var levels = GetLineLevels(0, Text.Length);
        return WithLanguage(ShapingOptions with { IsRightToLeft = Bidi.IsRightToLeft(levels.Length == 0 ? ParagraphLevel : levels[0]) }, _baseStyle);
    }

    /// <summary>Gets whether the single line of the text is one directional run.</summary>
    /// <returns>True when the text can be drawn as one run.</returns>
    private bool IsSingleDirection()
    {
        if (!UsesBidiLayout)
        {
            return true;
        }

        var levels = GetLineLevels(0, Text.Length);
        return levels.AsSpan().IndexOfAnyExcept(levels.Length == 0 ? ParagraphLevel : levels[0]) < 0;
    }

    /// <summary>Gets the embedding levels of the text, resolving them once per text and flow direction.</summary>
    /// <returns>The levels, or null when every level is zero.</returns>
    private byte[]? GetLevels()
    {
        if (!_levelsResolved)
        {
            _levels = ResolveLevels();
            _levelsResolved = true;
        }

        return _levels;
    }

    /// <summary>Resolves the levels of every paragraph; line breaks take the paragraph level.</summary>
    /// <returns>The levels, or null when every level is zero.</returns>
    private byte[]? ResolveLevels()
    {
        var rightToLeft = _flowDirection == FlowDirection.RightToLeft;
        if (ShapingOptions.IsRightToLeft is not null || !Bidi.RequiresAnalysis(Text, rightToLeft))
        {
            return null;
        }

        var levels = new byte[Text.Length];
        var start = 0;
        while (start <= Text.Length)
        {
            var found = Text.AsSpan(start).IndexOfAny('\r', '\n');
            var end = found < 0 ? Text.Length : start + found;
            Bidi.GetLevels(Text.AsSpan(start, end - start), rightToLeft).CopyTo(levels, start);
            if (end >= Text.Length)
            {
                break;
            }

            levels[end] = ParagraphLevel;
            start = end + 1;
        }

        return levels;
    }

    /// <summary>Gets the levels of a line after rule L1.</summary>
    /// <param name="start">The line start.</param>
    /// <param name="length">The line length.</param>
    /// <returns>The levels of the line.</returns>
    private byte[] GetLineLevels(int start, int length)
    {
        var levels = new byte[length];
        if (GetLevels() is { } all)
        {
            all.AsSpan(start, length).CopyTo(levels);
        }

        Bidi.ResetWhitespaceLevels(Text.AsSpan(start, length), levels, ParagraphLevel);
        return levels;
    }

    /// <summary>Splits the style runs of a line at level boundaries.</summary>
    /// <param name="start">The line start.</param>
    /// <param name="length">The line length.</param>
    /// <returns>The segments in logical order, with absolute starts.</returns>
    private List<BidiRun> GetLineSegments(int start, int length)
    {
        var levels = GetLineLevels(start, length);
        List<BidiRun> segments = [];
        foreach (var (runStart, runLength) in GetRuns(start, length))
        {
            foreach (var run in Bidi.GetRuns(levels.AsSpan(runStart - start, runLength)))
            {
                segments.Add(run with { Start = runStart + run.Start });
            }
        }

        return segments;
    }

    /// <summary>Orders segments from the leading edge of the paragraph: left to right, or right to left in a right-to-left paragraph.</summary>
    /// <param name="segments">The segments in logical order.</param>
    /// <returns>The segments in the order they are placed from the leading edge.</returns>
    private List<BidiRun> GetLeadingOrder(List<BidiRun> segments)
    {
        var levels = new byte[segments.Count];
        for (var index = 0; index < levels.Length; index++)
        {
            levels[index] = segments[index].Level;
        }

        var order = Bidi.GetVisualOrder(levels);
        var rightToLeft = _flowDirection == FlowDirection.RightToLeft;
        var result = new List<BidiRun>(order.Length);
        for (var index = 0; index < order.Length; index++)
        {
            result.Add(segments[order[rightToLeft ? order.Length - 1 - index : index]]);
        }

        return result;
    }

    /// <summary>Measures a run with the shaping options of the text and a direction.</summary>
    /// <param name="text">The run text.</param>
    /// <param name="style">The run style.</param>
    /// <param name="rightToLeft">The run direction, or null.</param>
    /// <returns>The advance width.</returns>
    private double MeasureRun(string text, Style style, bool? rightToLeft) =>
        TextRunServices.Measure(ShapeText(text, style), style.Size, style.Face, WithLanguage(ShapingOptions with { IsRightToLeft = rightToLeft ?? ShapingOptions.IsRightToLeft }, style)).Width;

    /// <summary>Places the segments of a line in visual order, from the right edge of the paragraph width when the paragraph runs from right to left.</summary>
    /// <param name="pieces">The destination.</param>
    /// <param name="line">The line.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <param name="origin">The text origin.</param>
    /// <param name="y">The line top.</param>
    private void AppendBidiPieces(List<Piece> pieces, in Line line, int lineIndex, Point origin, double y)
    {
        var rightToLeft = _flowDirection == FlowDirection.RightToLeft;
        var offset = GetAlignmentOffset(line, lineIndex);
        var leftEdge = origin.X + offset;
        var rightEdge = origin.X + GetLimit(lineIndex) - offset;
        if (line.Length == 0)
        {
            pieces.Add(new(string.Empty, StyleAt(line.Start), rightToLeft ? rightEdge : leftEdge, y, 0, line.Height, line.Baseline) { Start = line.Start });
            return;
        }

        var u = 0.0;
        foreach (var segment in GetLeadingOrder(GetLineSegments(line.Start, line.Length)))
        {
            var text = Text.Substring(segment.Start, segment.Length);
            if (line.Ellipsis && segment.End == line.Start + line.Length)
            {
                text += Ellipsis;
            }

            var style = StyleAt(segment.Start);
            var width = MeasureRun(text, style, segment.IsRightToLeft);
            var x = rightToLeft ? rightEdge - u - width : leftEdge + u;
            pieces.Add(new(text, style, x, y, width, line.Height, line.Baseline) { RightToLeft = segment.IsRightToLeft, Start = segment.Start, SourceLength = segment.Length });
            u += width;
        }
    }

    /// <summary>Builds the highlight of a character range from the placed segments of every line.</summary>
    /// <param name="origin">The origin.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    /// <returns>The geometry, or null when nothing is covered.</returns>
    private PathGeometry? CreateBidiHighlightGeometry(Point origin, int startIndex, int count)
    {
        PathGeometry? result = null;
        foreach (var piece in CreatePieces(origin))
        {
            var from = Math.Max(piece.Start, startIndex);
            var to = Math.Min(piece.Start + piece.SourceLength, startIndex + count);
            if (from >= to)
            {
                continue;
            }

            var before = MeasureRun(Text[piece.Start..from], piece.Style, piece.RightToLeft);
            var width = MeasureRun(Text[from..to], piece.Style, piece.RightToLeft);
            var left = piece.RightToLeft == true ? piece.X + piece.Width - before - width : piece.X + before;
            RectangleGeometry geometry = new(new Rect(left, piece.Y, width, piece.LineHeight));
            result = result is null ? PathGeometry.CreateFromGeometry(geometry) : Geometry.Combine(result, geometry, GeometryCombineMode.Union, null);
        }

        return result?.IsEmpty() == false ? result : null;
    }
}
