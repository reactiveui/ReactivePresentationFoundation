// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextStore.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Vertical metrics of a line and the placement of runs that are not aligned on the baseline.</summary>
internal static partial class LineBuilder
{
    /// <summary>The divisor that halves a distance.</summary>
    private const int Half = 2;

    /// <summary>The numerator of the fraction of the text height at which superscripts sit.</summary>
    private const int SuperscriptNumerator = 2;

    /// <summary>The denominator of the fraction of the text height at which superscripts sit.</summary>
    private const int SuperscriptDenominator = 3;

    /// <summary>Computes the height and baseline of the line from the fonts and embedded objects it holds.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="layout">The layout, whose vertical metrics and segment shifts are set.</param>
    private static void ComputeMetrics(LineContext context, LineLayout layout)
    {
        var (defaultHeight, defaultBaseline) = GetFontMetrics(context.Paragraph.DefaultTextRunProperties, context.Units);
        var lineHeight = context.Paragraph.LineHeight > 0 ? LineUnits.ToIdeal(context.Paragraph.LineHeight) : 0;
        var lineBaseline = lineHeight > 0 && defaultHeight > 0 ? (int)Math.Round((double)lineHeight * defaultBaseline / defaultHeight) : 0;
        var ascent = 0;
        var descent = 0;
        var adjust = false;
        foreach (var segment in layout.Segments)
        {
            if (!TryGetExtent(segment, context.Units, out var height, out var baseline))
            {
                continue;
            }

            ascent = Math.Max(ascent, baseline);
            descent = Math.Max(descent, height - baseline);
            adjust |= GetAlignment(segment) != BaselineAlignment.Baseline;
        }

        if (ascent + descent <= 0)
        {
            ascent = defaultBaseline;
            descent = defaultHeight - defaultBaseline;
        }
        else if (adjust)
        {
            (ascent, descent) = AdjustRuns(layout, context.Units, lineHeight, lineBaseline);
        }

        layout.TextBaseline = ascent;
        layout.TextHeight = ascent + descent;
        layout.Height = lineHeight > 0 ? lineHeight : layout.TextHeight;
        layout.Baseline = lineHeight > 0 ? lineBaseline : ascent;
    }

    /// <summary>Gets the baseline alignment of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The alignment.</returns>
    private static BaselineAlignment GetAlignment(LineSegment segment) => segment.Properties?.BaselineAlignment ?? BaselineAlignment.Baseline;

    /// <summary>Moves the runs that are not aligned on the baseline and computes the ascent and descent of the text they leave.</summary>
    /// <param name="layout">The layout, whose segments get their shift.</param>
    /// <param name="units">The unit conversion.</param>
    /// <param name="height">The requested line height in ideal units, or zero.</param>
    /// <param name="baselineOffset">The baseline of the requested line height.</param>
    /// <returns>The ascent and descent of the text in ideal units.</returns>
    private static (int Ascent, int Descent) AdjustRuns(LineLayout layout, in LineUnits units, int height, int baselineOffset)
    {
        var (textTop, textBottom) = MeasureBaselineRuns(layout, units);
        var top = height > 0 ? -baselineOffset : textTop;
        foreach (var segment in layout.Segments)
        {
            if (!TryGetExtent(segment, units, out var runHeight, out _))
            {
                continue;
            }

            textBottom = GetAlignment(segment) switch
            {
                BaselineAlignment.Top => Math.Max(textBottom, runHeight + top),
                BaselineAlignment.TextTop => Math.Max(textBottom, runHeight + textTop),
                _ => textBottom,
            };
        }

        var bottom = height > 0 ? height - baselineOffset : textBottom;
        var ascent = 0;
        var descent = 0;
        foreach (var segment in layout.Segments)
        {
            if (!TryGetExtent(segment, units, out var runHeight, out var runBaseline))
            {
                continue;
            }

            var move = GetMove(GetAlignment(segment), (top, bottom, textTop, textBottom), runHeight, runBaseline);
            segment.BaselineShift = move;
            ascent = Math.Max(ascent, runBaseline - move);
            descent = Math.Max(descent, runHeight - runBaseline + move);
        }

        return (ascent, descent);
    }

    /// <summary>Finds the ascent and descent of the runs that sit on the baseline.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>The offset of the top of the text from the baseline, which is negative, and the offset of its bottom.</returns>
    private static (int Top, int Bottom) MeasureBaselineRuns(LineLayout layout, in LineUnits units)
    {
        var top = 0;
        var bottom = 0;
        foreach (var segment in layout.Segments)
        {
            if (TryGetExtent(segment, units, out var height, out var baseline) && GetAlignment(segment) == BaselineAlignment.Baseline)
            {
                top = Math.Max(top, baseline);
                bottom = Math.Max(bottom, height - baseline);
            }
        }

        return (-top, bottom);
    }

    /// <summary>Computes how far the baseline of a run moves down from the baseline of the line.</summary>
    /// <param name="alignment">The alignment of the run.</param>
    /// <param name="edges">The offsets from the baseline of the top and bottom of the line and of the text.</param>
    /// <param name="height">The height of the run.</param>
    /// <param name="baseline">The distance from the top of the run to its baseline.</param>
    /// <returns>The move in ideal units, positive downward.</returns>
    private static int GetMove(BaselineAlignment alignment, (int Top, int Bottom, int TextTop, int TextBottom) edges, int height, int baseline) => alignment switch
    {
        BaselineAlignment.Top => edges.Top + baseline,
        BaselineAlignment.Bottom => edges.Bottom - height + baseline,
        BaselineAlignment.TextTop => edges.TextTop + baseline,
        BaselineAlignment.TextBottom => edges.TextBottom - height + baseline,
        BaselineAlignment.Center => ((edges.Top + edges.Bottom) / Half) - (height / Half) + baseline,
        BaselineAlignment.Superscript => edges.Top * SuperscriptNumerator / SuperscriptDenominator,
        BaselineAlignment.Subscript => edges.Bottom / Half,
        _ => 0,
    };
}
