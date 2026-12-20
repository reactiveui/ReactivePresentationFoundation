// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace System.Windows.Documents;

/// <content>Positions of points and rectangles of positions.</content>
internal sealed partial class FixedTextContainer
{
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
