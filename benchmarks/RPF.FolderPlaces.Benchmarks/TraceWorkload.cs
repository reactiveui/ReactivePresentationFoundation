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

    /// <summary>The GTK single-dot trace selector.</summary>
    private const string GtkDot = "gtk-dot";

    /// <summary>Runs one probe mode until enough events can be sampled.</summary>
    /// <param name="mode">The selected probe or single-place scenario.</param>
    public static void Run(string mode)
    {
        if (mode is GtkDot or "shared-normal" or "shared-nul")
        {
            var single = new SingleDotBenchmarkAdapter(mode switch { GtkDot => ".", "shared-nul" => ".\0ignored", _ => "fixture" });
            Func<bool> operation = mode == GtkDot ? single.RunGtk : single.RunShared;
            RunSingle(operation);
            return;
        }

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

    /// <summary>Samples an individual resolver path after warmup.</summary>
    /// <param name="operation">The cached resolver operation.</param>
    private static void RunSingle(Func<bool> operation)
    {
        for (var i = 0; i < WarmupCount; i++)
        {
            _ = operation();
        }

        var start = Stopwatch.GetTimestamp();
        var duration = TimeSpan.FromSeconds(DurationSeconds);
        while (Stopwatch.GetElapsedTime(start) < duration)
        {
            _ = operation();
        }
    }
}
