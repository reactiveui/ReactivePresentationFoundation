// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures public GIF metadata query contracts.</summary>
public class ImagingMetadataBenchmarks
{
    /// <summary>The prepared field value.</summary>
    private const ushort FieldValue = 7;

    /// <summary>Stores prepared workload state.</summary>
    private BitmapMetadata _delay = null!;

    /// <summary>Stores prepared workload state.</summary>
    private BitmapMetadata _container = null!;

    /// <summary>Prepares populated metadata outside measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _delay = new("grctlext");
        _container = new("gif");
        _container.SetQuery("/imgdesc/Width", FieldValue);
    }

    /// <summary>Reads the standalone delay.</summary>
    /// <returns>The field value.</returns>
    [Benchmark]
    public object Delay() => _delay.GetQuery("/Delay");

    /// <summary>Reads a populated container field.</summary>
    /// <returns>The field value.</returns>
    [Benchmark]
    public object Width() => _container.GetQuery("/imgdesc/Width");
}
