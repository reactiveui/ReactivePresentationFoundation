// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using BenchmarkDotNet.Attributes;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures warmed public window metric reads through the platform cache.</summary>
public class SystemParameterDimensionsBenchmarks
{
    /// <summary>Reads representative frame, caption and scrollbar dimensions.</summary>
    /// <returns>The sum, consumed by the benchmark harness.</returns>
    [Benchmark]
    public double ReadDimensions() => SystemParameters.WindowCaptionHeight
        + SystemParameters.ResizeFrameHorizontalBorderHeight
        + SystemParameters.ResizeFrameVerticalBorderWidth
        + SystemParameters.ThickHorizontalBorderHeight
        + SystemParameters.HorizontalScrollBarThumbWidth
        + SystemParameters.VerticalScrollBarWidth;

    /// <summary>Reads representative nonclient dimensions through the public cache.</summary>
    /// <returns>The sum consumed by the benchmark harness.</returns>
    [Benchmark]
    public double ReadNonClientDimensions() => SystemParameters.BorderWidth
        + SystemParameters.ScrollWidth
        + SystemParameters.ScrollHeight
        + SystemParameters.CaptionWidth
        + SystemParameters.CaptionHeight
        + SystemParameters.SmallCaptionWidth
        + SystemParameters.SmallCaptionHeight
        + SystemParameters.MenuWidth
        + SystemParameters.MenuHeight;
}
