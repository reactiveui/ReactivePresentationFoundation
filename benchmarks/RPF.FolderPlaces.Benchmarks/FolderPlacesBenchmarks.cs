// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures custom-place probing for open and closed choosers.</summary>
public class FolderPlacesBenchmarks
{
    /// <summary>The prebuilt benchmark fixture.</summary>
    private GtkPlaceBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the number of configured places.</summary>
    [Params(0, 1, 8)]
    public int Count { get; set; }

    /// <summary>Gets or sets whether the chooser is open.</summary>
    [Params(false, true)]
    public bool Open { get; set; }

    /// <summary>Creates the caller collection outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup() => _adapter = new(Count);

    /// <summary>Runs a complete probe.</summary>
    [Benchmark]
    public void Probe() => _adapter.Run(Open);
}
