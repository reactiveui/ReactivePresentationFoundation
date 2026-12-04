// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>Draws the selected text of a line that mixes text directions with the selection text brush.</summary>
public partial class TextBox
{
    /// <summary>Draws the text of a run of a placed line, with the selected part in the selection text brush.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="runs">The runs of the line.</param>
    /// <param name="run">The run.</param>
    /// <param name="origin">The left edge of the text and the top of the line.</param>
    /// <param name="selected">The first selected character and the character after the last selected one, clamped to the run.</param>
    private void DrawRunText(DrawingContext drawingContext, List<TextBoxRun> runs, in TextBoxRun run, Point origin, (int From, int To) selected)
    {
        if (selected.To <= selected.From || SelectionTextBrush is not { } selectionBrush)
        {
            TextStyle.Draw(drawingContext, EditingText.Substring(run.Start, run.Length), Foreground, new(origin.X + run.X, origin.Y), Bidi.IsRightToLeft(run.Level), TextDecorations);
            return;
        }

        DrawRunPart(drawingContext, runs, run, origin, (run.Start, selected.From), Foreground);
        DrawRunPart(drawingContext, runs, run, origin, (selected.From, selected.To), selectionBrush);
        DrawRunPart(drawingContext, runs, run, origin, (selected.To, run.End), Foreground);
    }

    /// <summary>Draws one part of a run in one brush at the place where the characters of the part sit.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="runs">The runs of the line.</param>
    /// <param name="run">The run.</param>
    /// <param name="origin">The left edge of the text and the top of the line.</param>
    /// <param name="part">The first character and the character after the last one of the part.</param>
    /// <param name="brush">The brush of the part.</param>
    private void DrawRunPart(DrawingContext drawingContext, List<TextBoxRun> runs, in TextBoxRun run, Point origin, (int From, int To) part, Brush brush)
    {
        if (part.To <= part.From)
        {
            return;
        }

        var left = Math.Min(GetRunEdgeX(runs, run, part.From), GetRunEdgeX(runs, run, part.To));
        TextStyle.Draw(drawingContext, EditingText.Substring(part.From, part.To - part.From), brush, new(origin.X + left, origin.Y), Bidi.IsRightToLeft(run.Level), TextDecorations);
    }

    /// <summary>Gets the horizontal position of the edge before a character of a run, which for the end of the run is where its reading ends.</summary>
    /// <param name="runs">The runs of the line.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The character index, from the start of the run to its end.</param>
    /// <returns>The position relative to the text origin.</returns>
    private double GetRunEdgeX(List<TextBoxRun> runs, in TextBoxRun run, int index) => index >= run.End ? GetRunTrailingX(run) : GetRunCaretX(runs, index);
}
