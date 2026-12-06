// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Runs a sustained probe workload for separate EventPipe collection.</summary>
public static class TraceWorkload
{
    /// <summary>The number of operations used to warm up the probe.</summary>
    private const int WarmupCount = 1000;

    /// <summary>The length of the sampled workload.</summary>
    private const int DurationSeconds = 12;

    /// <summary>Runs one probe mode until enough events can be sampled.</summary>
    /// <param name="mode">Either open or closed.</param>
    public static void Run(string mode)
    {
        var open = mode switch { "open" => true, "closed" => false, _ => throw new ArgumentException("Unknown trace mode.", nameof(mode)) };
        var adapter = new GtkPlaceBenchmarkAdapter(1);
        for (var i = 0; i < WarmupCount; i++)
        {
            adapter.Run(open);
        }

        var start = Stopwatch.GetTimestamp();
        var duration = TimeSpan.FromSeconds(DurationSeconds);
        while (Stopwatch.GetElapsedTime(start) < duration)
        {
            adapter.Run(open);
        }
    }
}
