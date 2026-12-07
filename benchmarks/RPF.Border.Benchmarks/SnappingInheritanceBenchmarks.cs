// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.BorderRendering.Benchmarks;

/// <summary>Measures changing inherited pixel snapping on a panel and its children.</summary>
public class SnappingInheritanceBenchmarks
{
    /// <summary>The smallest tree width.</summary>
    private const int Small = 1;

    /// <summary>The medium tree width.</summary>
    private const int Medium = 16;

    /// <summary>The largest tree width.</summary>
    private const int Large = 128;

    /// <summary>The parent that owns the inherited property.</summary>
    private StackPanel _parent = null!;

    /// <summary>The last child, read to make propagation observable.</summary>
    private Border _last = null!;

    /// <summary>The next value assigned to the parent.</summary>
    private bool _value;

    /// <summary>Gets or sets the number of children.</summary>
    [Params(Small, Medium, Large)]
    public int Children { get; set; }

    /// <summary>Creates the panel and its children before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _parent = new();
        for (var i = 0; i < Children; i++)
        {
            _last = new();
            _ = _parent.Children.Add(_last);
        }
    }

    /// <summary>Changes the parent value and observes the final child.</summary>
    /// <returns>The child's snapping value.</returns>
    [Benchmark]
    public bool Toggle()
    {
        _value = !_value;
        _parent.SnapsToDevicePixels = _value;
        return _last.SnapsToDevicePixels;
    }
}
