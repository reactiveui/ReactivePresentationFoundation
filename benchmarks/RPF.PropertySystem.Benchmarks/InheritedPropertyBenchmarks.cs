// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.PropertySystem.Benchmarks;

/// <summary>Measures a change of an inherited property that propagates to the children of a panel.</summary>
public class InheritedPropertyBenchmarks
{
    /// <summary>The first alternating font size.</summary>
    private const double FirstFontSize = 12;

    /// <summary>The second alternating font size.</summary>
    private const double SecondFontSize = 14;

    /// <summary>The pre-boxed first font size.</summary>
    private readonly object _first = FirstFontSize;

    /// <summary>The pre-boxed second font size.</summary>
    private readonly object _second = SecondFontSize;

    /// <summary>The panel whose font size its children inherit.</summary>
    private StackPanel _panel = null!;

    /// <summary>Which of the two values the next operation writes.</summary>
    private bool _flip;

    /// <summary>Gets or sets the number of children of the panel.</summary>
    [Params(10, 100)]
    public int Children { get; set; } = 10;

    /// <summary>Creates the panel and its children and warms the path up.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _panel = new();
        for (var index = 0; index < Children; index++)
        {
            _ = _panel.Children.Add(new TextBlock());
        }

        SetInheritedValue();
        SetInheritedValue();
    }

    /// <summary>Changes the font size of the panel, which its text block children inherit.</summary>
    [Benchmark]
    public void SetInheritedValue()
    {
        _flip = !_flip;
        _panel.SetValue(TextElement.FontSizeProperty, _flip ? _first : _second);
    }
}
