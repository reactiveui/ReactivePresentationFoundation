// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures shared face lookup through public text formatting.</summary>
public class FaceAdvanceConcurrencyBenchmarks
{
    /// <summary>The font size used by the formatter.</summary>
    private const int FontSize = 12;

    /// <summary>The input prepared outside measurement.</summary>
    private string _text = string.Empty;

    /// <summary>Gets or sets the paragraph length.</summary>
    [Params(32, 1024)]
    public int Characters { get; set; }

    /// <summary>Gets or sets the concurrent formatter count.</summary>
    [Params(1, 8)]
    public int Workers { get; set; }

    /// <summary>Prepares text and warms the face.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _text = new('a', Characters);
        Format();
    }

    /// <summary>Runs the real formatter on one or several callers.</summary>
    [Benchmark]
    public void Format()
    {
        if (Workers == 1)
        {
            Measure(0);
            return;
        }

        _ = Parallel.For(0, Workers, Measure);
    }

    /// <summary>Formats a fresh paragraph rather than returning a cached width.</summary>
    /// <param name="worker">The worker index.</param>
    private void Measure(int worker)
    {
        var text = new FormattedText(_text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Arial"), FontSize, Brushes.Black, 1);
        GC.KeepAlive(text.Width);
    }
}
