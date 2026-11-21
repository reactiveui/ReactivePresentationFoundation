// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Visual order and vertical metrics of a line.</summary>
internal static partial class LineBuilder
{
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

    /// <summary>Computes the order of the segments in the direction of the text flow and their offsets from the start of the content, measured in that direction.</summary>
    /// <param name="segments">The segments, whose offsets are set.</param>
    /// <param name="rightToLeft">Whether the paragraph is right to left.</param>
    /// <returns>The indexes of the segments from the start of the paragraph to its end.</returns>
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

        if (!rightToLeft)
        {
            return order;
        }

        // The visual order runs from left to right and the flow of a right-to-left paragraph from right to left.
        foreach (var segment in segments)
        {
            segment.Offset = x - segment.Offset - segment.Width;
        }

        Array.Reverse(order);
        return order;
    }
}
