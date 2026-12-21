// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.Bindings.Benchmarks;

/// <summary>Measures the reverse conversion failure observed by a two-way binding.</summary>
public class RibbonIconConverterBenchmarks
{
    /// <summary>The converter shared by the binding calls.</summary>
    private readonly RibbonWindowSmallIconConverter _converter = new();

    /// <summary>Exercises the public reverse conversion and observes its exception.</summary>
    /// <returns>The exception raised by the converter.</returns>
    [Benchmark]
    public Exception ConvertBack()
    {
        try
        {
            _ = _converter.ConvertBack(null!, typeof(ImageSource), null!, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (error is NotSupportedException or NotImplementedException)
        {
            return error;
        }

        throw new InvalidOperationException();
    }
}
