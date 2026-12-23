// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.EmptyText.Benchmarks;

/// <summary>Measures construction and first retrieval of public formatted text metrics.</summary>
public class EmptyTextBenchmarks
{
    /// <summary>Font size.</summary>
    private const double FontSize = 12;

    /// <summary>Benchmark typeface.</summary>
    private readonly Typeface _face = new("fixture");

    /// <summary>Input text.</summary>
    private string _text = string.Empty;

    /// <summary>Gets or sets the representative character count.</summary>
    [Params(0, 32, 1024)]
    public int Length { get; set; }

    /// <summary>Registers deterministic font independent measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new FixedMeasurer();
        _text = new('a', Length);
    }

    /// <summary>Constructs text and queries the four public layout metrics.</summary>
    /// <returns>Sum of metrics.</returns>
    [Benchmark]
    public double Metrics()
    {
        var text = new FormattedText(_text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, FontSize, Brushes.Black);
        return text.Width + text.Height + text.Baseline + text.WidthIncludingTrailingWhitespace;
    }

    /// <summary>Deterministic measurer.</summary>
    private sealed class FixedMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
