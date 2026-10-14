// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ViewportPerformanceProbe;

/// <summary>Groups the already captured scalar samples without a managed allocation or mutable tuple copy.</summary>
/// <param name="WallMilliseconds">The captured elapsed wall milliseconds.</param>
/// <param name="CpuMilliseconds">The captured real process CPU delta.</param>
/// <param name="OwnerAllocatedBytes">The captured exact owner managed allocation delta.</param>
/// <param name="TotalAllocatedBytes">The captured approximate process managed allocation delta.</param>
internal readonly record struct ProbeIntervalResult(
    double WallMilliseconds,
    double CpuMilliseconds,
    long OwnerAllocatedBytes,
    long TotalAllocatedBytes);
