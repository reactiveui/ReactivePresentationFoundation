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

    /// <summary>The representative long input length.</summary>
    private const int LongInputLength = 128;

    /// <summary>The observed first-component boundary.</summary>
    private const int RootedComponentLimit = 255;

    /// <summary>The GTK single-dot trace selector.</summary>
    private const string GtkDot = "gtk-dot";

    /// <summary>Reports a warmed thread-local allocation check for one relative-place path.</summary>
    /// <param name="mode">The nested or trailing path.</param>
    /// <returns>The measured bytes and iteration count.</returns>
    public static string MeasureAllocation(string mode)
    {
        if (mode == "long-normal")
        {
            return MeasureLongNormalAllocation();
        }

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
        if (TryRunPreflight(mode))
        {
            return;
        }

        if (IsDriveMode(mode))
        {
            RunDrive(mode);
            return;
        }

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

    /// <summary>Profiles asynchronous GTK custom-place preparation.</summary>
    /// <param name="input">The benchmark shortcut fixture.</param>
    /// <returns>Whether the requested mode was handled.</returns>
    private static bool TryRunPreflight(string input)
    {
        if (input is not ("gtk-preflight" or "gtk-known"))
        {
            return false;
        }

        using var preflight = new GtkPreflightBenchmarkAdapter(input == "gtk-known" ? "known" : "injected");
        for (var index = 0; index < WarmupCount; index++)
        {
            _ = preflight.Run();
        }

        var timer = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(timer).TotalSeconds < DurationSeconds)
        {
            _ = preflight.Run();
        }

        return true;
    }

    /// <summary>Measures the warmed shared resolver's long ordinary-name allocations.</summary>
    /// <returns>The measured bytes and operation count.</returns>
    private static string MeasureLongNormalAllocation()
    {
        var adapter = new SingleDotBenchmarkAdapter(new string('a', LongInputLength));
        for (var index = 0; index < WarmupCount; index++)
        {
            _ = adapter.RunShared();
        }

        const int iterations = 100_000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < iterations; index++)
        {
            _ = adapter.RunShared();
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"long-normal: {bytes} bytes / {iterations} operations");
    }

    /// <summary>Identifies drive-relative and control trace workloads.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>Whether it is a drive workload.</returns>
    private static bool IsDriveMode(string mode) => mode is "gtk-drive" or "shared-drive" or "gtk-drive-control" or "shared-drive-control"
        or "gtk-short-colon" or "shared-short-colon" or "gtk-empty-colon" or "shared-empty-colon"
        || IsExtendedDriveMode(mode);

    /// <summary>Identifies additional colon-prefix trace workloads.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>Whether it is an extended colon workload.</returns>
    private static bool IsExtendedDriveMode(string mode) => mode is "gtk-namespace" or "shared-namespace" or "gtk-long-invalid" or "shared-long-invalid"
        or "gtk-long-normal" or "shared-long-normal" or "gtk-long-invalid-sized" or "shared-long-invalid-sized"
        || IsSeparatorMode(mode);

    /// <summary>Identifies separator-before-colon and control trace workloads.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>Whether the selector measures separator handling.</returns>
    private static bool IsSeparatorMode(string mode) => mode is "gtk-slash-colon" or "shared-slash-colon" or "gtk-slash-normal" or "shared-slash-normal"
        or "gtk-rooted-slash" or "shared-rooted-slash" or "gtk-rooted-control" or "shared-rooted-control"
        || IsComponentMode(mode);

    /// <summary>Identifies first-component boundary trace workloads.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>Whether the selector measures a component boundary.</returns>
    private static bool IsComponentMode(string mode) => mode is "gtk-component-255" or "shared-component-255" or "gtk-component-256" or "shared-component-256";

    /// <summary>Samples a drive-relative or control input through the selected resolver.</summary>
    /// <param name="mode">The selected trace mode.</param>
    private static void RunDrive(string mode)
    {
        var input = GetTraceInput(mode);
        var drive = new SingleDotBenchmarkAdapter(input);
        RunSingle(mode.StartsWith("gtk", StringComparison.Ordinal) ? drive.RunGtk : drive.RunShared);
    }

    /// <summary>Gets a long or short input for a trace selector.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>The input used by the resolver.</returns>
    private static string GetTraceInput(string mode)
    {
        if (mode.EndsWith("component-255", StringComparison.Ordinal))
        {
            return $"C:\\{new string('a', RootedComponentLimit)}";
        }

        if (mode.EndsWith("component-256", StringComparison.Ordinal))
        {
            return $"C:\\{new string('a', RootedComponentLimit + 1)}";
        }

        if (mode.EndsWith("rooted-slash", StringComparison.Ordinal))
        {
            return "C:/Windows";
        }

        if (mode.EndsWith("rooted-control", StringComparison.Ordinal))
        {
            return "C:\\nonexistent-rpf\\child";
        }

        var normal = mode.EndsWith("long-normal", StringComparison.Ordinal);
        if (normal || mode.EndsWith("long-invalid-sized", StringComparison.Ordinal))
        {
            var prefix = new string('a', LongInputLength);
            return normal ? prefix : $"{prefix}_:first";
        }

        return GetDriveInput(mode);
    }

    /// <summary>Gets the short input for a trace selector.</summary>
    /// <param name="mode">The selected trace mode.</param>
    /// <returns>The input used by the resolver.</returns>
    private static string GetDriveInput(string mode) => mode switch
        {
            "gtk-short-colon" or "shared-short-colon" => "1:first",
            "gtk-empty-colon" or "shared-empty-colon" => ":first",
            "gtk-namespace" or "shared-namespace" => "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}",
            "gtk-long-invalid" or "shared-long-invalid" => "a_:first",
            "gtk-slash-colon" or "shared-slash-colon" => "missing-rpf/a:first",
            "gtk-slash-normal" or "shared-slash-normal" => "missing-rpf/child",
            _ => mode.EndsWith("control", StringComparison.Ordinal) ? "folder" : "C:first",
        };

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
