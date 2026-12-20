// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Wayland.Tests;

namespace RPF.Wayland.Configure.Benchmarks;

/// <summary>Measures caller-owned frames committed to a subsurface window, and hiding and showing it, through the scripted compositor.</summary>
public class SubsurfaceFrameBenchmarks : IDisposable
{
    /// <summary>The scripted compositor and windows.</summary>
    private SubsurfaceFrameBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the number of frames or cycles per operation.</summary>
    [Params(1, 8)]
    public int Count { get; set; }

    /// <summary>Starts the scripted compositor outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup() => _adapter = new();

    /// <summary>Commits frames to the shown subsurface.</summary>
    [Benchmark]
    public void CommitFrames() => _adapter.CommitFrames(Count);

    /// <summary>Commits a frame, hides and shows the subsurface.</summary>
    [Benchmark]
    public void HideAndShow() => _adapter.HideAndShow(Count);

    /// <summary>Releases the scripted compositor and windows.</summary>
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
