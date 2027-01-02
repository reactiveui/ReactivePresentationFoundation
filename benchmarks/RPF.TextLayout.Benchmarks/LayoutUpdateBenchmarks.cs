// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures an update that lays out many elements which were invalidated one by one.</summary>
public class LayoutUpdateBenchmarks
{
    /// <summary>The edge of the tree.</summary>
    private const double Edge = 200;

    /// <summary>The elements under measurement.</summary>
    private Canvas _panel = null!;

    /// <summary>Gets or sets the number of elements.</summary>
    [Params(1, 100, 1000)]
    public int Elements { get; set; }

    /// <summary>Creates and lays out the tree outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _panel = new();
        for (var index = 0; index < Elements; index++)
        {
            _ = _panel.Children.Add(new Border { Width = 1, Height = 1 });
        }

        _panel.Measure(new(Edge, Edge));
        _panel.Arrange(new(0, 0, Edge, Edge));
        _panel.UpdateLayout();
    }

    /// <summary>Invalidates every element and updates until all are laid out.</summary>
    /// <returns>The number of updates that were needed.</returns>
    [Benchmark]
    public int Settle()
    {
        for (var index = 0; index < _panel.Children.Count; index++)
        {
            _panel.Children[index].InvalidateMeasure();
        }

        var updates = 0;
        do
        {
            _panel.UpdateLayout();
            updates++;
        }
        while (!IsSettled());

        return updates;
    }

    /// <summary>Tells whether every element is laid out.</summary>
    /// <returns>Whether nothing is pending.</returns>
    private bool IsSettled()
    {
        for (var index = 0; index < _panel.Children.Count; index++)
        {
            if (!_panel.Children[index].IsMeasureValid || !_panel.Children[index].IsArrangeValid)
            {
                return false;
            }
        }

        return true;
    }
}
