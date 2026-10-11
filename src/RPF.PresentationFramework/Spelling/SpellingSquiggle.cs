// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Spelling;

/// <summary>Draws the red wavy line under misspelled words.</summary>
internal static class SpellingSquiggle
{
    /// <summary>The horizontal distance between two corners of the wave.</summary>
    private const double Step = 2;

    /// <summary>The height of the wave.</summary>
    private const double Amplitude = 2;

    /// <summary>The thickness of the line.</summary>
    private const double Thickness = 1;

    /// <summary>The pen that draws the line.</summary>
    private static readonly Pen RedPen = CreatePen();

    /// <summary>Gets the pen that draws the line.</summary>
    internal static Pen LinePen => RedPen;

    /// <summary>Draws the wave.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="left">The left end of the word.</param>
    /// <param name="right">The right end of the word.</param>
    /// <param name="bottom">The vertical position of the lower corners of the wave.</param>
    internal static void Draw(DrawingContext drawingContext, double left, double right, double bottom)
    {
        if (right <= left)
        {
            return;
        }

        var points = new List<Point>();
        var x = left;
        var raised = false;
        while (x < right)
        {
            x = Math.Min(x + Step, right);
            raised = !raised;
            points.Add(new(x, raised ? bottom - Amplitude : bottom));
        }

        var figure = new PathFigure(new(left, bottom), [new PolyLineSegment(points, true)], false);
        drawingContext.DrawGeometry(null, RedPen, new PathGeometry([figure]));
    }

    /// <summary>Creates the pen of the wave: red, as the squiggle of WPF.</summary>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen()
    {
        var pen = new Pen(Brushes.Red, Thickness);
        pen.Freeze();
        return pen;
    }
}
