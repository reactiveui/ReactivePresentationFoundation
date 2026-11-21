// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace System.Windows.Documents;

/// <content>Positions of points and rectangles of positions.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The weight of the vertical distance, so that the nearest line wins over the nearest run of another line.</summary>
    private const double LineWeight = 1000;

    /// <summary>The factor that takes the middle of a length.</summary>
    private const double Half = 0.5;

    /// <summary>Gets the bounds of a run in the coordinates of its page.</summary>
    /// <param name="run">The run.</param>
    /// <param name="page">The page element.</param>
    /// <returns>The bounds, or an empty rectangle when the run has no glyph run.</returns>
    internal static Rect GetBounds(FixedTextRun run, FixedPage page)
    {
        if (run.Glyphs is not { } glyphs)
        {
            return FixedSomImage.GetBounds(run.Element, page);
        }

        if (glyphs.ToGlyphRun() is not { } glyphRun)
        {
            return Rect.Empty;
        }

        var transform = glyphs.TransformToAncestor(page);
        if ((run.StartIndex > 0 || run.GlyphLength < glyphRun.Characters.Count) && GetSpan(glyphs, run.StartIndex, run.StartIndex + run.GlyphLength) is { } span)
        {
            return transform.TransformBounds(span);
        }

        var box = glyphRun.ComputeAlignmentBox();
        box.Offset(glyphRun.BaselineOrigin.X, glyphRun.BaselineOrigin.Y);
        return transform.TransformBounds(box);
    }

    /// <summary>Gets the position nearest to a point of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="point">The point in the coordinates of the page element.</param>
    /// <returns>The position, or null when the page has no text.</returns>
    internal FixedTextPosition? GetPosition(int page, Point point)
    {
        if (GetPageText(page) is not { } text || text.Runs.Count == 0)
        {
            return null;
        }

        var best = 0;
        var bestDistance = double.PositiveInfinity;
        for (var index = 0; index < text.Runs.Count; index++)
        {
            var distance = Distance(GetBounds(text.Runs[index], text.Page), point);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }

        return new(page, best, GetOffset(text.Runs[best], text.Page, point));
    }

    /// <summary>Gets the rectangles that the characters of a range cover on a page.</summary>
    /// <param name="range">The range.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The highlights, in the coordinates of their glyph elements.</returns>
    internal List<FixedHighlight> GetHighlights(FixedTextRange range, int page)
    {
        List<FixedHighlight> highlights = [];
        if (page < range.Start.Page || page > range.End.Page)
        {
            return highlights;
        }

        var runs = GetRuns(page);
        for (var index = 0; index < runs.Count; index++)
        {
            var runStart = new FixedTextPosition(page, index, 0);
            var runEnd = new FixedTextPosition(page, index, runs[index].Text.Length);
            if (range.End <= runStart || range.Start >= runEnd)
            {
                continue;
            }

            var from = range.Start > runStart ? range.Start.Offset : 0;
            var to = range.End < runEnd ? range.End.Offset : runs[index].Text.Length;
            var run = runs[index];
            if (run.Glyphs is not { } glyphs)
            {
                highlights.Add(new(run.Element, FixedSomImage.GetArea(run.Element), run.Line));
                continue;
            }

            if (GetSpan(glyphs, run.StartIndex + Math.Min(from, run.GlyphLength), run.StartIndex + Math.Min(to, run.GlyphLength)) is { } bounds)
            {
                highlights.Add(new(glyphs, bounds, run.Line));
            }
        }

        return highlights;
    }

    /// <summary>Gets the distance between a point and a rectangle.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>Zero for a point in the rectangle; otherwise the distance to its nearest edge, so the nearest line wins.</returns>
    private static double Distance(Rect bounds, Point point)
    {
        if (bounds.IsEmpty)
        {
            return double.PositiveInfinity;
        }

        var dx = Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), 0);
        var dy = Math.Max(Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom), 0);
        return (dy * LineWeight) + dx;
    }

    /// <summary>Gets the offset in a run that a point of the page is nearest to.</summary>
    /// <param name="run">The run.</param>
    /// <param name="page">The page element.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The number of characters before the point.</returns>
    private static int GetOffset(FixedTextRun run, FixedPage page, Point point)
    {
        if (run.Glyphs is not { } glyphs)
        {
            var area = GetBounds(run, page);
            return point.X > area.Left + (area.Width * Half) ? 1 : 0;
        }

        if (glyphs.ToGlyphRun() is not { } glyphRun || page.TransformToDescendant(glyphs) is not { } transform)
        {
            return 0;
        }

        var local = transform.Transform(point);
        var hit = glyphRun.GetCaretCharacterHitFromDistance(local.X - glyphRun.BaselineOrigin.X, out _);
        return Math.Clamp(hit.FirstCharacterIndex + hit.TrailingLength - run.StartIndex, 0, run.GlyphLength);
    }

    /// <summary>Gets the rectangle of a span of characters of a glyph element.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="from">The offset of the first character.</param>
    /// <param name="to">The offset behind the last character.</param>
    /// <returns>The rectangle in the coordinates of the element, or null when the element has no glyph run or the span is empty.</returns>
    private static Rect? GetSpan(Glyphs glyphs, int from, int to)
    {
        if (to <= from || glyphs.ToGlyphRun() is not { } glyphRun)
        {
            return null;
        }

        var left = glyphRun.BaselineOrigin.X + GetDistance(glyphRun, from);
        var right = glyphRun.BaselineOrigin.X + GetDistance(glyphRun, to);
        var box = glyphRun.ComputeAlignmentBox();
        return new Rect(Math.Min(left, right), glyphRun.BaselineOrigin.Y + box.Y, Math.Abs(right - left), box.Height);
    }

    /// <summary>Gets the distance from the start of a glyph run to a position between characters.</summary>
    /// <param name="glyphRun">The glyph run.</param>
    /// <param name="offset">The number of characters before the position.</param>
    /// <returns>The distance along the baseline.</returns>
    private static double GetDistance(GlyphRun glyphRun, int offset) =>
        glyphRun.GetDistanceFromCaretCharacterHit(offset >= glyphRun.Characters.Count ? new CharacterHit(glyphRun.Characters.Count - 1, 1) : new CharacterHit(offset, 0));
}
