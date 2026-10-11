// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>Captures independent decoration scopes and resolves their font-based geometry.</summary>
public partial class TextBlock
{
    /// <summary>The number of Line Services ideal units in one DIP.</summary>
    private const double DecorationIdealUnitsPerDip = 300;

    /// <summary>Creates the canonical render-only metadata and per-owner mutable default.</summary>
    /// <returns>The unsealed property metadata.</returns>
    private static FrameworkPropertyMetadata CreateTextDecorationsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextDecorationCollection.Empty));
        return metadata;
    }

    /// <summary>Appends a scope's decorations without discarding overlapping locations.</summary>
    /// <param name="collection">The current scope's collection.</param>
    /// <param name="foreground">The scope's effective foreground.</param>
    /// <param name="inherited">The enclosing decoration scopes.</param>
    /// <returns>The ordered and captured decoration values.</returns>
    private static InlineDecoration[] CaptureInlineDecorations(TextDecorationCollection? collection, Brush foreground, InlineDecoration[] inherited)
    {
        if (collection is null || collection.Count == 0)
        {
            return inherited;
        }

        var decorations = new InlineDecoration[inherited.Length + collection.Count];
        inherited.CopyTo(decorations, 0);
        for (var index = 0; index < collection.Count; index++)
        {
            var decoration = collection[index];
            decorations[inherited.Length + index] = new(
                decoration.Location,
                decoration.Pen?.CloneCurrentValue(),
                decoration.PenOffset,
                decoration.PenOffsetUnit,
                decoration.PenThicknessUnit,
                foreground);
        }

        return decorations;
    }

    /// <summary>Maps decoration ranges onto the advances of an already coalesced glyph run.</summary>
    /// <param name="range">The captured glyph appearance range.</param>
    /// <param name="start">The visible range start.</param>
    /// <param name="end">The visible range end.</param>
    /// <param name="text">The coalesced glyph text, or null for an embedded object.</param>
    /// <param name="width">The fragment width.</param>
    /// <param name="baseline">The fragment baseline.</param>
    /// <returns>The resolved strokes in outer-to-inner painting order.</returns>
    private static List<InlineLayoutDecoration> LayoutInlineDecorations(InlineLayoutRange range, int start, int end, FormattedText? text, double width, double baseline)
    {
        List<InlineLayoutDecoration> result = [];
        if (range.Decorations.Count == 0 || width <= 0)
        {
            return result;
        }

        var metrics = TextServices.MeasureDecorationMetrics(range.Style.Size, range.Style.Typeface);
        var context = new InlineDecorationLayoutContext(start, end, text, range.Style, width);
        foreach (var slice in range.Decorations)
        {
            if (!TryGetInlineDecorationSlice(slice, context, out var left, out var right))
            {
                continue;
            }

            var strokeWidth = Math.Abs(right - left);
            if (strokeWidth <= 0)
            {
                continue;
            }

            AppendInlineDecorationStrokes(slice, metrics, range.Style.Size, baseline, Math.Min(left, right), strokeWidth, result);
        }

        return result;
    }

    /// <summary>Resolves a visible decoration slice to its horizontal advances.</summary>
    /// <param name="slice">The captured decoration slice.</param>
    /// <param name="context">The visible fragment and cached shaping data.</param>
    /// <param name="left">The first advance.</param>
    /// <param name="right">The second advance.</param>
    /// <returns>Whether this slice intersects the visible range.</returns>
    private static bool TryGetInlineDecorationSlice(InlineDecorationSlice slice, InlineDecorationLayoutContext context, out double left, out double right)
    {
        var sliceStart = Math.Max(context.Start, slice.Start);
        var sliceEnd = Math.Min(context.End, slice.End);
        left = 0;
        right = 0;
        if (sliceEnd <= sliceStart)
        {
            return false;
        }

        right = context.Width;
        if (context.Text is not { } text || (sliceStart == context.Start && sliceEnd == context.End))
        {
            return true;
        }

        context.Clusters ??= TextRunServices.Shape(context.Style.ShapeText(text.Text), context.Style.Size, context.Style.Typeface, text.ShapingOptions with { IsRightToLeft = null });
        left = GetInlineDecorationAdvance(context.Clusters, sliceStart - context.Start, text.Text.Length, context.Width);
        right = GetInlineDecorationAdvance(context.Clusters, sliceEnd - context.Start, text.Text.Length, context.Width);
        return true;
    }

    /// <summary>Appends the strokes belonging to one captured slice.</summary>
    /// <param name="slice">The captured decoration slice.</param>
    /// <param name="metrics">The font-recommended metrics.</param>
    /// <param name="fontSize">The rendering font size.</param>
    /// <param name="baseline">The fragment baseline.</param>
    /// <param name="left">The first advance.</param>
    /// <param name="width">The slice advance width.</param>
    /// <param name="result">The output strokes.</param>
    private static void AppendInlineDecorationStrokes(
        InlineDecorationSlice slice,
        in TextDecorationMetrics metrics,
        double fontSize,
        double baseline,
        double left,
        double width,
        List<InlineLayoutDecoration> result)
    {
        foreach (var decoration in slice.Decorations)
        {
            var recommendedThickness = decoration.Location == TextDecorationLocation.Underline ? metrics.UnderlineThickness : metrics.StrikethroughThickness;
            recommendedThickness = Math.Max(QuantizeDecorationMetric(recommendedThickness), 1 / DecorationIdealUnitsPerDip);
            var position = GetInlineDecorationPosition(decoration.Location, metrics, baseline);
            var thicknessUnit = ResolveInlineDecorationUnit(decoration.ThicknessUnit, fontSize, recommendedThickness);
            var thickness = Math.Abs((decoration.Pen?.Thickness ?? 1) * thicknessUnit);
            var offset = ResolveInlineDecorationUnit(decoration.OffsetUnit, fontSize, position) * decoration.Offset;
            result.Add(new(left, width, baseline + position + offset, thickness, decoration));
        }
    }

    /// <summary>Returns a location's signed font-recommended position.</summary>
    /// <param name="location">The decoration location.</param>
    /// <param name="metrics">The measured font metrics.</param>
    /// <param name="baseline">The fragment baseline.</param>
    /// <returns>The position before the explicit offset is applied.</returns>
    private static double GetInlineDecorationPosition(TextDecorationLocation location, in TextDecorationMetrics metrics, double baseline)
    {
        var position = location switch
        {
            TextDecorationLocation.Underline => metrics.UnderlinePosition,
            TextDecorationLocation.Strikethrough => metrics.StrikethroughPosition,
            TextDecorationLocation.OverLine => metrics.StrikethroughThickness - baseline,
            _ => 0,
        };
        return QuantizeDecorationMetric(position);
    }

    /// <summary>Resolves a decoration multiplier in device-independent units.</summary>
    /// <param name="unit">The requested unit.</param>
    /// <param name="fontSize">The rendering font size.</param>
    /// <param name="recommended">The signed font-recommended metric.</param>
    /// <returns>The multiplier.</returns>
    private static double ResolveInlineDecorationUnit(TextDecorationUnit unit, double fontSize, double recommended) => unit switch
    {
        TextDecorationUnit.FontRecommended => recommended,
        TextDecorationUnit.FontRenderingEmSize => fontSize,
        _ => 1,
    };

    /// <summary>Converts a font-recommended DIP metric through Line Services' 1/300 DIP ideal units.</summary>
    /// <param name="metric">The metric in device-independent units.</param>
    /// <returns>The signed metric rounded to ideal units and converted back to DIPs.</returns>
    private static double QuantizeDecorationMetric(double metric) => Math.Round(metric * DecorationIdealUnitsPerDip) / DecorationIdealUnitsPerDip;

    /// <summary>Reads a logical boundary from the complete run's shaped clusters.</summary>
    /// <param name="clusters">The complete shaped run.</param>
    /// <param name="offset">The UTF-16 boundary.</param>
    /// <param name="length">The complete run length.</param>
    /// <param name="width">The complete run width.</param>
    /// <returns>The horizontal advance at that boundary.</returns>
    private static double GetInlineDecorationAdvance(IReadOnlyList<TextCluster> clusters, int offset, int length, double width)
    {
        if (offset <= 0)
        {
            return 0;
        }

        if (offset >= length)
        {
            return width;
        }

        foreach (var cluster in clusters)
        {
            if (offset >= cluster.Start && offset < cluster.Start + cluster.Length)
            {
                return cluster.X;
            }
        }

        return width;
    }
}
