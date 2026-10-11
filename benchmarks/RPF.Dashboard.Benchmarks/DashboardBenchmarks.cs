// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;

namespace RPF.Dashboard.Benchmarks;

/// <summary>Compares identical dashboard sources on a persistent STA UI thread.</summary>
public sealed class DashboardBenchmarks : IDisposable
{
    /// <summary>Identifies the layout operation.</summary>
    private const int LayoutOperation = 2;

    /// <summary>Identifies the rendering operation.</summary>
    private const int RenderOperation = 3;

    /// <summary>Owns the UI worker.</summary>
    private DashboardSession? _session;

    /// <summary>Gets or sets the implementation under test.</summary>
    [Params("MicrosoftWpf", "Rpf")]
    public string Backend { get; set; } = "MicrosoftWpf";

    /// <summary>Gets or sets the deterministic sensor workload size.</summary>
    [Params(16, 64, 256)]
    public int SensorCount { get; set; }

    /// <summary>Gets the initialized UI session.</summary>
    private DashboardSession Session => _session ?? throw new InvalidOperationException("Dashboard is not initialized.");

    /// <summary>Loads and initializes the dashboard before measurement.</summary>
    [GlobalSetup]
    public void Setup() => _session = new(Backend, SensorCount);

    /// <summary>Measures the fixed dispatch overhead without UI work.</summary>
    [Benchmark]
    public void DispatchControl() => Session.Invoke(0);

    /// <summary>Applies precomputed telemetry to the existing bound visuals.</summary>
    [Benchmark]
    public void Binding() => Session.Invoke(1);

    /// <summary>Invalidates and completes dashboard layout.</summary>
    [Benchmark]
    public void Layout() => Session.Invoke(LayoutOperation);

    /// <summary>Renders the dashboard into a software image surface.</summary>
    [Benchmark]
    public void SoftwareRender() => Session.Invoke(RenderOperation);

    /// <summary>Closes windows and releases the worker thread.</summary>
    [GlobalCleanup]
    public void Cleanup() => _session?.Dispose();

    /// <summary>Releases the dashboard worker.</summary>
    public void Dispose() => Cleanup();
}
