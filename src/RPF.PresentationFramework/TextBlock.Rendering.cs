// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Paints captured character backgrounds and glyphs while preserving layout authority.</summary>
public partial class TextBlock
{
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
        if (fragment.Text is not { } text)
        {
            return true;
        }

        var origin = new Point(fragment.X, line.Y + line.Baseline - fragment.Baseline);
        if (fragment.Background is { } brush && fragment.Size.Width > 0)
        {
            drawingContext.DrawRectangle(brush, null, new(origin.X, origin.Y, fragment.Size.Width, fragment.Size.Height));
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }
        }

        drawingContext.DrawText(text, origin);
        return true;
    }
}
