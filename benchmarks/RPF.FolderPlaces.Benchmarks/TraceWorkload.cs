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

    /// <summary>Reports a warmed thread-local allocation check for one relative-place path.</summary>
    /// <param name="mode">The nested or trailing path.</param>
    /// <returns>The measured bytes and iteration count.</returns>
    public static string MeasureAllocation(string mode)
    {
        var path = mode switch
        {
            "nested" => "parent\\child\\grandchild\\leaf",
            "trailing" => "parent\\child\\",
            _ => throw new ArgumentException("Unknown allocation mode.", nameof(mode)),
        };
        var adapter = new NestedPlaceBenchmarkAdapter(path);
        for (var i = 0; i < WarmupCount; i++)
        {
            _ = adapter.Run();
        }

        const int iterations = 100_000;
        string? result = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = adapter.Run();
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(result);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{mode}: {bytes} bytes / {iterations} operations");
    }

    /// <summary>Runs one probe mode until enough events can be sampled.</summary>
    /// <param name="mode">The selected probe or single-place scenario.</param>
    public static void Run(string mode)
    {
        if (mode is "nested" or "trailing")
        {
            RunNested(mode);
            return;
        }

        if (mode is GtkDot or "shared-normal" or "shared-nul")
        {
            var single = new SingleDotBenchmarkAdapter(mode switch { GtkDot => ".", "shared-nul" => ".\0ignored", _ => "fixture" });
            Func<bool> operation = mode == GtkDot ? single.RunGtk : single.RunShared;
            RunSingle(operation);
            return;
        }

        RunProbe(mode);
    }

    /// <summary>Samples the GTK probe in the selected state.</summary>
    /// <param name="mode">Whether the chooser is open or closed.</param>
    private static void RunProbe(string mode)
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

    /// <summary>Samples a nested or trailing place after warmup.</summary>
    /// <param name="mode">The selected relative-place form.</param>
    private static void RunNested(string mode)
    {
        var nested = new NestedPlaceBenchmarkAdapter(mode == "nested" ? "parent\\child\\grandchild\\leaf" : "parent\\child\\");
        for (var i = 0; i < WarmupCount; i++)
        {
            _ = nested.Run();
        }

        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(DurationSeconds))
        {
            _ = nested.Run();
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
