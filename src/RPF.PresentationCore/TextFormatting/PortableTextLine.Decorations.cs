// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Text decoration drawing of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <summary>Draws the decorations of a text segment: those of its run and those of the paragraph.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="baselineStart">The left end of the baseline of the segment.</param>
    /// <param name="paragraphDecorations">The decorations of the paragraph, or null.</param>
    /// <param name="width">The width of the segment.</param>
    private static void DrawDecorations(DrawingContext drawingContext, LineSegment segment, Point baselineStart, TextDecorationCollection? paragraphDecorations, double width)
    {
        DrawDecorationSet(drawingContext, segment.Properties!.TextDecorations, segment, baselineStart, width);
        DrawDecorationSet(drawingContext, paragraphDecorations, segment, baselineStart, width);
    }

    /// <summary>Draws a collection of decorations.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="decorations">The decorations, or null.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="baselineStart">The left end of the baseline of the segment.</param>
    /// <param name="width">The width of the segment.</param>
    private static void DrawDecorationSet(DrawingContext drawingContext, TextDecorationCollection? decorations, LineSegment segment, Point baselineStart, double width)
    {
        if (decorations is null)
        {
            return;
        }

        foreach (var decoration in decorations)
        {
            DrawDecoration(drawingContext, decoration, segment.Properties!, baselineStart, width);
        }
    }

    /// <summary>Draws one decoration as a line across a segment.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="decoration">The decoration.</param>
    /// <param name="properties">The properties of the text.</param>
    /// <param name="baselineStart">The left end of the baseline of the segment.</param>
    /// <param name="width">The width of the segment.</param>
    private static void DrawDecoration(DrawingContext drawingContext, TextDecoration decoration, TextRunProperties properties, Point baselineStart, double width)
    {
        var em = properties.FontRenderingEmSize;
        var typeface = properties.Typeface;
        var (position, thickness) = decoration.Location switch
        {
            TextDecorationLocation.Underline => (-typeface.UnderlinePosition * em, typeface.UnderlineThickness * em),
            TextDecorationLocation.Strikethrough => (-typeface.StrikethroughPosition * em, typeface.StrikethroughThickness * em),
            TextDecorationLocation.OverLine => (-typeface.FontFamily.Baseline * em, typeface.UnderlineThickness * em),
            _ => (0.0, typeface.UnderlineThickness * em),
        };
        var offset = decoration.PenOffsetUnit switch
        {
            TextDecorationUnit.FontRenderingEmSize => decoration.PenOffset * em,
            TextDecorationUnit.Pixel => decoration.PenOffset,
            _ => 0,
        };
        var pen = CreatePen(decoration.Pen, decoration.PenThicknessUnit, thickness, em, properties.ForegroundBrush);
        var y = baselineStart.Y + position + offset;
        drawingContext.DrawLine(pen, new(baselineStart.X, y), new(baselineStart.X + width, y));
    }

    /// <summary>Creates the pen of a decoration.</summary>
    /// <param name="pen">The pen of the decoration, or null to use the foreground.</param>
    /// <param name="unit">The unit of the pen thickness.</param>
    /// <param name="fontThickness">The thickness the font recommends.</param>
    /// <param name="em">The rendering size.</param>
    /// <param name="foreground">The foreground brush of the text.</param>
    /// <returns>The pen.</returns>
    private static Pen CreatePen(Pen? pen, TextDecorationUnit unit, double fontThickness, double em, Brush foreground)
    {
        if (pen is null)
        {
            return new(foreground, fontThickness);
        }

        var result = pen.Clone();
        result.Thickness = unit switch
        {
            TextDecorationUnit.FontRenderingEmSize => pen.Thickness * em,
            TextDecorationUnit.Pixel => pen.Thickness,
            _ => fontThickness,
        };
        return result;
    }
}
