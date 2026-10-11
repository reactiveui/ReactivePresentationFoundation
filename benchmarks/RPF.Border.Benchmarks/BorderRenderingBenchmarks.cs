// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Presentation;

namespace RPF.BorderRendering.Benchmarks;

/// <summary>Measures rerecording a uniform border after its background changes.</summary>
public class BorderRenderingBenchmarks
{
    /// <summary>The smaller border width.</summary>
    private const int SmallWidth = 100;

    /// <summary>The larger border width.</summary>
    private const int LargeWidth = 400;

    /// <summary>The ratio of the border width to its height.</summary>
    private const double HeightDivisor = 2;

    /// <summary>The border thickness.</summary>
    private const double Thickness = 1;

    /// <summary>The radius for the rounded case.</summary>
    private const double Corner = 10;

    /// <summary>The arranged border under measurement.</summary>
    private Border _border = null!;

    /// <summary>The first background used to invalidate the retained drawing.</summary>
    private SolidColorBrush _first = null!;

    /// <summary>The second background used to invalidate the retained drawing.</summary>
    private SolidColorBrush _second = null!;

    /// <summary>The selected background.</summary>
    private bool _alternate;

    /// <summary>Gets or sets the width of the border.</summary>
    [Params(SmallWidth, LargeWidth)]
    public int Width { get; set; }

    /// <summary>Gets or sets whether the corners are rounded.</summary>
    [Params(false, true)]
    public bool Rounded { get; set; }

    /// <summary>Arranges the border outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _first = new(Colors.White);
        _second = new(Colors.White);
        _first.Freeze();
        _second.Freeze();
        _border = new Border
        {
            Width = Width,
            Height = Width / HeightDivisor,
            CornerRadius = new(Rounded ? Corner : 0),
            BorderThickness = new(Thickness),
            BorderBrush = Brushes.Black,
            Background = _first,
        };
        _border.Measure(new(Width, Width));
        _border.Arrange(new(0, 0, Width, Width / HeightDivisor));
    }

    /// <summary>Changes the brush and records the actual border drawing.</summary>
    /// <returns>The number of drawing commands.</returns>
    [Benchmark]
    public int Record()
    {
        _alternate = !_alternate;
        _border.Background = _alternate ? _second : _first;
        using var recorder = new DrawingRecorder();
        _border.RenderDrawing(recorder);
        return recorder.Commands.Count;
    }
}
