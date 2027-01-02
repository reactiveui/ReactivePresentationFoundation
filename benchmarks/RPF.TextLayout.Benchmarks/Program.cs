// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using BenchmarkDotNet.Running;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Runs a focused wrapped-text measurement workload.</summary>
internal static class Program
{
    /// <summary>Runs the selected benchmarks.</summary>
    /// <param name="args">BenchmarkDotNet arguments.</param>
    private static void Main(string[] args)
    {
        if (TryRunProfile(args))
        {
            return;
        }

        if (args is ["--desktop-observation", var size, var output] && int.TryParse(size, out var width))
        {
            ObserveDesktop(width, output);
            return;
        }

        if (args is ["--slice-stall", var count, var repetitions] && int.TryParse(count, out var paragraphs) && int.TryParse(repetitions, out var repeat))
        {
            FlowSliceStallObservation.Run(paragraphs, repeat, Console.Out);
            return;
        }

        if (args is ["--flow-edit", { } kind, { } place, var length, var times] && int.TryParse(length, out var blocks) && int.TryParse(times, out var edits))
        {
            FlowIncrementalElementsBenchmarks.RepeatEdit(kind, place, blocks, edits, Console.Out);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    /// <summary>Runs a profile workload when the arguments select one.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>Whether a profile workload ran.</returns>
    private static bool TryRunProfile(string[] args)
    {
        if (!IsProfile(args))
        {
            return TryRunHostedElementsProfile(args);
        }

        RunProfile(args[0]);
        return true;
    }

    /// <summary>Runs a hosted-element workload when requested for profiling.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>Whether the hosted-element workload ran.</returns>
    private static bool TryRunHostedElementsProfile(string[] args)
    {
        if (args is not ["--hosted-elements-profile", "pages" or "editor", var countText, var repeatText]
            || !int.TryParse(countText, out var elementCount) || !int.TryParse(repeatText, out var repetitions))
        {
            return false;
        }

        RichTextBoxHostedElementBenchmarks.Profile(args[1] == "pages", elementCount, repetitions);
        return true;
    }

    /// <summary>Checks whether the argument selects a trace workload.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>Whether a profiling workload was requested.</returns>
    private static bool IsProfile(string[] args) => args is [var kind] && (IsPaginationProfile(kind) || kind is
        "--minmax-profile" or "--formatter-paragraph-profile" or
            "--formatter-control-profile" or "--imaging-profile" or "--wic-layout-profile" or "--font-location-profile");

    /// <summary>Recognizes the pagination trace workloads.</summary>
    /// <param name="kind">The profile argument.</param>
    /// <returns>Whether a pagination workload was selected.</returns>
    private static bool IsPaginationProfile(string kind) =>
        kind is "--rich-table-copy" or "--nested-copy" or "--nested-pages" or "--compare-pages" or "--forced-pages" or "--background-pages";

    /// <summary>Runs the selected trace workload.</summary>
    /// <param name="kind">The profile argument.</param>
    private static void RunProfile(string kind)
    {
        var result = kind switch
        {
            _ when IsPaginationProfile(kind) => RunPaginationProfile(kind),
            "--font-location-profile" => FontLocationBenchmarks.Profile(),
            "--wic-layout-profile" => WicLayoutBenchmarks.Profile(),
            "--imaging-profile" => ImagingCachedBitmapBenchmarks.Profile(),
            "--minmax-profile" => MinMaxHardLineBenchmarks.Profile(),
            "--formatter-control-profile" => FormatterControlBenchmarks.Profile(),
            _ => FormatterParagraphBenchmarks.Profile(),
        };
        GC.KeepAlive(result);
    }

    /// <summary>Runs the requested pagination workload.</summary>
    /// <param name="kind">The pagination profile argument.</param>
    /// <returns>The number of pages produced.</returns>
    private static int RunPaginationProfile(string kind) =>
        kind switch
        {
            "--rich-table-copy" => FlowPaginationBenchmarks.ProfileBackground(table: true),
            "--nested-copy" => FlowPaginationBenchmarks.ProfileBackground(nested: true),
            "--nested-pages" => FlowPaginationBenchmarks.ProfileComparison(true),
            "--compare-pages" => FlowPaginationBenchmarks.ProfileComparison(),
            "--forced-pages" => FlowPaginationBenchmarks.ProfileBackground(true),
            _ => FlowPaginationBenchmarks.ProfileBackground(),
        };

    /// <summary>Records process memory while a freshly presented window remains open.</summary>
    /// <param name="width">The requested window width.</param>
    /// <param name="output">The output CSV file.</param>
    private static void ObserveDesktop(int width, string output)
    {
        using var process = Process.GetCurrentProcess();
        var before = process.WorkingSet64;
        var start = Stopwatch.GetTimestamp();
        var desktop = new DesktopRenderingBenchmarks { Width = width };
        desktop.SetUpUpdate();
        try
        {
            var elapsed = Stopwatch.GetElapsedTime(start);
            process.Refresh();
            var direct = desktop.HasDirectGpuFrame;
            string[] measurement =
            [
                "width,first-present-ms,working-set-before,working-set-after,private-bytes,gpu-surface,direct-gpu-frame",
                string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"{width},{elapsed.TotalMilliseconds:F3},{before},{process.WorkingSet64},{process.PrivateMemorySize64},{desktop.HasGpuSurface},{direct}"),
            ];
            File.WriteAllLines(output, measurement);
            if (OperatingSystem.IsLinux())
            {
                RecordDrmClients(Path.ChangeExtension(output, ".fdinfo"));
            }
        }
        finally
        {
            desktop.CloseWindow();
        }
    }

    /// <summary>Records available native driver counters without counting them as managed memory.</summary>
    /// <param name="output">The output path beside the process memory observation.</param>
    private static void RecordDrmClients(string output)
    {
        using var writer = File.CreateText(output);
        foreach (var descriptor in Directory.EnumerateFiles("/proc/self/fdinfo"))
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(descriptor);
            }
            catch (IOException)
            {
                // A descriptor can close between enumeration and reading its counters.
                continue;
            }

            foreach (var line in lines)
            {
                if (line.StartsWith("drm-", StringComparison.Ordinal))
                {
                    writer.WriteLine($"{Path.GetFileName(descriptor)} {line}");
                }
            }
        }
    }
}
