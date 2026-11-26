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

    /// <summary>Gets the thickness of the pen that draws the line of a clause.</summary>
    /// <param name="style">The style of the clause.</param>
    /// <param name="textHeight">The height of the text.</param>
    /// <returns>The thickness of the pen.</returns>
    internal static double Thickness(ImePreeditStyle style, double textHeight) =>
        textHeight * (IsBold(style) ? BoldLineHeightRatio : NormalLineHeightRatio);

    /// <summary>Gets the distance of the line of a clause from the bottom of the text, which is half of the height that the line takes.</summary>
    /// <param name="style">The style of the clause.</param>
    /// <param name="textHeight">The height of the text.</param>
    /// <returns>The distance of the center of the line from the bottom of the text.</returns>
    internal static double Offset(ImePreeditStyle style, double textHeight)
    {
        if (!IsDotted(style))
        {
            return Thickness(style, textHeight) * Half;
        }

        return textHeight * (IsBold(style) ? BoldDotLineHeightRatio : NormalDotLineHeightRatio) * Half;
    }

    /// <summary>Draws the line under a clause.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The brush of the line.</param>
    /// <param name="style">The style of the clause.</param>
    /// <param name="left">The left edge of the clause.</param>
    /// <param name="right">The right edge of the clause.</param>
    /// <param name="bottom">The bottom edge of the text.</param>
    /// <param name="textHeight">The height of the text.</param>
    internal static void Draw(DrawingContext drawingContext, Brush brush, ImePreeditStyle style, double left, double right, double bottom, double textHeight)
    {
        if (!HasLine(style))
        {
            return;
        }

        var gap = textHeight * ClauseGapRatio;
        var start = left + gap;
        var end = right - gap;
        if (end <= start)
        {
            return;
        }

        var thickness = Thickness(style, textHeight);
        Pen pen = new(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (IsDotted(style))
        {
            pen.DashStyle = new([DotLength, DotLength], 0);
            pen.DashCap = PenLineCap.Round;
        }

        var y = bottom - Offset(style, textHeight);
        drawingContext.DrawLine(pen, new(start, y), new(end, y));
    }
}
