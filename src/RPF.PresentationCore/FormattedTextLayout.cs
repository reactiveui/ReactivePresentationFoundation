// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Line breaking, drawing and geometry for formatted text.</summary>
public partial class FormattedText
{
    /// <summary>The ellipsis appended to trimmed lines.</summary>
    private const string Ellipsis = "\u2026";

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>Gets a value indicating whether the text can be recorded as a single unmodified run.</summary>
    internal bool IsPlain =>
        _maxTextWidth <= 0 && _maxTextWidths is null && !Text.AsSpan().ContainsAny('\r', '\n') && AllStylesAreBase() && IsSingleDirection();

    /// <summary>Draws the text as plain single-style runs and decoration lines.</summary>
    /// <param name="context">The destination context.</param>
    /// <param name="origin">The text origin.</param>
    internal void DrawPieces(DrawingContext context, Point origin)
    {
        foreach (var piece in CreatePieces(origin))
        {
            if (piece.Text.Length > 0 && piece.Style.Foreground is { } brush)
            {
                FormattedText run = new(piece.Text, piece.Style.Culture, FlowDirection.LeftToRight, piece.Style.Face, piece.Style.Size, brush)
                {
                    PixelsPerDip = _pixelsPerDip,
                    ShapingOptions = ShapingOptions with { IsRightToLeft = piece.RightToLeft ?? ShapingOptions.IsRightToLeft },
                };
                if (piece.Style.Numbers is { } numbers)
                {
                    run.SetNumberSubstitution(numbers);
                }

                var baseline = TextServices.MeasureBaseline(piece.Text, piece.Style.Size, piece.Style.Face);
                context.DrawText(run, new(piece.X, piece.Y + piece.LineBaseline - baseline));
            }

            foreach (var line in GetDecorationLines(piece))
            {
                var pen = line.Pen ?? new Pen(line.Brush, line.Thickness);
                context.DrawLine(pen, new(line.Left, line.Y), new(line.Right, line.Y));
            }
        }
    }

    /// <summary>Resolves the decoration strokes of a piece.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>The strokes.</returns>
    private static List<DecorationLine> GetDecorationLines(in Piece piece)
    {
        List<DecorationLine> result = [];
        if (piece.Style.Decorations is not { Count: > 0 } decorations || piece.Width <= 0)
        {
            return result;
        }

        var metrics = TextServices.MeasureDecorationMetrics(piece.Style.Size, piece.Style.Face);
        var brush = piece.Style.Foreground ?? Brushes.Black;
        for (var index = 0; index < decorations.Count; index++)
        {
            var decoration = decorations[index];
            var recommended = decoration.Location == TextDecorationLocation.Underline ? metrics.UnderlineThickness : metrics.StrikethroughThickness;
            var position = decoration.Location switch
            {
                TextDecorationLocation.Underline => metrics.UnderlinePosition,
                TextDecorationLocation.Strikethrough => metrics.StrikethroughPosition,
                TextDecorationLocation.OverLine => metrics.StrikethroughThickness - piece.LineBaseline,
                _ => 0,
            };
            var thickness = Math.Abs((decoration.Pen?.Thickness ?? 1) * ResolveUnit(decoration.PenThicknessUnit, piece.Style.Size, recommended));
            var offset = ResolveUnit(decoration.PenOffsetUnit, piece.Style.Size, position) * decoration.PenOffset;
            var pen = decoration.Pen is { Brush: { } penBrush } ? new Pen(penBrush, thickness) : null;
            result.Add(new(piece.X, piece.X + piece.Width, piece.Y + piece.LineBaseline + position + offset, thickness, pen, brush));
        }

        return result;
    }

    /// <summary>Resolves a decoration unit multiplier.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="recommended">The font-recommended value.</param>
    /// <returns>The multiplier.</returns>
    private static double ResolveUnit(TextDecorationUnit unit, double fontSize, double recommended) => unit switch
    {
        TextDecorationUnit.FontRecommended => recommended,
        TextDecorationUnit.FontRenderingEmSize => fontSize,
        _ => 1,
    };

    /// <summary>Reverses the characters of a right-to-left piece into visual order.</summary>
    /// <param name="text">The piece text in logical order.</param>
    /// <returns>The characters from left to right.</returns>
    private static char[] ReverseText(string text)
    {
        var characters = text.ToCharArray();
        Array.Reverse(characters);
        return characters;
    }

    /// <summary>Checks that no character has been restyled.</summary>
    /// <returns>True when every character uses the base style.</returns>
    private bool AllStylesAreBase()
    {
        for (var index = 0; index < _styles.Length; index++)
        {
            if (!ReferenceEquals(_styles[index], _baseStyle))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the cached layout, rebuilding it when the measurer changed.</summary>
    /// <returns>The layout.</returns>
    private Layout GetLayout()
    {
        if (_layout is not null && ReferenceEquals(_layoutMeasurer, TextServices.Measurer))
        {
            return _layout;
        }

        _layoutMeasurer = TextServices.Measurer;
        _minWidth = null;
        _layout = BuildLayout();
        return _layout;
    }

    /// <summary>Breaks the text into lines.</summary>
    /// <returns>The layout.</returns>
    private Layout BuildLayout()
    {
        List<Line> lines = [];
        if (Text.Length == 0)
        {
            return new(lines, 0, 0, 0, 0);
        }

        var start = 0;
        while (true)
        {
            var found = Text.AsSpan(start).IndexOfAny('\r', '\n');
            var end = found < 0 ? Text.Length : start + found;
            AppendParagraph(lines, start, end);
            if (end >= Text.Length)
            {
                break;
            }

            start = end + 1;
            if (Text[end] == '\r' && start < Text.Length && Text[start] == '\n')
            {
                start++;
            }
        }

        Truncate(lines);
        var last = lines[^1];
        lines[^1] = last with { Width = last.Full };
        double width = 0;
        double full = 0;
        double height = 0;
        foreach (var line in lines)
        {
            width = Math.Max(width, line.Width);
            full = Math.Max(full, line.Full);
            height += line.Height;
        }

        return new(lines, width, full, height, lines[0].Baseline);
    }

    /// <summary>Appends the lines of one paragraph.</summary>
    /// <param name="lines">The destination.</param>
    /// <param name="start">The paragraph start.</param>
    /// <param name="end">The paragraph end.</param>
    private void AppendParagraph(List<Line> lines, int start, int end)
    {
        if (start == end)
        {
            lines.Add(MakeLine(start, 0, false));
            return;
        }

        var position = start;
        var take = 0;
        for (position = start; position < end; position += take)
        {
            var limit = GetLimit(lines.Count);
            take = limit <= 0 ? end - position : FitLength(position, end, limit);
            lines.Add(MakeLine(position, take, false));
        }
    }

    /// <summary>Finds how many characters fit on a line.</summary>
    /// <param name="position">The line start.</param>
    /// <param name="end">The paragraph end.</param>
    /// <param name="limit">The width limit.</param>
    /// <returns>The number of characters to take.</returns>
    private int FitLength(int position, int end, double limit)
    {
        var best = 0;
        var index = position;
        while (index < end)
        {
            var next = NextBreak(index, end);
            if (MeasureTrimmed(position, next - position) > limit)
            {
                break;
            }

            best = next - position;
            index = next;
        }

        if (best > 0)
        {
            return best;
        }

        if (_trimming != TextTrimming.None)
        {
            return NextBreak(position, end) - position;
        }

        var count = 1;
        while (position + count < end && Measure(position, count + 1) <= limit)
        {
            count++;
        }

        return count;
    }

    /// <summary>Finds the end of the word and trailing whitespace starting at an index.</summary>
    /// <param name="index">The start.</param>
    /// <param name="end">The paragraph end.</param>
    /// <returns>The index after the whitespace.</returns>
    private int NextBreak(int index, int end)
    {
        var position = index;
        while (position < end && !char.IsWhiteSpace(Text[position]))
        {
            position++;
        }

        while (position < end && char.IsWhiteSpace(Text[position]))
        {
            position++;
        }

        return position;
    }

    /// <summary>Gets the width limit of a line.</summary>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The limit, or zero when unlimited.</returns>
    private double GetLimit(int lineIndex) =>
        _maxTextWidths is { } widths ? widths[Math.Min(lineIndex, widths.Length - 1)] : _maxTextWidth;

    /// <summary>Gets the style of a character, clamped to the text.</summary>
    /// <param name="index">The character index.</param>
    /// <returns>The style.</returns>
    private Style StyleAt(int index) => _styles.Length == 0 ? _baseStyle : _styles[Math.Min(index, _styles.Length - 1)];

    /// <summary>Measures a range ignoring trailing whitespace.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The width.</returns>
    private double MeasureTrimmed(int start, int length)
    {
        var trimmed = length;
        while (trimmed > 0 && char.IsWhiteSpace(Text[start + trimmed - 1]))
        {
            trimmed--;
        }

        return Measure(start, trimmed);
    }

    /// <summary>Measures a range.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The width.</returns>
    private double Measure(int start, int length)
    {
        double height = 0;
        double baseline = 0;
        return Measure(start, length, ref height, ref baseline);
    }

    /// <summary>Measures a range, accumulating the tallest height and baseline.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="height">The tallest height.</param>
    /// <param name="baseline">The largest baseline.</param>
    /// <returns>The width.</returns>
    private double Measure(int start, int length, ref double height, ref double baseline)
    {
        if (length == 0)
        {
            var style = StyleAt(start);
            height = Math.Max(height, TextServices.MeasureFormatted(string.Empty, style.Size, style.Face).Height);
            baseline = Math.Max(baseline, TextServices.MeasureBaseline(string.Empty, style.Size, style.Face));
            return 0;
        }

        double width = 0;
        foreach (var (runStart, runLength) in GetRuns(start, length))
        {
            var style = _styles[runStart];
            var piece = Text.Substring(runStart, runLength);
            var size = TextRunServices.Measure(ShapeText(piece, style), style.Size, style.Face, WithLanguage(ShapingOptions, style));
            width += size.Width;
            height = Math.Max(height, size.Height);
            baseline = Math.Max(baseline, TextServices.MeasureBaseline(piece, style.Size, style.Face));
        }

        return width;
    }

    /// <summary>Splits a range into runs of identical style.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The run starts and lengths.</returns>
    private List<(int Start, int Length)> GetRuns(int start, int length)
    {
        List<(int Start, int Length)> runs = [];
        var end = start + length;
        var index = start;
        while (index < end)
        {
            var next = index + 1;
            while (next < end && ReferenceEquals(_styles[next], _styles[index]))
            {
                next++;
            }

            runs.Add((index, next - index));
            index = next;
        }

        return runs;
    }

    /// <summary>Creates a measured line.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The number of visible characters.</param>
    /// <param name="ellipsis">Whether the line ends with an ellipsis.</param>
    /// <returns>The line.</returns>
    private Line MakeLine(int start, int length, bool ellipsis)
    {
        double height = 0;
        double baseline = 0;
        var full = Measure(start, length, ref height, ref baseline);
        if (ellipsis)
        {
            var style = StyleAt(start + length - 1);
            full += TextServices.MeasureFormatted(Ellipsis, style.Size, style.Face).Width;
        }

        var trimmed = ellipsis ? full : MeasureTrimmed(start, length);
        if (_lineHeight > 0)
        {
            baseline = height > 0 ? _lineHeight * baseline / height : baseline;
            height = _lineHeight;
        }

        return new(start, length, trimmed, full, height, baseline, ellipsis);
    }

    /// <summary>Applies the line count and height limits.</summary>
    /// <param name="lines">The lines.</param>
    private void Truncate(List<Line> lines)
    {
        var allowed = Math.Min(_maxLineCount, lines.Count);
        double total = 0;
        var fit = 0;
        foreach (var line in lines)
        {
            total += line.Height;
            if (total > _maxTextHeight)
            {
                break;
            }

            fit++;
        }

        allowed = Math.Min(allowed, Math.Max(1, fit));
        if (allowed >= lines.Count)
        {
            return;
        }

        lines.RemoveRange(allowed, lines.Count - allowed);
        if (_trimming == TextTrimming.None)
        {
            return;
        }

        lines[^1] = Ellipsize(lines[^1], allowed - 1);
    }

    /// <summary>Shortens a line so it ends with an ellipsis.</summary>
    /// <param name="line">The line.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The trimmed line.</returns>
    private Line Ellipsize(in Line line, int lineIndex)
    {
        var length = line.Length;
        var limit = GetLimit(lineIndex);
        if (limit <= 0)
        {
            return MakeLine(line.Start, length, true);
        }

        var style = StyleAt(line.Start);
        var room = limit - TextServices.MeasureFormatted(Ellipsis, style.Size, style.Face).Width;
        while (length > 0 && Measure(line.Start, length) > room)
        {
            length--;
        }

        if (_trimming == TextTrimming.WordEllipsis)
        {
            length = BackToWord(line.Start, length);
        }

        while (length > 0 && char.IsWhiteSpace(Text[line.Start + length - 1]))
        {
            length--;
        }

        return MakeLine(line.Start, length, true);
    }

    /// <summary>Moves a cut back to a word boundary when one exists.</summary>
    /// <param name="start">The line start.</param>
    /// <param name="length">The candidate length.</param>
    /// <returns>The adjusted length.</returns>
    private int BackToWord(int start, int length)
    {
        var cut = length;
        while (cut > 0 && start + cut < Text.Length && !char.IsWhiteSpace(Text[start + cut]))
        {
            cut--;
        }

        return cut > 0 ? cut : length;
    }

    /// <summary>Measures the widest unbreakable word.</summary>
    /// <returns>The width.</returns>
    private double MeasureLongestWord()
    {
        double widest = 0;
        var index = 0;
        while (index < Text.Length)
        {
            if (char.IsWhiteSpace(Text[index]))
            {
                index++;
                continue;
            }

            var end = index;
            while (end < Text.Length && !char.IsWhiteSpace(Text[end]))
            {
                end++;
            }

            widest = Math.Max(widest, Measure(index, end - index));
            index = end;
        }

        return widest;
    }

    /// <summary>Gets the horizontal alignment offset of a line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The offset.</returns>
    private double GetAlignmentOffset(in Line line, int lineIndex)
    {
        var limit = GetLimit(lineIndex);
        var remaining = limit - line.Width;
        return limit <= 0 || remaining <= 0 ? 0 : TextAlignment switch
        {
            TextAlignment.Right => remaining,
            TextAlignment.Center => remaining * Half,
            _ => 0,
        };
    }

    /// <summary>Creates the positioned single-style pieces of every line.</summary>
    /// <param name="origin">The text origin.</param>
    /// <returns>The pieces.</returns>
    private List<Piece> CreatePieces(Point origin)
    {
        List<Piece> pieces = [];
        var layout = GetLayout();
        var bidi = UsesBidiLayout;
        var y = origin.Y;
        for (var lineIndex = 0; lineIndex < layout.Lines.Count; lineIndex++)
        {
            var line = layout.Lines[lineIndex];
            if (bidi)
            {
                AppendBidiPieces(pieces, line, lineIndex, origin, y);
                y += line.Height;
                continue;
            }

            AppendLinePieces(pieces, line, origin.X + GetAlignmentOffset(line, lineIndex), y, GetJustifyGap(line, lineIndex));
            y += line.Height;
        }

        return pieces;
    }

    /// <summary>Appends the pieces of a line that is not reordered, splitting it after its inner spaces when it is justified.</summary>
    /// <param name="pieces">The destination.</param>
    /// <param name="line">The line.</param>
    /// <param name="left">The left edge of the line.</param>
    /// <param name="y">The line top.</param>
    /// <param name="gap">The width added after each inner space.</param>
    private void AppendLinePieces(List<Piece> pieces, in Line line, double left, double y, double gap)
    {
        var x = left;
        var frame = new PieceFrame(y, gap, line.Start + GetTrimmedLength(line));
        var runs = line.Length == 0 ? [(line.Start, 0)] : GetRuns(line.Start, line.Length);
        for (var runIndex = 0; runIndex < runs.Count; runIndex++)
        {
            var (runStart, runLength) = runs[runIndex];
            var ellipsis = line.Ellipsis && runIndex == runs.Count - 1;
            x = AppendRunPieces(pieces, line, (runStart, runStart + runLength), ellipsis, frame, x);
        }
    }

    /// <summary>Appends the pieces of one run of a line.</summary>
    /// <param name="pieces">The destination.</param>
    /// <param name="line">The line.</param>
    /// <param name="run">The first character of the run and the end of the run.</param>
    /// <param name="ellipsis">Whether the ellipsis of the line follows the run.</param>
    /// <param name="frame">The vertical position and the justification of the line.</param>
    /// <param name="left">The left edge of the run.</param>
    /// <returns>The right edge of the run.</returns>
    private double AppendRunPieces(List<Piece> pieces, in Line line, (int Start, int End) run, bool ellipsis, in PieceFrame frame, double left)
    {
        var x = left;
        var style = StyleAt(run.Start);
        var segmentStart = run.Start;
        do
        {
            var segmentEnd = frame.Gap > 0 ? NextSegmentEnd(segmentStart, run.End) : run.End;
            var text = Text.Substring(segmentStart, segmentEnd - segmentStart);
            if (ellipsis && segmentEnd == run.End)
            {
                text += Ellipsis;
            }

            var width = TextRunServices.Measure(ShapeText(text, style), style.Size, style.Face, WithLanguage(ShapingOptions, style)).Width;
            if (frame.Gap > 0 && segmentEnd <= frame.Inner && segmentEnd > segmentStart && char.IsWhiteSpace(Text[segmentEnd - 1]))
            {
                width += frame.Gap;
            }

            pieces.Add(new(text, style, x, frame.Y, width, line.Height, line.Baseline));
            x += width;
            segmentStart = segmentEnd;
        }
        while (segmentStart < run.End);
        return x;
    }

    /// <summary>Finds the end of the segment that starts at an index: just after the next whitespace character, or the end of the run.</summary>
    /// <param name="start">The segment start.</param>
    /// <param name="runEnd">The end of the run.</param>
    /// <returns>The segment end.</returns>
    private int NextSegmentEnd(int start, int runEnd)
    {
        for (var index = start; index < runEnd; index++)
        {
            if (char.IsWhiteSpace(Text[index]))
            {
                return index + 1;
            }
        }

        return runEnd;
    }

    /// <summary>Gets the number of characters of a line without its trailing whitespace.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The length.</returns>
    private int GetTrimmedLength(in Line line)
    {
        var trimmed = line.Length;
        while (trimmed > 0 && char.IsWhiteSpace(Text[line.Start + trimmed - 1]))
        {
            trimmed--;
        }

        return trimmed;
    }

    /// <summary>Gets the width a justified line adds after each of its inner spaces.</summary>
    /// <param name="line">The line.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The width, or zero when the line is not justified: the last line of a paragraph, a trimmed line, or a line without inner spaces.</returns>
    private double GetJustifyGap(in Line line, int lineIndex)
    {
        var limit = GetLimit(lineIndex);
        var end = line.Start + line.Length;
        if (TextAlignment != TextAlignment.Justify || limit <= 0 || line.Ellipsis || end >= Text.Length || Text[end] is '\r' or '\n')
        {
            return 0;
        }

        var spaces = CountSpaces(line.Start, line.Start + GetTrimmedLength(line));
        var remaining = limit - line.Width;
        return spaces == 0 || remaining <= 0 ? 0 : remaining / spaces;
    }

    /// <summary>Counts the whitespace characters of a range.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="end">The end of the range.</param>
    /// <returns>The number of whitespace characters.</returns>
    private int CountSpaces(int start, int end)
    {
        var spaces = 0;
        for (var index = start; index < end; index++)
        {
            if (char.IsWhiteSpace(Text[index]))
            {
                spaces++;
            }
        }

        return spaces;
    }

    /// <summary>Builds glyph outlines and decoration rectangles.</summary>
    /// <param name="origin">The text origin.</param>
    /// <returns>The geometry.</returns>
    private Geometry CreateGlyphGeometry(Point origin)
    {
        GeometryGroup group = new();
        foreach (var piece in CreatePieces(origin))
        {
            if (TryBuildGlyphRun(piece) is { } run && run.BuildGeometry() is { } outline && !outline.IsEmpty())
            {
                group.Children.Add(outline);
            }

            foreach (var line in GetDecorationLines(piece))
            {
                group.Children.Add(new RectangleGeometry(new Rect(line.Left, line.Y - (line.Thickness * Half), line.Right - line.Left, line.Thickness)));
            }
        }

        return group.Children.Count == 0 ? Geometry.Empty : group;
    }

    /// <summary>Creates a glyph run for a piece when its typeface has glyph data.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>The glyph run, or null.</returns>
    private GlyphRun? TryBuildGlyphRun(in Piece piece)
    {
        if (piece.Text.Length == 0 || !piece.Style.Face.TryGetGlyphTypeface(out var face))
        {
            return null;
        }

        var map = face.CharacterToGlyphMap;
        var widths = face.AdvanceWidths;
        List<ushort> glyphs = [];
        List<double> advances = [];
        foreach (var character in piece.RightToLeft == true ? ReverseText(piece.Text) : piece.Text.ToCharArray())
        {
            var glyph = map.TryGetValue(character, out var index) ? index : (ushort)0;
            glyphs.Add(glyph);
            advances.Add(widths.TryGetValue(glyph, out var advance) ? advance * piece.Style.Size : 0);
        }

        return new(face, 0, false, piece.Style.Size, (float)_pixelsPerDip, glyphs, new(piece.X, piece.Y + piece.LineBaseline), advances, null!, piece.Text.ToCharArray(), null!, null!, null!, null!);
    }

    /// <summary>Builds the union of the rectangles covering a character range.</summary>
    /// <param name="origin">The origin.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    /// <returns>The geometry, or null when nothing is covered.</returns>
    private PathGeometry? CreateHighlightGeometry(Point origin, int startIndex, int count)
    {
        if (UsesBidiLayout)
        {
            return CreateBidiHighlightGeometry(origin, startIndex, count);
        }

        PathGeometry? result = null;
        var layout = GetLayout();
        var y = origin.Y;
        for (var lineIndex = 0; lineIndex < layout.Lines.Count; lineIndex++)
        {
            var line = layout.Lines[lineIndex];
            var from = Math.Max(line.Start, startIndex);
            var to = Math.Min(line.Start + line.Length, startIndex + count);
            if (from < to)
            {
                var left = origin.X + GetAlignmentOffset(line, lineIndex);
                var gap = GetJustifyGap(line, lineIndex);
                var inner = line.Start + GetTrimmedLength(line);
                var before = Measure(line.Start, from - line.Start) + (gap * CountSpaces(line.Start, Math.Min(from, inner)));
                var covered = Measure(from, to - from) + (gap * CountSpaces(from, Math.Min(to, inner)));
                var rectangle = new Rect(left + before, y, covered, line.Height);
                RectangleGeometry geometry = new(rectangle);
                result = result is null ? PathGeometry.CreateFromGeometry(geometry) : Geometry.Combine(result, geometry, GeometryCombineMode.Union, null);
            }

            y += line.Height;
        }

        return result?.IsEmpty() == false ? result : null;
    }

    /// <summary>A formatted line.</summary>
    /// <param name="Start">The first character.</param>
    /// <param name="Length">The number of visible characters.</param>
    /// <param name="Width">The width without trailing whitespace.</param>
    /// <param name="Full">The width including trailing whitespace.</param>
    /// <param name="Height">The line height.</param>
    /// <param name="Baseline">The baseline offset.</param>
    /// <param name="Ellipsis">Whether the line ends with an ellipsis.</param>
    private readonly record struct Line(int Start, int Length, double Width, double Full, double Height, double Baseline, bool Ellipsis);

    /// <summary>The vertical position and the justification of a line.</summary>
    /// <param name="Y">The line top.</param>
    /// <param name="Gap">The width added after each inner space.</param>
    /// <param name="Inner">The end of the line without its trailing whitespace.</param>
    private readonly record struct PieceFrame(double Y, double Gap, int Inner);

    /// <summary>A positioned single-style piece of a line.</summary>
    /// <param name="Text">The piece text.</param>
    /// <param name="Style">The piece style.</param>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The line top.</param>
    /// <param name="Width">The width.</param>
    /// <param name="LineHeight">The line height.</param>
    /// <param name="LineBaseline">The line baseline offset.</param>
    private readonly record struct Piece(string Text, Style Style, double X, double Y, double Width, double LineHeight, double LineBaseline)
    {
        /// <summary>Gets the direction the piece is shaped in, or null outside bidirectional lines.</summary>
        internal bool? RightToLeft { get; init; }

        /// <summary>Gets the first source character of the piece.</summary>
        internal int Start { get; init; }

        /// <summary>Gets the number of source characters of the piece, without an appended ellipsis.</summary>
        internal int SourceLength { get; init; }
    }

    /// <summary>A resolved decoration stroke.</summary>
    /// <param name="Left">The left edge.</param>
    /// <param name="Right">The right edge.</param>
    /// <param name="Y">The stroke center.</param>
    /// <param name="Thickness">The thickness.</param>
    /// <param name="Pen">The explicit pen, or null.</param>
    /// <param name="Brush">The fallback brush.</param>
    private readonly record struct DecorationLine(double Left, double Right, double Y, double Thickness, Pen? Pen, Brush Brush);

    /// <summary>The appearance of a run of characters.</summary>
    /// <param name="Face">The typeface.</param>
    /// <param name="Size">The font size.</param>
    /// <param name="Culture">The culture.</param>
    /// <param name="Numbers">The number substitution.</param>
    /// <param name="Foreground">The foreground brush.</param>
    /// <param name="Decorations">The text decorations.</param>
    private sealed record Style(
        Typeface Face,
        double Size,
        Globalization.CultureInfo Culture,
        NumberSubstitution? Numbers,
        Brush? Foreground,
        TextDecorationCollection? Decorations);

    /// <summary>The result of breaking text into lines.</summary>
    /// <param name="Lines">The lines.</param>
    /// <param name="Width">The width.</param>
    /// <param name="WidthIncludingTrailingWhitespace">The width including trailing whitespace.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Baseline">The first baseline.</param>
    private sealed record Layout(List<Line> Lines, double Width, double WidthIncludingTrailingWhitespace, double Height, double Baseline);
}
