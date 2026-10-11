// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Wayland.Tests;

namespace RPF.Wayland.Configure.Benchmarks;

/// <summary>Measures configure dispatch through the scripted Wayland connection.</summary>
public class ConfigureBenchmarks : IDisposable
{
    /// <summary>The scripted compositor and window.</summary>
    private SeatCapabilityLifecycleTests.ConfigureBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the number of configure sequences per operation.</summary>
    [Params(1, 8)]
    public int Count { get; set; }

    /// <summary>Gets or sets whether the sequences include a toplevel proposal.</summary>
    [Params(false, true)]
    public bool WithProposal { get; set; }

    /// <summary>Starts the scripted compositor outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup() => _adapter = new();

    /// <summary>Processes a batch of configure sequences and their acknowledgements.</summary>
    [Benchmark]
    public void Configure() => _adapter.Run(Count, WithProposal);

    /// <summary>Releases the scripted compositor and window.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the benchmark resources.</summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adapter.Dispose();
        }
    }
}
