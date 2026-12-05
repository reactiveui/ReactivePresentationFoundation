// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Draws the selected text of the rich text box with the selection text brush.</summary>
public partial class RichTextBox
{
    /// <summary>Gets whether the selection text brush was set, by a local value, a style or a theme, and not left at its default.</summary>
    private bool UsesSelectionTextBrush => DependencyPropertyHelper.GetValueSource(this, SelectionTextBrushProperty).BaseValueSource != BaseValueSource.Default;

    /// <summary>Creates the formatted text of a part of a partition.</summary>
    /// <param name="chunk">The partition.</param>
    /// <param name="start">The first character of the part.</param>
    /// <param name="end">The character after the last one of the part.</param>
    /// <param name="brush">The brush of the part.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Part(RichChunk chunk, int start, int end, Brush brush) =>
        chunk.Options.CreateFormattedText(chunk.Text[start..end], chunk.Face, chunk.FontSize, brush);

    /// <summary>Measures the width of the first characters of a partition.</summary>
    /// <param name="chunk">The partition.</param>
    /// <param name="start">The first character.</param>
    /// <param name="end">The character after the last one.</param>
    /// <returns>The width.</returns>
    private static double WidthOf(RichChunk chunk, int start, int end) =>
        end <= start ? 0 : chunk.Options.Measure(chunk.Text[start..end], chunk.FontSize, chunk.Face).Width;

    /// <summary>Gets whether a partition of text lies in a selected cell, whose text is drawn in the selection text brush when that brush was set.</summary>
    /// <param name="chunk">The partition.</param>
    /// <returns>Whether the partition is selected and the selection text brush applies.</returns>
    private bool IsInSelectedCellWithBrush(RichChunk chunk)
    {
        if (!IsSelectionVisible || !UsesSelectionTextBrush)
        {
            return false;
        }

        for (var parent = chunk.Element.Parent; parent is Documents.TextElement element; parent = element.Parent)
        {
            if (IsCellSelected(element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Draws a partition of text, with the selected part in the selection text brush when the brush was set.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="chunk">The partition.</param>
    /// <param name="formatted">The partition in its own brush.</param>
    private void DrawChunkText(DrawingContext drawingContext, RichChunk chunk, FormattedText formatted)
    {
        var origin = new Point(chunk.X - _horizontalOffset, chunk.Y + ScriptDrop(chunk.Element) - _verticalOffset);
        if (IsTableCellRangeSelected)
        {
            drawingContext.DrawText(IsInSelectedCellWithBrush(chunk) ? Part(chunk, 0, chunk.Text.Length, SelectionTextBrush) : formatted, origin);
            return;
        }

        var start = Math.Max(SelectedStart, chunk.TextStart) - chunk.TextStart;
        var end = Math.Min(SelectedStart + SelectedLength, chunk.TextStart + chunk.Text.Length) - chunk.TextStart;
        if (end <= start || !IsSelectionVisible || !UsesSelectionTextBrush)
        {
            drawingContext.DrawText(formatted, origin);
            return;
        }

        var brush = SelectionTextBrush;
        if (start > 0)
        {
            drawingContext.DrawText(Part(chunk, 0, start, chunk.Foreground), origin);
        }

        var selectedOrigin = new Point(origin.X + WidthOf(chunk, 0, start), origin.Y);
        drawingContext.DrawText(Part(chunk, start, end, brush), selectedOrigin);
        if (end >= chunk.Text.Length)
        {
            return;
        }

        drawingContext.DrawText(Part(chunk, end, chunk.Text.Length, chunk.Foreground), new(origin.X + WidthOf(chunk, 0, end), origin.Y));
    }
}
