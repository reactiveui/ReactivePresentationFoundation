// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>
/// Places the runs of a line that is right to left, bidirectional or justified. Positions are measured from the leading edge of the paragraph: a
/// right-to-left text box is mirrored as in WPF, so its leading edge is on the right of the screen and its runs are flipped back when drawn.
/// </content>
public partial class TextBox
{
    /// <summary>The runs of a line that is not placed, which callers only read.</summary>
    private static readonly List<TextBoxRun> NoRuns = [];

    /// <summary>The text whose levels are cached.</summary>
    private string _levelText;

    /// <summary>The flow direction the levels were resolved for.</summary>
    private FlowDirection _levelDirection;

    /// <summary>The cached levels of the text, empty when every level is zero.</summary>
    private byte[] _levels = [];

    /// <summary>Gets whether a run advances towards increasing local coordinates.</summary>
    /// <param name="run">The run.</param>
    /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
    /// <returns>Whether the logical start of the run is at its left edge.</returns>
    private static bool IsForward(in TextBoxRun run, bool rightToLeft) => Bidi.IsRightToLeft(run.Level) == rightToLeft;

    /// <summary>Splits a line at level changes, and at the edges of white space when it is justified.</summary>
    /// <param name="text">The text.</param>
    /// <param name="line">The visual line.</param>
    /// <param name="levels">The levels of the line.</param>
    /// <param name="justify">Whether the line is justified.</param>
    /// <returns>The segments in logical order.</returns>
    private static List<BidiRun> SplitLine(string text, TextBoxVisualLine line, byte[] levels, bool justify)
    {
        List<BidiRun> segments = [];
        var start = line.Start;
        for (var index = line.Start + 1; index <= line.End; index++)
        {
            var boundary = index == line.End || levels[index - line.Start] != levels[index - line.Start - 1]
                || (justify && char.IsWhiteSpace(text[index]) != char.IsWhiteSpace(text[index - 1]));
            if (!boundary)
            {
                continue;
            }

            segments.Add(new(start, index - start, levels[start - line.Start]));
            start = index;
        }

        return segments;
    }

    /// <summary>Gets the levels of the text by paragraph, or an empty array when every level is zero.</summary>
    /// <returns>The levels.</returns>
    private byte[] GetTextLevels()
    {
        var text = EditingText;
        if (ReferenceEquals(text, _levelText) && _levelDirection == FlowDirection)
        {
            return _levels;
        }

        _levelText = text;
        _levelDirection = FlowDirection;
        _levels = [];
        var rightToLeft = FlowDirection == FlowDirection.RightToLeft;
        if (!Bidi.RequiresAnalysis(text, rightToLeft))
        {
            return _levels;
        }

        _levels = new byte[text.Length];
        var start = 0;
        while (start <= text.Length)
        {
            var found = text.AsSpan(start).IndexOfAny('\r', '\n');
            var end = found < 0 ? text.Length : start + found;
            Bidi.GetLevels(text.AsSpan(start, end - start), rightToLeft).CopyTo(_levels, start);
            if (end >= text.Length)
            {
                break;
            }

            _levels[end] = rightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
            start = end + 1;
        }

        return _levels;
    }

    /// <summary>Places the runs of a line, or returns no runs for a left-to-right line without right-to-left text that is not justified.</summary>
    /// <param name="line">The visual line.</param>
    /// <returns>The runs in logical order with their positions relative to the text origin.</returns>
    private List<TextBoxRun> PlaceLine(TextBoxVisualLine line)
    {
        var rightToLeft = FlowDirection == FlowDirection.RightToLeft;
        var justify = TextAlignment == TextAlignment.Justify && !line.EndsParagraph && double.IsFinite(AlignmentWidth);
        var all = GetTextLevels();
        if (all.Length == 0 && !rightToLeft && !justify)
        {
            return NoRuns;
        }

        var paragraphLevel = rightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
        var levels = GetLineLevels(line, all, paragraphLevel);
        if (line.Length == 0)
        {
            return [new(line.Start, 0, paragraphLevel, AlignmentOffset(0), 0)];
        }

        var runs = new List<TextBoxRun>();
        foreach (var segment in SplitLine(EditingText, line, levels, justify))
        {
            runs.Add(new(segment.Start, segment.Length, segment.Level, 0, WidthOf(EditingText.AsSpan(segment.Start, segment.Length))));
        }

        if (justify)
        {
            JustifyRuns(runs, line);
        }

        return PositionRuns(runs, rightToLeft);
    }

    /// <summary>Gets the levels of a line after rule L1.</summary>
    /// <param name="line">The visual line.</param>
    /// <param name="all">The levels of the text, or an empty array.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    /// <returns>The levels of the line.</returns>
    private byte[] GetLineLevels(TextBoxVisualLine line, byte[] all, byte paragraphLevel)
    {
        var levels = new byte[line.Length];
        if (all.Length > 0)
        {
            all.AsSpan(line.Start, line.Length).CopyTo(levels);
        }

        Bidi.ResetWhitespaceLevels(EditingText.AsSpan(line.Start, line.Length), levels, paragraphLevel);
        return levels;
    }

    /// <summary>Widens the interior spaces of a justified line so that it fills the viewport.</summary>
    /// <param name="runs">The runs in logical order.</param>
    /// <param name="line">The visual line.</param>
    private void JustifyRuns(List<TextBoxRun> runs, TextBoxVisualLine line)
    {
        var width = 0.0;
        var spaces = 0;
        var visibleEnd = line.Start + EditingText.AsSpan(line.Start, line.Length).TrimEnd().Length;
        foreach (var run in runs)
        {
            width += run.Start < visibleEnd ? run.Width : 0;
            spaces += IsJustificationSpace(run, line) ? run.Length : 0;
        }

        var extra = AlignmentWidth - width;
        if (spaces == 0 || extra <= 0)
        {
            return;
        }

        for (var index = 0; index < runs.Count; index++)
        {
            if (IsJustificationSpace(runs[index], line))
            {
                runs[index] = runs[index] with { Width = runs[index].Width + (extra * runs[index].Length / spaces) };
            }
        }
    }

    /// <summary>Gets whether a run is interior white space of its line.</summary>
    /// <param name="run">The run.</param>
    /// <param name="line">The visual line.</param>
    /// <returns>Whether justification widens the run.</returns>
    private bool IsJustificationSpace(in TextBoxRun run, TextBoxVisualLine line) =>
        run.Start > line.Start && run.End < line.End && EditingText.AsSpan(run.Start, run.Length).IndexOfAnyExcept(' ', '\u3000') < 0;

    /// <summary>Assigns positions in visual order from the leading edge, after the alignment offset.</summary>
    /// <param name="runs">The runs in logical order.</param>
    /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
    /// <returns>The positioned runs in logical order.</returns>
    private List<TextBoxRun> PositionRuns(List<TextBoxRun> runs, bool rightToLeft)
    {
        var levels = new byte[runs.Count];
        var width = 0.0;
        for (var index = 0; index < runs.Count; index++)
        {
            levels[index] = runs[index].Level;
            width += runs[index].Width;
        }

        var order = Bidi.GetVisualOrder(levels);
        var x = AlignmentOffset(width);
        for (var index = 0; index < order.Length; index++)
        {
            var logical = order[rightToLeft ? order.Length - 1 - index : index];
            runs[logical] = runs[logical] with { X = x };
            x += runs[logical].Width;
        }

        return runs;
    }

    /// <summary>Gets the caret position of a character index on a placed line.</summary>
    /// <param name="runs">The placed runs.</param>
    /// <param name="index">The character index.</param>
    /// <returns>The position relative to the text origin.</returns>
    private double GetRunCaretX(List<TextBoxRun> runs, int index)
    {
        var rightToLeft = FlowDirection == FlowDirection.RightToLeft;
        foreach (var run in runs)
        {
            if (index <= run.Start || index < run.End)
            {
                var prefix = WidthOf(EditingText.AsSpan(run.Start, Math.Max(0, index - run.Start)));
                prefix = run.Length == 0 ? 0 : Math.Min(prefix, run.Width);
                return IsForward(run, rightToLeft) ? run.X + prefix : run.X + run.Width - prefix;
            }
        }

        var last = runs[^1];
        return IsForward(last, rightToLeft) ? last.X + last.Width : last.X;
    }

    /// <summary>Gets the position of the logical end of a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The position relative to the text origin.</returns>
    private double GetRunTrailingX(in TextBoxRun run) => IsForward(run, FlowDirection == FlowDirection.RightToLeft) ? run.X + run.Width : run.X;

    /// <summary>Gets the character index at a position of a placed line.</summary>
    /// <param name="runs">The placed runs.</param>
    /// <param name="x">The position relative to the text origin.</param>
    /// <returns>The character index.</returns>
    private int GetRunIndexAt(List<TextBoxRun> runs, double x)
    {
        var rightToLeft = FlowDirection == FlowDirection.RightToLeft;
        var nearest = runs[0];
        var distance = double.PositiveInfinity;
        foreach (var run in runs)
        {
            var away = x < run.X ? run.X - x : Math.Max(0, x - run.X - run.Width);
            if (away < distance)
            {
                nearest = run;
                distance = away;
            }
        }

        var clamped = Math.Clamp(x, nearest.X, nearest.X + nearest.Width);
        var relative = IsForward(nearest, rightToLeft) ? clamped - nearest.X : nearest.X + nearest.Width - clamped;
        var column = ColumnAt(EditingText.AsSpan(nearest.Start, nearest.Length), relative, nearest.Width);
        return nearest.Start + column;
    }

    /// <summary>Gets the character index at a position of a placed line, or -1 outside its runs when not snapping.</summary>
    /// <param name="runs">The placed runs.</param>
    /// <param name="x">The position relative to the text origin.</param>
    /// <param name="snapToText">Whether a position outside the runs maps to the nearest character.</param>
    /// <returns>The character index, or -1.</returns>
    private int GetPlacedIndex(List<TextBoxRun> runs, double x, bool snapToText)
    {
        var left = double.PositiveInfinity;
        var right = double.NegativeInfinity;
        foreach (var run in runs)
        {
            left = Math.Min(left, run.X);
            right = Math.Max(right, run.X + run.Width);
        }

        return !snapToText && (x < left || x > right) ? -1 : GetRunIndexAt(runs, x);
    }

    /// <summary>Draws a placed line: the selection of each run, the runs in their directions and the caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="visualLine">The visual line.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <param name="originX">The horizontal text origin.</param>
    /// <param name="y">The line top.</param>
    /// <returns>False when the line is not placed and draws as one left-to-right run.</returns>
    private bool TryDrawPlacedLine(DrawingContext drawingContext, TextBoxVisualLine visualLine, int lineIndex, double originX, double y)
    {
        var runs = PlaceLine(visualLine);
        if (runs.Count == 0)
        {
            return false;
        }

        var selectionStart = SelectionStart;
        var selectionEnd = IsSelectionVisible ? SelectionStart + SelectionLength : selectionStart;
        foreach (var run in runs)
        {
            var from = Math.Max(run.Start, selectionStart);
            var to = Math.Min(run.End, selectionEnd);
            if (to > from)
            {
                var left = GetRunCaretX(runs, from);
                var right = to == run.End ? GetRunTrailingX(run) : GetRunCaretX(runs, to);
                drawingContext.PushOpacity(SelectionOpacity);
                drawingContext.DrawRectangle(SelectionBrush, null, new(originX + Math.Min(left, right), y, Math.Abs(right - left), LineHeight));
                drawingContext.Pop();
            }

            if (run.Length > 0)
            {
                DrawRunText(drawingContext, runs, run, new(originX, y), (from, to));
            }
        }

        DrawPlacedSpellingErrors(drawingContext, runs, originX, y);
        DrawImeUnderline(drawingContext, visualLine, EditingText.AsSpan(visualLine.Start, visualLine.Length), originX + runs[0].X, y);
        if (!IsCaretVisible || !IsCaretOnLine(lineIndex))
        {
            return true;
        }

        drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(originX + GetRunCaretX(runs, _caret), y, CaretWidth, LineHeight));
        return true;
    }

    /// <summary>A run of a placed line.</summary>
    /// <param name="Start">The first character index.</param>
    /// <param name="Length">The number of characters.</param>
    /// <param name="Level">The embedding level.</param>
    /// <param name="X">The left edge relative to the text origin.</param>
    /// <param name="Width">The width, including justification.</param>
    private readonly record struct TextBoxRun(int Start, int Length, byte Level, double X, double Width)
    {
        /// <summary>Gets the exclusive end.</summary>
        internal int End => Start + Length;
    }
}
