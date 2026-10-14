// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Viewport.Rust;

namespace ViewportPerformanceProbe;

/// <summary>Captures metadata before sampling and constructs the report only after all measured counters stop.</summary>
internal sealed class ProbeMetricInitializer
{
    /// <summary>The observed starting RSS.</summary>
    private readonly long _workingSet;

    /// <summary>The observed starting OS process thread count.</summary>
    private readonly int _processThreads;

    /// <summary>The actual starting provider-owned actor count.</summary>
    private readonly int _actorThreads;

    /// <summary>The initial prepared shared-mesh revision.</summary>
    private readonly ulong _meshRevision;

    /// <summary>The existing bounded completion buffer allocated before measurement.</summary>
    private readonly double[] _latencies;

    /// <summary>Initializes a new instance of the <see cref="ProbeMetricInitializer"/> class.</summary>
    /// <param name="process">The caller-owned real process sampler.</param>
    /// <param name="provider">The actual provider whose actor is measured.</param>
    /// <param name="meshRevision">The initially prepared mesh revision.</param>
    /// <param name="latencies">The existing outside-interval completion buffer.</param>
    internal ProbeMetricInitializer(Process process, RustViewportProvider provider, ulong meshRevision, double[] latencies)
    {
        _meshRevision = meshRevision;
        _latencies = latencies;
        process.Refresh();
        _workingSet = process.WorkingSet64;
        _processThreads = process.Threads.Count;
        _actorThreads = provider.ActiveNativeClientThreads;
    }

    /// <summary>Builds observed metrics after the caller captures wall, allocation and CPU deltas.</summary>
    /// <param name="process">The caller-owned refreshed process sampler.</param>
    /// <param name="provider">The actual provider whose final actor count is sampled.</param>
    /// <param name="interval">The immutable values grouped only after all measurements and checks finish.</param>
    /// <param name="completed">The independently completed actual native images.</param>
    /// <param name="sequence">The final actual native sequence.</param>
    /// <param name="meshRevision">The final actual shared-mesh revision.</param>
    /// <returns>The observed report, allocated after the measured interval.</returns>
    internal ProbeMetrics Complete(
        Process process,
        RustViewportProvider provider,
        in ProbeIntervalResult interval,
        ulong completed,
        ulong sequence,
        ulong meshRevision) => new(
            interval.WallMilliseconds,
            interval.CpuMilliseconds,
            interval.OwnerAllocatedBytes,
            interval.TotalAllocatedBytes,
            _workingSet,
            process.WorkingSet64,
            _processThreads,
            process.Threads.Count,
            _actorThreads,
            provider.ActiveNativeClientThreads,
            completed,
            sequence,
            _meshRevision,
            meshRevision,
            _latencies);
}
