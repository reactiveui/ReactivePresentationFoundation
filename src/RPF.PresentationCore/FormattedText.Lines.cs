// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/FormattedText.cs.
using System.Windows.Media.TextFormatting;
using RPF.Presentation;

namespace System.Windows.Media;

/// <content>Drawing, geometry and highlight geometry made from the lines of the managed text formatter, as WPF makes them.</content>
public partial class FormattedText
{
    /// <summary>Gets or sets a value indicating whether the text is drawn through the layout of the registered measurer even where the formatter could describe it.</summary>
    internal bool PrefersMeasurerLayout { get; set; }

    /// <summary>Gets a value indicating whether the lines of the formatter describe the text: the measurer leaves the shaping to it and every typeface has a font.</summary>
    private bool UsesFormatterLines => !PrefersMeasurerLayout && MeasurerAllowsFormatter && GetFormatterMetrics() is not null;

    /// <summary>Draws the text from the lines of the formatter when it describes the text.</summary>
    /// <param name="context">The destination context.</param>
    /// <param name="origin">The top left of the first line.</param>
    /// <returns>True when the text was drawn; false when the layout of the measurer has to draw it.</returns>
    internal bool TryDrawLines(DrawingContext context, Point origin)
    {
        if (!UsesFormatterLines)
        {
            return false;
        }

        DrawLines(context, origin);
        return true;
    }

    /// <summary>Gets the geometry a drawing command contributes to the geometry of the text: glyph outlines, decoration lines widened to the thickness of their pen, and rectangles.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The geometry, or null when the command contributes none.</returns>
    private static Geometry? GetCommandGeometry(DrawCommand command)
    {
        if (command is RectangleDrawCommand rectangle)
        {
            return new RectangleGeometry(rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY);
        }

        if (command is not GeometryDrawCommand drawn)
        {
            return null;
        }

        if (drawn.GlyphRun is not null)
        {
            return drawn.Geometry.IsEmpty() ? null : drawn.Geometry;
        }

        if (drawn.Geometry is not LineGeometry line)
        {
            return drawn.Geometry;
        }

        // A line has no area, so it is widened to the thickness of its pen, as WPF does for the decorations it draws as lines.
        var bounds = line.Bounds;
        var thickness = drawn.Pen?.Thickness ?? 0;
        if (bounds.Height == 0)
        {
            bounds.Y -= thickness * Half;
            bounds.Height = thickness;
        }
        else if (bounds.Width == 0)
        {
            bounds.X -= thickness * Half;
            bounds.Width = thickness;
        }

        return new RectangleGeometry(bounds);
    }

    /// <summary>Disposes the lines of the formatter.</summary>
    /// <param name="lines">The lines.</param>
    private static void DisposeLines(List<TextLine> lines)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            lines[index].Dispose();
        }
    }

    /// <summary>Builds the geometry of the glyphs and decorations from the lines of the formatter.</summary>
    /// <param name="origin">The top left of the first line.</param>
    /// <returns>The geometry, <see cref="Geometry.Empty"/> when the lines have no outline, or null when the formatter does not describe the text.</returns>
    private Geometry? BuildLineGeometry(Point origin)
    {
        if (!UsesFormatterLines)
        {
            return null;
        }

        using var recorder = new DrawingRecorder();
        DrawLines(recorder, origin);
        GeometryGroup? accumulated = null;
        var commands = recorder.Commands;
        for (var index = 0; index < commands.Count; index++)
        {
            if (GetCommandGeometry(commands[index]) is { } geometry)
            {
                accumulated ??= new() { FillRule = FillRule.Nonzero };
                accumulated.Children.Add(geometry);
            }
        }

        return accumulated is null || accumulated.IsEmpty() ? Geometry.Empty : accumulated;
    }

    /// <summary>Builds the union of the rectangles that cover a character range from the lines of the formatter.</summary>
    /// <param name="origin">The top left of the first line.</param>
    /// <param name="startIndex">The first character.</param>
    /// <param name="count">The number of characters.</param>
    /// <param name="result">Receives the geometry, or null when the range covers nothing.</param>
    /// <returns>True when the formatter describes the text; false when the layout of the measurer has to build the geometry.</returns>
    private bool TryBuildLineHighlight(Point origin, int startIndex, int count, out PathGeometry? result)
    {
        result = null;
        if (!UsesFormatterLines)
        {
            return false;
        }

        var lines = FormatLines();
        try
        {
            var lineOrigin = origin;
            var position = 0;
            for (var index = 0; index < lines.Count; index++)
            {
                var line = lines[index];
                var from = Math.Max(position, startIndex);
                var to = Math.Min(position + line.Length, startIndex + count);
                if (from < to)
                {
                    result = AddLineBounds(result, line, (from, to), lineOrigin, GetParagraphWidth(index));
                }

                lineOrigin.Y += line.Height;
                position += line.Length;
            }
        }
        finally
        {
            DisposeLines(lines);
        }

        if (result?.IsEmpty() != false)
        {
            result = null;
        }

        return true;
    }

    /// <summary>Adds the bounds of a range of a line to a highlight geometry.</summary>
    /// <param name="accumulated">The geometry so far, or null.</param>
    /// <param name="line">The line.</param>
    /// <param name="range">The first character of the range and the character after it.</param>
    /// <param name="lineOrigin">The top left of the line.</param>
    /// <param name="paragraphWidth">The paragraph width the line was formatted with, from which the rectangles of a right-to-left line are mirrored.</param>
    /// <returns>The geometry with the bounds added.</returns>
    private PathGeometry? AddLineBounds(PathGeometry? accumulated, TextLine line, (int From, int To) range, Point lineOrigin, double paragraphWidth)
    {
        if (line.GetTextBounds(range.From, range.To - range.From) is not { } bounds)
        {
            return accumulated;
        }

        var result = accumulated;
        for (var index = 0; index < bounds.Count; index++)
        {
            var rectangle = bounds[index].Rectangle;
            if (_flowDirection == FlowDirection.RightToLeft)
            {
                // The rectangles of a right-to-left line extend leftward from the right edge of the paragraph.
                rectangle.X = paragraphWidth - rectangle.Right;
            }

            rectangle.X += lineOrigin.X;
            rectangle.Y += lineOrigin.Y;
            RectangleGeometry geometry = new(rectangle);
            result = result is null ? PathGeometry.CreateFromGeometry(geometry) : Geometry.Combine(result, geometry, GeometryCombineMode.Union, null);
        }

        return result;
    }

    /// <summary>Draws every line of the formatter one below the other, as <c>FormattedText.Draw</c> does.</summary>
    /// <param name="context">The destination context.</param>
    /// <param name="origin">The top left of the first line.</param>
    private void DrawLines(DrawingContext context, Point origin)
    {
        var lines = FormatLines();
        try
        {
            var lineOrigin = origin;
            for (var index = 0; index < lines.Count; index++)
            {
                lines[index].Draw(context, lineOrigin, InvertAxes.None);
                lineOrigin.Y += lines[index].Height;
            }
        }
        finally
        {
            DisposeLines(lines);
        }
    }
}
