// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures newly supported logical screen metadata separately.</summary>
public class ImagingLogicalScreenBenchmarks
{
    /// <summary>The prepared field value.</summary>
    private const ushort FieldValue = 7;

    /// <summary>Stores prepared workload state.</summary>
    private BitmapMetadata _metadata = null!;

    /// <summary>Prepares the logical screen field.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _metadata = new("logscrdesc");
        _metadata.SetQuery("/Width", FieldValue);
    }

    /// <summary>Reads the logical screen width.</summary>
    /// <returns>The field value.</returns>
    [Benchmark]
    public object Width() => _metadata.GetQuery("/Width");
}
