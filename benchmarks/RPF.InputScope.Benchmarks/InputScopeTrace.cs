// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.InputScope.Benchmarks;

/// <summary>Runs sustained input-scope lookups for separate profiling.</summary>
public static class InputScopeTrace
{
    /// <summary>The length of the sampled workload.</summary>
    private const int DurationSeconds = 12;

    /// <summary>Runs a sustained workload for separate EventPipe profiling.</summary>
    /// <param name="mode">Converter, metadata, or metadata-name.</param>
    public static void Run(string mode)
    {
        var benchmark = new InputScopeBenchmarks { Name = mode == "metadata-name" };
        benchmark.Setup();
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(DurationSeconds))
        {
            _ = mode switch
            {
                "converter" => (object)benchmark.Converter(),
                "metadata" or "metadata-name" => benchmark.Metadata()!,
                _ => throw new ArgumentException("Unknown trace mode.", nameof(mode)),
            };
        }
    }
}
