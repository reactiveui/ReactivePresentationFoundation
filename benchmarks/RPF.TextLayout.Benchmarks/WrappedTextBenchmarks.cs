// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures wrapped labels similar to the dashboard validation workspace.</summary>
[MemoryDiagnoser]
public class WrappedTextBenchmarks
{
    /// <summary>Font size for the representative labels.</summary>
    private const int FontSize = 12;

    /// <summary>Width of the representative labels.</summary>
    private const int LabelWidth = 220;

    /// <summary>Representative labels with enough distinct prefixes to exercise cache pressure.</summary>
    private static readonly string[] Labels =
    [
        "Raw text must be an integer from 21 through 130. Invalid input remains visible while the integer source is preserved.",
        "The source accepts each code, then reports a business-layer error until at least four non-space characters are present.",
        "The source publishes two asynchronous property errors, removes only one, and then clears the retained error without changing the bound value.",
        "The model rejects the reserved value BLOCK. UpdateSourceExceptionFilter supplies deterministic user-facing error content.",
    ];

    /// <summary>Registers the same text backend used by portable dashboard windows.</summary>
    [GlobalSetup]
    public void Setup() => TextServices.Measurer = new SkiaTextMeasurer();

    /// <summary>Measures fresh wrapped controls, including multiple sequential labels.</summary>
    /// <returns>The total measured height, keeping results observable.</returns>
    [Benchmark]
    public double MeasureLabels()
    {
        var total = 0.0;
        foreach (var text in Labels)
        {
            var label = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = FontSize };
            label.Measure(new(LabelWidth, double.PositiveInfinity));
            total += label.DesiredSize.Height;
        }

        return total;
    }
}
