// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Formats, draws and measures tab stops in a family with overlapping Windows and header metrics.</summary>
public class FormattedTabBenchmarks
{
    /// <summary>The fractional rendering size.</summary>
    private const double Size = 12.5;

    /// <summary>The face used to lay out the text.</summary>
    private readonly Typeface _face = new("Consolas");

    /// <summary>Gets or sets the tab-separated text.</summary>
    [Params("a\tb", "a\tb\tc\td")]
    public string Text { get; set; } = "a\tb";

    /// <summary>Draws a fresh formatter line into a retained group and reads its layout and ink metrics.</summary>
    /// <returns>A checksum of the drawing and formatted text.</returns>
    [Benchmark]
    public double Draw()
    {
        var formatted = new FormattedText(Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, Size, Brushes.Black, 1);
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            context.DrawText(formatted, default);
        }

        return formatted.Height + formatted.Baseline + group.Bounds.Width;
    }
}
