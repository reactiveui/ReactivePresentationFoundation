// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Visual order and vertical metrics of a line.</summary>
internal static partial class LineBuilder
{
    /// <summary>The divisor that halves a distance.</summary>
    private const int Half = 2;

    /// <summary>Gets the line height and baseline of a font at a size, rounded to the formatting resolution.</summary>
    /// <param name="properties">The run properties.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>The height and baseline in ideal units.</returns>
    internal static (int Height, int Baseline) GetFontMetrics(TextRunProperties properties, in LineUnits units)
    {
        var idealEm = Math.Max(1, Math.Round(properties.FontRenderingEmSize * LineUnits.IdealPerDip));
        var (baselineRatio, spacingRatio) = GetFamilyRatios(properties.Typeface, units);
        var height = (int)Math.Round(spacingRatio * idealEm);
        var baseline = (int)Math.Round(baselineRatio * idealEm);
        return units.Mode == TextFormattingMode.Display ? (RoundToPixels(height, units), RoundToPixels(baseline, units)) : (height, baseline);
    }

    /// <summary>Gets the height and baseline a segment contributes.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="units">The unit conversion.</param>
    /// <param name="height">Receives the height.</param>
    /// <param name="baseline">Receives the baseline.</param>
    /// <returns>Whether the segment has a vertical extent.</returns>
    internal static bool TryGetExtent(LineSegment segment, in LineUnits units, out int height, out int baseline)
    {
        height = 0;
        baseline = 0;
        if (segment.Kind == LineSegmentKind.Embedded && segment.Metrics is { } metrics)
        {
            height = LineUnits.ToIdeal(metrics.Height);
            baseline = LineUnits.ToIdeal(metrics.Baseline);
            return true;
        }

        if (segment.Kind is not (LineSegmentKind.Text or LineSegmentKind.Tab) || segment.Properties is null)
        {
            return false;
        }

        (height, baseline) = GetFontMetrics(segment.Properties, units);
        return true;
    }

    /// <summary>Gets the baseline and line spacing of a typeface in em: the family metrics, or the metrics of the resolved face when the family has none.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>The baseline and line spacing in em.</returns>
    private static (double Baseline, double Spacing) GetFamilyRatios(Typeface typeface, in LineUnits units)
    {
        var family = typeface.FontFamily;
        if (units.Mode == TextFormattingMode.Display && family.TryGetExplicitCompositeMetrics(out var explicitBaseline, out var explicitSpacing))
        {
            return (explicitBaseline, explicitSpacing);
        }

        try
        {
            return (family.Baseline, family.LineSpacing);
        }
        catch (NotSupportedException) when (TextFaceResolver.TryResolve(typeface, out var face))
        {
            return (face.Baseline, face.Height);
        }
    }

    /// <summary>Rounds a distance to whole device pixels without turning a positive distance into zero.</summary>
    /// <param name="ideal">The distance in ideal units.</param>
    /// <param name="units">The unit conversion.</param>
    /// <returns>The rounded distance in ideal units.</returns>
    private static int RoundToPixels(int ideal, in LineUnits units) =>
        ideal > 0 ? Math.Max(1, (int)Math.Round(Math.Round(ideal / LineUnits.IdealPerDip * units.PixelsPerDip) / units.PixelsPerDip * LineUnits.IdealPerDip)) : 0;

    /// <summary>Creates the identity order.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The indexes from zero.</returns>
    private static int[] Identity(int count)
    {
        var order = new int[count];
        for (var index = 0; index < count; index++)
        {
            order[index] = index;
        }

        return order;
    }

    /// <summary>Gets the baseline alignment of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The alignment.</returns>
    private static BaselineAlignment GetAlignment(LineSegment segment)
    {
        var alignment = segment.Properties?.BaselineAlignment ?? BaselineAlignment.Baseline;
        return alignment is BaselineAlignment.Baseline or BaselineAlignment.Top or BaselineAlignment.Bottom or BaselineAlignment.Center
            ? alignment
            : throw new NotSupportedException("The portable TextFormatter supports the Baseline, Top, Bottom and Center baseline alignments.");
    }

    /// <summary>Computes the visual order of the segments and their offsets from the start of the content.</summary>
    /// <param name="segments">The segments, whose offsets are set.</param>
    /// <param name="rightToLeft">Whether the paragraph is right to left.</param>
    /// <returns>The indexes of the segments from left to right.</returns>
    private static int[] PlaceSegments(List<LineSegment> segments, bool rightToLeft)
    {
        var levels = new byte[segments.Count];
        var mixed = rightToLeft;
        for (var index = 0; index < levels.Length; index++)
        {
            levels[index] = segments[index].Level;
            mixed |= levels[index] != 0;
        }

        var order = mixed ? Bidi.GetVisualOrder(levels) : Identity(levels.Length);
        var x = 0;
        foreach (var index in order)
        {
            segments[index].Offset = x;
            x += segments[index].Width;
        }

        return order;
    }

    /// <summary>Computes the height and baseline of the line from the fonts and embedded objects it holds.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="layout">The layout, whose vertical metrics and segment shifts are set.</param>
    private static void ComputeMetrics(LineContext context, LineLayout layout)
    {
        var ascent = 0;
        var descent = 0;
        var (defaultHeight, defaultBaseline) = GetFontMetrics(context.Paragraph.DefaultTextRunProperties, context.Units);
        foreach (var segment in layout.Segments)
        {
            if (TryGetExtent(segment, context.Units, out var height, out var baseline) && GetAlignment(segment) == BaselineAlignment.Baseline)
            {
                ascent = Math.Max(ascent, baseline);
                descent = Math.Max(descent, height - baseline);
            }
        }

        AlignOffBaseline(layout, context.Units, ref ascent, ref descent);
        if (ascent + descent <= 0)
        {
            ascent = defaultBaseline;
            descent = defaultHeight - defaultBaseline;
        }

        layout.TextBaseline = ascent;
        layout.TextHeight = ascent + descent;
        layout.Height = layout.TextHeight;
        layout.Baseline = ascent;
        ApplyLineHeight(context, layout, defaultHeight, defaultBaseline);
    }

    /// <summary>Overrides the line height with the height requested by the paragraph.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="defaultHeight">The line height of the default font.</param>
    /// <param name="defaultBaseline">The baseline of the default font.</param>
    private static void ApplyLineHeight(LineContext context, LineLayout layout, int defaultHeight, int defaultBaseline)
    {
        if (context.Paragraph.LineHeight <= 0)
        {
            return;
        }

        layout.Height = LineUnits.ToIdeal(context.Paragraph.LineHeight);
        layout.Baseline = defaultHeight > 0 ? (int)Math.Round((double)layout.Height * defaultBaseline / defaultHeight) : 0;
    }

    /// <summary>Places the segments that are not aligned on the baseline and grows the line when they are taller.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="units">The unit conversion.</param>
    /// <param name="ascent">The ascent of the line, grown when a bottom or centered segment needs more room above.</param>
    /// <param name="descent">The descent of the line, grown when a top or centered segment needs more room below.</param>
    private static void AlignOffBaseline(LineLayout layout, in LineUnits units, ref int ascent, ref int descent)
    {
        foreach (var segment in layout.Segments)
        {
            if (!TryGetExtent(segment, units, out var height, out _))
            {
                continue;
            }

            var alignment = GetAlignment(segment);
            var missing = height - (ascent + descent);
            if (alignment == BaselineAlignment.Baseline || missing <= 0)
            {
                continue;
            }

            var above = alignment switch
            {
                BaselineAlignment.Top => 0,
                BaselineAlignment.Bottom => missing,
                _ => missing / Half,
            };
            ascent += above;
            descent += missing - above;
        }

        ShiftOffBaseline(layout, units, ascent, ascent + descent);
    }

    /// <summary>Sets the vertical shift of segments that are not aligned on the baseline.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="units">The unit conversion.</param>
    /// <param name="ascent">The ascent of the line.</param>
    /// <param name="lineHeight">The height of the text of the line.</param>
    private static void ShiftOffBaseline(LineLayout layout, in LineUnits units, int ascent, int lineHeight)
    {
        foreach (var segment in layout.Segments)
        {
            if (!TryGetExtent(segment, units, out var height, out var baseline))
            {
                continue;
            }

            segment.BaselineShift = GetAlignment(segment) switch
            {
                BaselineAlignment.Top => baseline - ascent,
                BaselineAlignment.Bottom => lineHeight - height + baseline - ascent,
                BaselineAlignment.Center => ((lineHeight - height) / Half) + baseline - ascent,
                _ => 0,
            };
        }
    }
}
