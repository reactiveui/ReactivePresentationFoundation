// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

/// <summary>Positions inline fragments with WPF's automatic-line-height baseline rules.</summary>
public partial class TextBlock
{
    /// <summary>Converts device-independent lengths to WPF Line Services ideal units.</summary>
    private const int InlineIdealUnitsPerDip = 300;

    /// <summary>Divides the reference box and fragment height at their centers.</summary>
    private const int InlineAlignmentCenterDivisor = 2;

    /// <summary>Locates the superscript baseline at two thirds of the reference ascent.</summary>
    private const int InlineSuperscriptDivisor = 3;

    /// <summary>Moves fragments and recomputes the line cell using TextStore.AdjustRunsVerticalOffset.</summary>
    /// <param name="line">The measured line, with its unadjusted fragment metrics.</param>
    private static void AdjustInlineBaselineAlignment(InlineLayoutLine line)
    {
        if (!line.Fragments.Exists(static fragment => fragment.Alignment != BaselineAlignment.Baseline))
        {
            return;
        }

        var metrics = line.Fragments.ConvertAll(static fragment => new InlineBaselineMetrics(fragment));
        var textTop = 0;
        var textBottom = 0;
        foreach (var metric in metrics)
        {
            if (metric.Fragment.Alignment == BaselineAlignment.Baseline)
            {
                textTop = Math.Max(textTop, metric.Ascent);
                textBottom = Math.Max(textBottom, metric.Descent);
            }
        }

        textTop = -textTop;
        foreach (var metric in metrics)
        {
            if (metric.Fragment.Alignment is BaselineAlignment.Top or BaselineAlignment.TextTop)
            {
                textBottom = Math.Max(textBottom, metric.Height + textTop);
            }
        }

        PositionAlignedInlineFragments(line, metrics, textTop, textBottom);
    }

    /// <summary>Uses the reference text box to align fragments and recompute the line cell.</summary>
    /// <param name="line">The line receiving its adjusted ascent and height.</param>
    /// <param name="metrics">The fragments expressed in integer ideal units.</param>
    /// <param name="textTop">The top relative to the reference baseline.</param>
    /// <param name="textBottom">The bottom relative to the reference baseline.</param>
    private static void PositionAlignedInlineFragments(InlineLayoutLine line, List<InlineBaselineMetrics> metrics, int textTop, int textBottom)
    {
        var ascent = 0;
        var descent = 0;
        for (var index = 0; index < metrics.Count; index++)
        {
            var metric = metrics[index];
            var move = GetInlineBaselineMove(metric, textTop, textBottom);
            var displacement = metric.Fragment.Baseline + ((double)(move - metric.Ascent) / InlineIdealUnitsPerDip);
            line.Fragments[index] = metric.Fragment with { BaselineDisplacement = displacement };
            ascent = Math.Max(ascent, metric.Ascent - move);
            descent = Math.Max(descent, metric.Descent + move);
        }

        line.Baseline = (double)ascent / InlineIdealUnitsPerDip;
        line.Height = (double)(ascent + descent) / InlineIdealUnitsPerDip;
    }

    /// <summary>Resolves the WPF movement in ideal units, preserving integer division toward zero.</summary>
    /// <param name="metric">The current fragment's ideal metrics.</param>
    /// <param name="textTop">The automatic line's top relative to its baseline.</param>
    /// <param name="textBottom">The automatic line's bottom relative to its baseline.</param>
    /// <returns>The displacement of the fragment baseline.</returns>
    private static int GetInlineBaselineMove(InlineBaselineMetrics metric, int textTop, int textBottom) => metric.Fragment.Alignment switch
    {
        BaselineAlignment.Top or BaselineAlignment.TextTop => textTop + metric.Ascent,
        BaselineAlignment.Bottom or BaselineAlignment.TextBottom => textBottom - metric.Height + metric.Ascent,
        BaselineAlignment.Center => ((textTop + textBottom) / InlineAlignmentCenterDivisor) - (metric.Height / InlineAlignmentCenterDivisor) + metric.Ascent,
        BaselineAlignment.Superscript => textTop * InlineAlignmentCenterDivisor / InlineSuperscriptDivisor,
        BaselineAlignment.Subscript => textBottom / InlineAlignmentCenterDivisor,
        _ => 0,
    };

    /// <summary>Captures the same separately rounded ascent and height used by WPF's LSRun.</summary>
    /// <param name="fragment">The measured drawing fragment.</param>
    private sealed class InlineBaselineMetrics(InlineLayoutFragment fragment)
    {
        /// <summary>Gets the fragment whose baseline is adjusted.</summary>
        internal InlineLayoutFragment Fragment { get; } = fragment;

        /// <summary>Gets the ascent, rounded to the nearest ideal unit.</summary>
        internal int Ascent { get; } = (int)Math.Round(fragment.Baseline * InlineIdealUnitsPerDip);

        /// <summary>Gets the height, rounded independently from the ascent.</summary>
        internal int Height { get; } = (int)Math.Round(fragment.Size.Height * InlineIdealUnitsPerDip);

        /// <summary>Gets the ideal descent, preserving out-of-bounds embedded baselines.</summary>
        internal int Descent => Height - Ascent;
    }
}
