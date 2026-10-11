// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures freezing new freezables of types that were frozen before.</summary>
public class FreezeBenchmarks
{
    /// <summary>The offset of the second gradient stop.</summary>
    private const double EndOffset = 1;

    /// <summary>Registers the properties of common controls, as an application has done before it freezes brushes.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _ = new Button();
        _ = new TextBox();
        _ = new ListBox();
        _ = new ScrollViewer();
        _ = new Grid();
        _ = FreezeSolidBrush();
        _ = FreezeGradientBrush();
    }

    /// <summary>Freezes a new solid brush.</summary>
    /// <returns>Whether the brush is frozen.</returns>
    [Benchmark]
    public bool FreezeSolidBrush()
    {
        var brush = new SolidColorBrush(Colors.Teal);
        brush.Freeze();
        return brush.IsFrozen;
    }

    /// <summary>Freezes a new two-stop gradient brush, which also freezes its stop collection and stops.</summary>
    /// <returns>Whether the brush is frozen.</returns>
    [Benchmark]
    public bool FreezeGradientBrush()
    {
        var brush = new LinearGradientBrush(Colors.White, Colors.Black, 0);
        brush.GradientStops[1].Offset = EndOffset;
        brush.Freeze();
        return brush.IsFrozen;
    }
}
