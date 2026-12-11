// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/RubberbandSelector.cs.
using System.Text;
using System.Windows.Media;

namespace System.Windows.Documents;

/// <content>The text that the rectangle covers.</content>
internal sealed partial class RubberbandSelector
{
    /// <summary>The factor from a height to its half.</summary>
    private const double HalfFactor = 0.5;

    /// <summary>Gets whether a line segment reaches over a limit: it starts outside of the limits and ends inside or beyond, or starts inside and ends outside.</summary>
    /// <param name="first">The coordinate of the start of the segment.</param>
    /// <param name="second">The coordinate of the end of the segment.</param>
    /// <param name="minimum">The lower limit.</param>
    /// <param name="maximum">The upper limit.</param>
    /// <returns>True when the segment crosses a limit.</returns>
    private static bool Crosses(double first, double second, double minimum, double maximum)
    {
        if (first < minimum)
        {
            return second >= minimum;
        }

        return first > maximum ? second <= maximum : second < minimum || second > maximum;
    }

    /// <summary>Gets how far along a line segment, as a fraction of its length, a span between two limits starts and ends.</summary>
    /// <param name="first">The coordinate of the start of the segment.</param>
    /// <param name="second">The coordinate of the end of the segment.</param>
    /// <param name="minimum">The lower limit.</param>
    /// <param name="maximum">The upper limit.</param>
    /// <param name="span">The fractions of the segment at the limits, ordered; null when the segment lies inside the limits.</param>
    /// <returns>False when the segment lies wholly outside of the limits.</returns>
    private static bool TryCross(double first, double second, double minimum, double maximum, out (double Start, double End)? span)
    {
        span = null;
        var crosses = Crosses(first, second, minimum, maximum);
        if (!crosses && (first < minimum || first > maximum))
        {
            return false;
        }

        if (!crosses)
        {
            return true;
        }

        var d1 = (minimum - first) / (second - first);
        var d2 = (maximum - first) / (second - first);
        span = d2 > d1 ? (d1, d2) : (d2, d1);
        return true;
    }

    /// <summary>Finds the caret position of a glyph run that is nearest to a place along it.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="offset">The horizontal place in the coordinates of the element.</param>
    /// <param name="leftToRight">Whether the run reads left to right.</param>
    /// <returns>The number of characters before the caret position.</returns>
    private static int HitTest(GlyphRun run, double offset, bool leftToRight)
    {
        var distance = leftToRight ? offset - run.BaselineOrigin.X : run.BaselineOrigin.X - offset;
        var hit = run.GetCaretCharacterHitFromDistance(distance, out _);
        return hit.FirstCharacterIndex + hit.TrailingLength;
    }

    /// <summary>Finds the first and the last character of an element that a rectangle covers.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="page">The page.</param>
    /// <param name="rect">The rectangle in the coordinates of the page.</param>
    /// <param name="begin">The index of the first covered character.</param>
    /// <param name="end">The index behind the last covered character.</param>
    /// <param name="includeEnd">Whether the covered part reaches the end of the text of the element.</param>
    /// <returns>True when the rectangle covers a part of the element.</returns>
    private static bool IntersectGlyphs(Glyphs glyphs, FixedPage page, Rect rect, out int begin, out int end, out bool includeEnd)
    {
        begin = 0;
        end = 0;
        includeEnd = false;
        if (glyphs.ToGlyphRun() is not { } run)
        {
            return false;
        }

        var box = run.ComputeAlignmentBox();
        box.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        var transform = glyphs.TransformToAncestor(page);
        var middle = box.Y + (HalfFactor * box.Height);
        Point left = new(box.Left, middle);
        Point right = new(box.Right, middle);
        _ = transform.TryTransform(left, out var start);
        _ = transform.TryTransform(right, out var finish);
        if (!TryCross(start.X, finish.X, rect.Left, rect.Right, out var horizontal) || !TryCross(start.Y, finish.Y, rect.Top, rect.Bottom, out var vertical))
        {
            return false;
        }

        var (dStart, dEnd) = horizontal ?? (0, 1);
        if (vertical is { } cut)
        {
            dStart = Math.Max(dStart, cut.Start);
            dEnd = Math.Min(dEnd, cut.End);
        }

        var leftToRight = (run.BidiLevel & 1) == 0;
        begin = HitTest(run, box.Left + (box.Width * dStart), leftToRight);
        end = HitTest(run, box.Left + (box.Width * dEnd), leftToRight);
        if (begin > end)
        {
            (begin, end) = (end, begin);
        }

        includeEnd = end == (run.Characters?.Count ?? 0);
        return true;
    }

    /// <summary>Finds the first and the last character of a run that a rectangle covers.</summary>
    /// <param name="run">The run.</param>
    /// <param name="page">The page.</param>
    /// <param name="rect">The rectangle in the coordinates of the page.</param>
    /// <param name="begin">The offset in the run of the first covered character.</param>
    /// <param name="end">The offset in the run behind the last covered character.</param>
    /// <param name="includeEnd">Whether the covered part reaches the end of the run.</param>
    /// <returns>True when the rectangle covers a part of the run.</returns>
    private static bool IntersectRun(FixedTextRun run, FixedPage page, Rect rect, out int begin, out int end, out bool includeEnd)
    {
        if (run.Glyphs is not { } glyphs)
        {
            begin = 0;
            end = run.Text.Length;
            includeEnd = true;
            return FixedTextContainer.GetBounds(run, page).IntersectsWith(rect);
        }

        if (!IntersectGlyphs(glyphs, page, rect, out begin, out end, out includeEnd))
        {
            return false;
        }

        var length = run.GlyphLength;
        var overlaps = end > run.StartIndex && begin < run.StartIndex + length;
        var whole = run.StartIndex == 0 && end <= length;
        includeEnd = end >= run.StartIndex + length;
        begin = Math.Clamp(begin - run.StartIndex, 0, length);
        end = Math.Clamp(end - run.StartIndex, 0, length);
        return overlaps || whole;
    }

    /// <summary>Gets the text of the characters that the rectangle covers: one line of text for each run of covered characters.</summary>
    /// <returns>The text, each line followed by a line break.</returns>
    private string GetText()
    {
        if (_viewer?.FixedText is not { } container || Page is not { } page)
        {
            return string.Empty;
        }

        var runs = container.GetRuns(_pageIndex);
        List<(FixedTextPosition First, FixedTextPosition Second)> ranges = [];
        var current = -1;
        var line = -1;
        for (var index = 0; index < runs.Count; index++)
        {
            if (runs[index].Line != line)
            {
                line = runs[index].Line;
                current = -1;
            }

            if (!IntersectRun(runs[index], page, SelectionRect, out var begin, out var end, out var includeEnd))
            {
                current = -1;
                continue;
            }

            if (current < 0 || begin > 0)
            {
                ranges.Add((new(_pageIndex, index, begin), default));
                current = ranges.Count - 1;
            }

            ranges[current] = (ranges[current].First, new(_pageIndex, index, end));
            current = includeEnd ? current : -1;
        }

        var text = new StringBuilder();
        foreach (var (first, second) in ranges)
        {
            _ = text.Append(container.GetText(new FixedTextSpan(first, second))).Append(LineBreak);
        }

        return text.ToString();
    }
}
