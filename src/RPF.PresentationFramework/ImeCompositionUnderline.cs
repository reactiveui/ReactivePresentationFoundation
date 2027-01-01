// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/CompositionAdorner.cs.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Draws the line under a clause of the composition text the way <c>CompositionAdorner</c> of WPF does.</summary>
internal static class ImeCompositionUnderline
{
    /// <summary>One half, which centers a line on its offset.</summary>
    private const double Half = 0.5;

    /// <summary>The length of a dot and of the gap behind it, in multiples of the thickness of the line.</summary>
    private const double DotLength = 1.2;

    /// <summary>The thickness of a solid line as a ratio of the height of the text.</summary>
    private const double NormalLineHeightRatio = 0.06;

    /// <summary>The thickness of a bold solid line as a ratio of the height of the text.</summary>
    private const double BoldLineHeightRatio = 0.08;

    /// <summary>The thickness of a dotted line as a ratio of the height of the text.</summary>
    private const double NormalDotLineHeightRatio = 0.08;

    /// <summary>The thickness of a bold dotted line as a ratio of the height of the text.</summary>
    private const double BoldDotLineHeightRatio = 0.10;

    /// <summary>The gap that the line leaves at each end of a clause as a ratio of the height of the text.</summary>
    private const double ClauseGapRatio = 0.09;

    /// <summary>Gets whether a clause with this style has a line under it.</summary>
    /// <param name="style">The style of the clause.</param>
    /// <returns>False for a clause in error and for a clause that the input method fixed, which WPF draws without a line.</returns>
    internal static bool HasLine(ImePreeditStyle style) => style is not (ImePreeditStyle.InputError or ImePreeditStyle.FixedConverted);

    /// <summary>Gets whether the line of a clause is dotted.</summary>
    /// <param name="style">The style of the clause.</param>
    /// <returns>True for text being input and for converted text; the clauses being worked on have a solid line.</returns>
    internal static bool IsDotted(ImePreeditStyle style) => style is ImePreeditStyle.Input or ImePreeditStyle.Converted;

    /// <summary>Gets whether the line of a clause is bold.</summary>
    /// <param name="style">The style of the clause.</param>
    /// <returns>True for the clause that is converted and being worked on.</returns>
    internal static bool IsBold(ImePreeditStyle style) => style == ImePreeditStyle.TargetConverted;

    /// <summary>Draws a single clause segment using its text-service line attributes.</summary>
    /// <param name="drawingContext">The destination.</param>
    /// <param name="brush">The foreground used when the service leaves the color unspecified.</param>
    /// <param name="run">The clause.</param>
    /// <param name="left">The left edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom of the text.</param>
    /// <param name="textHeight">The height of the text.</param>
    internal static void Draw(DrawingContext drawingContext, Brush brush, in ImePreeditRun run, double left, double right, double bottom, double textHeight)
    {
        if (!HasLine(run.Style))
        {
            return;
        }

        var gap = textHeight * ClauseGapRatio;
        var start = left + gap;
        var end = right - gap;
        var bold = run.BoldUnderline || IsBold(run.Style);
        var thickness = textHeight * (bold ? BoldLineHeightRatio : NormalLineHeightRatio);
        if (end <= start || thickness <= 0)
        {
            return;
        }

        Pen pen = new(run.UnderlineArgb is { } color ? new SolidColorBrush(FromArgb(color)) : brush, thickness);
        var offset = thickness * Half;
        if (run.Style == ImePreeditStyle.Squiggle)
        {
            DrawSquiggle(drawingContext, pen, start, end, bottom, offset);
            return;
        }

        var y = bottom - ConfigureLine(pen, run.Style, bold, textHeight, offset);
        drawingContext.DrawLine(pen, new(start, y), new(end, y));
    }

    /// <summary>Unpacks the color of a clause.</summary>
    /// <param name="value">The packed ARGB color.</param>
    /// <returns>The requested line color.</returns>
    private static Color FromArgb(uint value)
    {
        const int AlphaShift = 24;
        const int RedShift = 16;
        const int GreenShift = 8;
        return Color.FromArgb((byte)(value >> AlphaShift), (byte)(value >> RedShift), (byte)(value >> GreenShift), (byte)value);
    }

    /// <summary>Applies the caps and dash pattern and computes the vertical inset.</summary>
    /// <param name="pen">The line pen.</param>
    /// <param name="style">The requested line.</param>
    /// <param name="bold">Whether the line is bold.</param>
    /// <param name="textHeight">The height of the text.</param>
    /// <param name="offset">The standard inset.</param>
    /// <returns>The inset for this style.</returns>
    private static double ConfigureLine(Pen pen, ImePreeditStyle style, bool bold, double textHeight, double offset)
    {
        const double NormalDashRatio = 0.27;
        const double BoldDashRatio = 0.39;
        const double NormalGapRatio = 0.04;
        const double BoldGapRatio = 0.06;
        pen.StartLineCap = PenLineCap.Round;
        pen.EndLineCap = PenLineCap.Round;
        if (IsDotted(style))
        {
            pen.DashStyle = new([DotLength, DotLength], 0);
            pen.DashCap = PenLineCap.Round;
            offset = textHeight * (bold ? BoldDotLineHeightRatio : NormalDotLineHeightRatio) * Half;
        }
        else if (style == ImePreeditStyle.Dashed)
        {
            var dash = textHeight * (bold ? BoldDashRatio : NormalDashRatio);
            var space = textHeight * (bold ? BoldGapRatio : NormalGapRatio);
            pen.DashStyle = new([dash, space], 0);
            pen.DashCap = PenLineCap.Round;
        }

        return offset;
    }

    /// <summary>Draws the four-step pattern of the WPF composition adorner.</summary>
    /// <param name="drawingContext">The destination.</param>
    /// <param name="pen">The line pen.</param>
    /// <param name="start">The inset start.</param>
    /// <param name="end">The inset end.</param>
    /// <param name="bottom">The bottom of the text.</param>
    /// <param name="step">Half the stroke thickness.</param>
    private static void DrawSquiggle(DrawingContext drawingContext, Pen pen, double start, double end, double bottom, double step)
    {
        const int Cycle = 4;
        var count = (end - start) / step;
        if (!double.IsFinite(count) || count > int.MaxValue)
        {
            return;
        }

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var y = bottom - pen.Thickness;
            context.BeginFigure(new(start, y), false, false);
            for (var i = 0; i < count; i++)
            {
                y += i % Cycle is 0 or (Cycle - 1) ? step : -step;
                context.LineTo(new(start + ((i + 1) * step), y), true, false);
            }
        }

        drawingContext.DrawGeometry(null, pen, geometry);
    }
}
