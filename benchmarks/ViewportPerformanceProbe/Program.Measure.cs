// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Presentation;
using RPF.Viewport.Rust;

namespace ViewportPerformanceProbe;

/// <summary>Measures actual owner work and completed offscreen native images.</summary>
internal static partial class Program
{
    /// <summary>Measures a bounded workload without creating another sampler or owner thread.</summary>
    /// <param name="provider">The actual native provider.</param>
    /// <param name="scene">The owner-thread scene.</param>
    /// <param name="workload">The independent operation kind.</param>
    /// <param name="iterations">The bounded operation count.</param>
    /// <param name="idleMilliseconds">The actual idle observation interval.</param>
    /// <param name="initial">The immutable snapshot prepared before measurement.</param>
    /// <param name="current">The independently retained newest image.</param>
    /// <returns>Measured process/owner observations and completion latencies.</returns>
    private static ProbeMetrics Measure(
        RustViewportProvider provider,
        ProbeScene scene,
        ProbeWorkload workload,
        int iterations,
        int idleMilliseconds,
        ViewportSceneSnapshot initial,
        ref IViewportFrameLease current)
    {
        var changing = workload is ProbeWorkload.Camera or ProbeWorkload.Transform or ProbeWorkload.GeometryBuffers;
        double[] latencies = changing ? new double[iterations] : [];
        var initialMesh = initial.Meshes.Span[0];
        var revision = initialMesh.Revision;
        var sequence = current.Sequence;
        var owner = Environment.CurrentManagedThreadId;
        using var process = Process.GetCurrentProcess();
        var initializer = new ProbeMetricInitializer(process, provider, initialMesh.Revision, latencies);
        var cpuBefore = process.TotalProcessorTime;
        var totalBefore = GC.GetTotalAllocatedBytes();
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        ulong completed = 0;
        if (workload == ProbeWorkload.Idle)
        {
            Thread.Sleep(idleMilliseconds);
        }
        else
        {
            for (var index = 0; index < iterations; index++)
            {
                if (changing)
                {
                    var frameStarted = Stopwatch.GetTimestamp();
                    scene.Update(workload, index + WarmupFrames);
                    var snapshot = scene.Source.Prepare(1, 1)!;
                    revision = ValidateMesh(workload, snapshot, initialMesh, revision);
                    var next = Acquire(provider, scene.Source, sequence);
                    sequence = next.Sequence;
                    current.Dispose();
                    current = next;
                    RequireOriginalPixel(next);
                    completed++;
                    latencies[index] = Stopwatch.GetElapsedTime(frameStarted).TotalMilliseconds;
                    continue;
                }

                MeasureUnchanged(provider, scene.Source, workload, initial, current);
            }
        }

        var wall = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var ownerAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        var totalAllocated = GC.GetTotalAllocatedBytes() - totalBefore;
        process.Refresh();
        var cpu = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
        if (owner != Environment.CurrentManagedThreadId || provider.ActiveNativeClientThreads != 1)
        {
            throw new InvalidOperationException("The workload must remain on one actual owner while one provider actor stays active.");
        }

        var interval = new ProbeIntervalResult(wall, cpu, ownerAllocated, totalAllocated);
        return initializer.Complete(process, provider, in interval, completed, sequence, revision);
    }

    /// <summary>Executes one unchanged snapshot/acquire/retain operation against the real current frame.</summary>
    /// <param name="provider">The actual provider.</param>
    /// <param name="source">The actual owner source.</param>
    /// <param name="workload">The unchanged operation kind.</param>
    /// <param name="initial">The exact cached snapshot identity.</param>
    /// <param name="current">The independently retained actual image.</param>
    private static void MeasureUnchanged(
        RustViewportProvider provider,
        ViewportSceneSource source,
        ProbeWorkload workload,
        ViewportSceneSnapshot initial,
        IViewportFrameLease current)
    {
        if (workload == ProbeWorkload.NoopSnapshot)
        {
            if (!ReferenceEquals(source.Prepare(1, 1), initial))
            {
                throw new InvalidOperationException("An unchanged source must return its actual cached snapshot.");
            }

            return;
        }

        using var lease = workload == ProbeWorkload.Lease ? current.Retain() : provider.AcquireFrame(source, 1, 1);
        if (lease is not null && lease.Sequence == current.Sequence && ReferenceEquals(lease.CacheIdentity, current.CacheIdentity))
        {
            return;
        }

        throw new InvalidOperationException("An unchanged acquire/retain must share the actual current allocation.");
    }

    /// <summary>Checks mesh reuse or a genuinely increasing resource revision before awaiting native completion.</summary>
    /// <param name="workload">The changing workload.</param>
    /// <param name="snapshot">The real newly prepared snapshot.</param>
    /// <param name="initial">The initially shared mesh resource.</param>
    /// <param name="previousRevision">The last observed actual mesh revision.</param>
    /// <returns>The current actual mesh revision.</returns>
    private static ulong ValidateMesh(ProbeWorkload workload, ViewportSceneSnapshot snapshot, ViewportMeshResource initial, ulong previousRevision)
    {
        var mesh = snapshot.Meshes.Span[0];
        if (mesh.Id != initial.Id)
        {
            throw new InvalidOperationException("The workload must preserve shared mesh identity.");
        }

        if (workload == ProbeWorkload.GeometryBuffers)
        {
            if (mesh.Revision <= previousRevision)
            {
                throw new InvalidOperationException("Positions-buffer replacement must advance actual resource revision.");
            }

            return mesh.Revision;
        }

        if (!ReferenceEquals(mesh, initial))
        {
            throw new InvalidOperationException("Camera/transform-only work must retain the exact immutable prepared mesh object.");
        }

        return mesh.Revision;
    }
}
