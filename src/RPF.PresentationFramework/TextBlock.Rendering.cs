// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Paints captured character backgrounds and glyphs while preserving layout authority.</summary>
public partial class TextBlock
{
    /// <summary>Converts stroke thickness to its centered half extent.</summary>
    private const double DecorationCenterDivisor = 2;

    /// <summary>Draws a captured decoration using its resolved thickness.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="stroke">The resolved decoration stroke.</param>
    /// <param name="origin">The fragment origin.</param>
    private static void DrawInlineDecoration(DrawingContext drawingContext, InlineLayoutDecoration stroke, Point origin)
    {
        var x = origin.X + stroke.X;
        var y = origin.Y + stroke.Y;
        if (stroke.Decoration.Pen is { } pen)
        {
            var drawingPen = pen.CloneCurrentValue();
            drawingPen.Thickness = stroke.Thickness;
            drawingContext.DrawLine(drawingPen, new(x, y), new(x + stroke.Width, y));
            return;
        }

        drawingContext.DrawRectangle(stroke.Decoration.Foreground, null, new(x, y - (stroke.Thickness / DecorationCenterDivisor), stroke.Width, stroke.Thickness));
    }

    /// <summary>Draws one line while its captured layout remains authoritative.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="line">The captured line.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether drawing may continue with the captured layout.</returns>
    private bool DrawInlineLine(DrawingContext drawingContext, InlineLayoutLine line, ulong revision, ulong generation)
    {
        foreach (var fragment in line.Fragments)
        {
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }

            if (!DrawInlineFragment(drawingContext, line, fragment, revision, generation))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Paints a positive-advance character background immediately before its glyphs.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="line">The captured line.</param>
    /// <param name="fragment">The captured text or embedded object.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether drawing may continue with the captured layout.</returns>
    private bool DrawInlineFragment(DrawingContext drawingContext, InlineLayoutLine line, InlineLayoutFragment fragment, ulong revision, ulong generation)
    {
        var origin = new Point(
            _inlineContentPadding.Left + fragment.X,
            _inlineContentPadding.Top + line.Y + line.Baseline + fragment.BaselineDisplacement - fragment.Baseline);
        if (!DrawInlineText(drawingContext, fragment, origin, revision, generation))
        {
            return false;
        }

        foreach (var stroke in fragment.Decorations)
        {
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }

            DrawInlineDecoration(drawingContext, stroke, origin);
        }

        return revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration;
    }

    /// <summary>Draws a captured text fragment while honoring callback invalidation.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="fragment">The captured fragment.</param>
    /// <param name="origin">The fragment origin.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether the current layout remains authoritative.</returns>
    private bool DrawInlineText(DrawingContext drawingContext, InlineLayoutFragment fragment, Point origin, ulong revision, ulong generation)
    {
        if (fragment.Text is not { } text)
        {
            return true;
        }

        if (fragment.Background is { } brush && fragment.Size.Width > 0)
        {
            drawingContext.DrawRectangle(brush, null, new(origin.X, origin.Y, fragment.Size.Width, fragment.Size.Height));
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }
        }

        return DrawInlineEffectText(drawingContext, text, fragment.Effects, origin, revision, generation);
    }
}
