// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the public minimum-width entry point with subsequent hard lines.</summary>
public class MinMaxHardLineBenchmarks
{
    /// <summary>The following hard lines in the profile workload.</summary>
    private const int ProfileLines = 100;

    /// <summary>The repetitions providing enough allocation events.</summary>
    private const int ProfileIterations = 100_000;

    /// <summary>The measured font size in device-independent units.</summary>
    private const int FontSize = 10;

    /// <summary>The prepared paragraph input.</summary>
    private string _text = string.Empty;

    /// <summary>Gets or sets the number of hard lines following the first.</summary>
    [Params(0, 10, 100)]
    public int FollowingLines { get; set; }

    /// <summary>Runs the real workload repeatedly for CPU and allocation traces.</summary>
    /// <returns>The accumulated observable width.</returns>
    public static double Profile()
    {
        var benchmark = new MinMaxHardLineBenchmarks { FollowingLines = ProfileLines };
        benchmark.Setup();
        var sum = 0.0;
        for (var iteration = 0; iteration < ProfileIterations; iteration++)
        {
            sum += benchmark.Measure();
        }

        return sum;
    }

    /// <summary>Creates representative input outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup() => _text = $"aa{string.Concat(Enumerable.Repeat("\nbbbbb", FollowingLines))}";

    /// <summary>Includes construction and formatter work, avoiding the cached property fast path.</summary>
    /// <returns>The minimum width.</returns>
    [Benchmark]
    public double Measure() => new FormattedText(_text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Arial"), FontSize, Brushes.Black, 1).MinWidth;
}
