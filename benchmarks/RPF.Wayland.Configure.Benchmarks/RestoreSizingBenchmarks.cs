// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Wayland.Tests;

namespace RPF.Wayland.Configure.Benchmarks;

/// <summary>Measures application size requests interleaved with compositor transitions.</summary>
public class RestoreSizingBenchmarks : IDisposable
{
    /// <summary>The scripted compositor and window.</summary>
    private SeatCapabilityLifecycleTests.ConfigureBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the number of transitions per operation.</summary>
    [Params(1, 8)]
    public int Count { get; set; }

    /// <summary>Starts the scripted compositor outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup() => _adapter = new();

    /// <summary>Processes size requests and maximize/restore sequences.</summary>
    [Benchmark]
    public void ConfigureAndRestore() => _adapter.RunRestoreTransitions(Count);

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
