// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Measures the first use of a font family, which finds the font face.</summary>
/// <remarks>The renderer keeps every face it found, so each operation asks for a face that it did not see before.</remarks>
[InvocationCount(16, 1)]
public class FamilyLookupBenchmarks
{
    /// <summary>The text size.</summary>
    private const double Size = 12;

    /// <summary>The measurer of the renderer.</summary>
    private readonly SkiaTextMeasurer _measurer = new();

    /// <summary>The number of names used.</summary>
    private int _names;

    /// <summary>Measures text in a family that is not installed.</summary>
    /// <returns>The size of the text.</returns>
    [Benchmark]
    public Size MeasureMissingFamily()
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"Missing family {_names}");
        _names++;
        return _measurer.Measure("a", Size, new(name));
    }

    /// <summary>Measures text in an installed family with a weight and stretch that were not used before.</summary>
    /// <returns>The size of the text.</returns>
    [Benchmark]
    public Size MeasureInstalledFamily()
    {
        const int WeightCount = 999;
        const int StretchCount = 9;
        var index = _names;
        _names++;
        var weight = FontWeight.FromOpenTypeWeight((index % WeightCount) + 1);
        var stretch = FontStretch.FromOpenTypeStretch((index / WeightCount % StretchCount) + 1);
        return _measurer.Measure("a", Size, new(new("Helvetica"), FontStyles.Normal, weight, stretch));
    }
}
