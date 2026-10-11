// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Media;
using RPF.Wpf.Skia;

namespace RPF.Control.Benchmarks;

/// <summary>Runs bounded portable control workloads without a benchmark package dependency.</summary>
internal static class Program
{
    /// <summary>The warmup batch count.</summary>
    private const int Warmups = 3;

    /// <summary>The measured batch count.</summary>
    private const int Repeats = 7;

    /// <summary>The target batch duration in milliseconds.</summary>
    private const double TargetMilliseconds = 20;

    /// <summary>The maximum batch operation count.</summary>
    private const int MaximumOperations = 4096;

    /// <summary>The nanoseconds per second.</summary>
    private const double NanosecondsPerSecond = 1_000_000_000;

    /// <summary>The small item count.</summary>
    private const int SmallCount = 16;

    /// <summary>The medium item count.</summary>
    private const int MediumCount = 128;

    /// <summary>The large item count.</summary>
    private const int LargeCount = 1024;

    /// <summary>The generation containing long-lived objects.</summary>
    private const int LastGeneration = 2;

    /// <summary>The median sample index.</summary>
    private const int MedianIndex = Repeats / 2;

    /// <summary>The factor used to increase calibration batches.</summary>
    private const int CalibrationMultiplier = 2;

    /// <summary>The milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>Receives workload results so their computations remain observable.</summary>
    private static long _consumed;

    /// <summary>Runs preflight and the requested measurements.</summary>
    /// <param name="args">Optional --preflight or --help.</param>
    /// <returns>Zero on success, or a failing code for invalid arguments.</returns>
    private static int Main(string[] args)
    {
        var reporter = new CsvReporter(Console.Out);
        if (!ValidArguments(args))
        {
            new CsvReporter(Console.Error).Report("Usage: RPF.Control.Benchmarks [--preflight|--help]");
            return 1;
        }

        if (args.Length == 1 && args[0] == "--help")
        {
            reporter.Report("Portable ListBox/TabControl microbenchmarks; default runs all cases, --preflight verifies correctness only.");
            return 0;
        }

        TextServices.Measurer = new SkiaTextMeasurer();
        var preflightOnly = args.Length == 1;
        reporter.Report($"# {RuntimeInformation.FrameworkDescription}; {RuntimeInformation.OSDescription}; {RuntimeInformation.ProcessArchitecture}");
        reporter.Report($"# Stopwatch frequency={Stopwatch.Frequency}; warmups={Warmups}; samples={Repeats}; target batch={TargetMilliseconds} ms");
        reporter.Report("# Allocation is current-thread managed bytes; Skia font measurement included; native allocation/window/raster excluded.");
        if (!preflightOnly)
        {
            reporter.Report("control,items,workload,operations_per_sample,median_ns_per_op,min_ns_per_op,max_ns_per_op,median_bytes_per_op,min_bytes_per_op,max_bytes_per_op,gen0,gen1,gen2");
        }

        foreach (var count in new[] { SmallCount, MediumCount, LargeCount })
        {
            var session = new ControlSession(count);
            session.Preflight();
            if (preflightOnly)
            {
                reporter.Report($"# Preflight passed: {count} items, generated ListBox containers and explicit visual TabItem content.");
                continue;
            }

            foreach (var workload in session.Workloads)
            {
                Measure(workload, count, reporter);
            }
        }

        reporter.Report($"# Consumed result: {Volatile.Read(ref _consumed)}");
        return 0;
    }

    /// <summary>Checks the supported command line forms.</summary>
    /// <param name="args">The process arguments.</param>
    /// <returns>Whether the arguments are valid.</returns>
    private static bool ValidArguments(string[] args) => args.Length == 0 || (args.Length == 1 && args[0] is "--preflight" or "--help");

    /// <summary>Calibrates, warms, and measures one workload.</summary>
    /// <param name="workload">The operation and its labels.</param>
    /// <param name="count">The retained item count.</param>
    /// <param name="reporter">The CSV report destination.</param>
    private static void Measure(ControlWorkload workload, int count, CsvReporter reporter)
    {
        var operations = Calibrate(workload.Invoke);
        for (var i = 0; i < Warmups; i++)
        {
            _ = RunBatch(workload.Invoke, operations);
        }

        var times = new double[Repeats];
        var allocations = new double[Repeats];
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(LastGeneration);
        for (var i = 0; i < Repeats; i++)
        {
            var sample = RunBatch(workload.Invoke, operations);
            times[i] = sample.Ticks * NanosecondsPerSecond / Stopwatch.Frequency / operations;
            allocations[i] = (double)sample.Bytes / operations;
        }

        gen0 = GC.CollectionCount(0) - gen0;
        gen1 = GC.CollectionCount(1) - gen1;
        gen2 = GC.CollectionCount(LastGeneration) - gen2;
        Array.Sort(times);
        Array.Sort(allocations);
        var report = string.Create(
            CultureInfo.InvariantCulture,
            $"{workload.Control},{count},{workload.Name},{operations}," +
            $"{times[MedianIndex]:F2},{times[0]:F2},{times[^1]:F2}," +
            $"{allocations[MedianIndex]:F2},{allocations[0]:F2},{allocations[^1]:F2},{gen0},{gen1},{gen2}");
        reporter.Report(report);
    }

    /// <summary>Finds a bounded batch size targeting a useful clock interval.</summary>
    /// <param name="operation">The state-preserving operation.</param>
    /// <returns>The operations per sample.</returns>
    private static int Calibrate(Func<long> operation)
    {
        var operations = 1;
        while (true)
        {
            var sample = RunBatch(operation, operations);
            if (sample.Ticks * MillisecondsPerSecond / Stopwatch.Frequency >= TargetMilliseconds || operations == MaximumOperations)
            {
                return operations;
            }

            operations *= CalibrationMultiplier;
        }
    }

    /// <summary>Measures a batch while consuming every operation result.</summary>
    /// <param name="operation">The workload operation.</param>
    /// <param name="operations">The invocation count.</param>
    /// <returns>The elapsed ticks and thread allocation delta.</returns>
    private static (long Ticks, long Bytes) RunBatch(Func<long> operation, int operations)
    {
        var result = 0L;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < operations; i++)
        {
            result = unchecked(result + operation());
        }

        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Volatile.Write(ref _consumed, unchecked(Volatile.Read(ref _consumed) + result));
        return (elapsed, allocated);
    }
}
