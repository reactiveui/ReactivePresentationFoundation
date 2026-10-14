// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ViewportPerformanceProbe;

/// <summary>Records observations of the bounded interval without inventing display throughput.</summary>
/// <param name="WallMilliseconds">Wall time of owner work and actual completion waits.</param>
/// <param name="ProcessCpuMilliseconds">Process CPU across managed and native threads.</param>
/// <param name="OwnerManagedAllocatedBytes">Exact managed allocations on the single owner thread.</param>
/// <param name="ProcessManagedAllocatedBytesApproximate">Approximate process-wide managed allocation delta.</param>
/// <param name="WorkingSetBefore">Observed RSS before the measured interval.</param>
/// <param name="WorkingSetAfter">Observed RSS after the measured interval.</param>
/// <param name="ProcessThreadsBefore">Observed OS process thread count before the interval.</param>
/// <param name="ProcessThreadsAfter">Observed OS process thread count after the interval.</param>
/// <param name="ProviderActorThreadsBefore">Actual provider-owned actor count before the interval.</param>
/// <param name="ProviderActorThreadsAfter">Actual provider-owned actor count after the interval.</param>
/// <param name="CompletedImages">Changed offscreen native images actually acquired and pixel-checked.</param>
/// <param name="LastSequence">The last actual image sequence.</param>
/// <param name="InitialMeshRevision">The first prepared mesh revision in the interval.</param>
/// <param name="FinalMeshRevision">The final prepared mesh revision in the interval.</param>
/// <param name="CompletionMilliseconds">Individual mutation-to-readback times, including bounded waits and validation.</param>
internal sealed record ProbeMetrics(
    double WallMilliseconds,
    double ProcessCpuMilliseconds,
    long OwnerManagedAllocatedBytes,
    long ProcessManagedAllocatedBytesApproximate,
    long WorkingSetBefore,
    long WorkingSetAfter,
    int ProcessThreadsBefore,
    int ProcessThreadsAfter,
    int ProviderActorThreadsBefore,
    int ProviderActorThreadsAfter,
    ulong CompletedImages,
    ulong LastSequence,
    ulong InitialMeshRevision,
    ulong FinalMeshRevision,
    double[] CompletionMilliseconds);
