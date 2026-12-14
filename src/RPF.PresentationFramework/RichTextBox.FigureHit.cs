// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Finds the text of a figure under a point: a figure on a page with columns can lie over the neighbouring columns, which show other text there.</content>
public partial class RichTextBox
{
    /// <summary>The distance in layout units under which two distances to a line are the same.</summary>
    private const double FigureLineTolerance = 0.01;

    /// <summary>Finds the figure of the document under a point and the offset of the character of its content that is nearest to the point.</summary>
    /// <param name="point">The point relative to the control.</param>
    /// <param name="offset">Receives the UTF-16 offset of the nearest insertion edge of the content of the figure.</param>
    /// <returns>Whether a figure that holds text lies under the point.</returns>
    internal bool TryHitTestFigure(Point point, out int offset)
    {
        offset = 0;
        var layout = ResolveScrollLayout(LayoutSize);
        if (layout.Root is not { } root)
        {
            return false;
        }

        var local = ToTextSpace(point);
        var x = local.X + _horizontalOffset;
        var y = local.Y + _verticalOffset;
        var figure = FindFigure(root, x, y);
        return figure is not null && TryFindClosestOffset(layout.Glyphs, figure.TextStart, figure.TextEnd, x, y, out offset);
    }

    /// <summary>Finds the figure whose box holds a point.</summary>
    /// <param name="box">The box to search.</param>
    /// <param name="x">The horizontal position in the coordinates of the layout.</param>
    /// <param name="y">The vertical position in the coordinates of the layout.</param>
    /// <returns>The box of the figure, or null.</returns>
    private static FlowBlockBox? FindFigure(FlowBlockBox box, double x, double y)
    {
        if (box.Kind == FlowBlockKind.Figure)
        {
            return box.Bounds.Contains(new Point(x, y)) ? box : null;
        }

        return FindFigureInChildren(box, x, y);
    }

    /// <summary>Finds a figure among the boxes inside a box.</summary>
    /// <param name="box">The box.</param>
    /// <param name="x">The horizontal position in the coordinates of the layout.</param>
    /// <param name="y">The vertical position in the coordinates of the layout.</param>
    /// <returns>The box of the figure, or null.</returns>
    private static FlowBlockBox? FindFigureInChildren(FlowBlockBox box, double x, double y)
    {
        var children = box.Children;
        for (var index = 0; index < children.Count; index++)
        {
            if (FindFigure(children[index], x, y) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the insertion edge nearest to a point among the glyphs of a range of the text.</summary>
    /// <param name="glyphs">The shaped glyphs.</param>
    /// <param name="start">The first UTF-16 offset of the range.</param>
    /// <param name="end">The UTF-16 offset after the range.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="offset">Receives the logical insertion offset.</param>
    /// <returns>Whether a glyph of the range was found.</returns>
    private static bool TryFindClosestOffset(List<RichGlyph> glyphs, int start, int end, double x, double y, out int offset)
    {
        offset = 0;
        var found = false;
        var nearestLine = double.PositiveInfinity;
        var nearestAcross = double.PositiveInfinity;
        for (var index = 0; index < glyphs.Count; index++)
        {
            var glyph = glyphs[index];
            if (glyph.Start < start || glyph.Start >= end)
            {
                continue;
            }

            var line = Math.Max(0, Math.Max(glyph.Y - y, y - glyph.Y - glyph.Height));
            var across = Math.Min(Math.Abs(x - glyph.X), Math.Abs(x - glyph.X - glyph.Width));
            if (line > nearestLine || (Math.Abs(line - nearestLine) <= FigureLineTolerance && across >= nearestAcross))
            {
                continue;
            }

            (found, nearestLine, nearestAcross, offset) = (true, line, across, FindGlyphOffset(glyph, x));
        }

        return found;
    }
}
