// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using RPF.Wpf.Skia;

namespace RPF.Interaction.Benchmarks;

/// <summary>Runs bounded portable input and timer workloads without a benchmark package dependency.</summary>
internal static class Program
{
    /// <summary>The number of unmeasured warmup batches.</summary>
    private const int Warmups = 3;

    /// <summary>The number of measured samples.</summary>
    private const int Samples = 7;

    /// <summary>The target duration of one calibrated batch.</summary>
    private const double TargetMilliseconds = 20;

    /// <summary>The maximum number of operations in a bounded batch.</summary>
    private const int MaximumOperations = 65_536;

    /// <summary>The nanoseconds in one second.</summary>
    private const double NanosecondsPerSecond = 1_000_000_000;

    /// <summary>The milliseconds in one second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The largest garbage-collection generation.</summary>
    private const int LastGeneration = 2;

    /// <summary>The median index of seven sorted sample values.</summary>
    private const int MedianIndex = Samples / 2;

    /// <summary>The multiplier used to calibrate batch sizes.</summary>
    private const int CalibrationMultiplier = 2;

    /// <summary>Retains every operation result to prevent unobserved-work elimination.</summary>
    private static long _consumed;

    /// <summary>Runs correctness preflight and, unless requested otherwise, all timed workloads.</summary>
    /// <param name="args">Optional --preflight or --help.</param>
    /// <returns>Zero on success, or one for unsupported arguments.</returns>
    private static int Main(string[] args)
    {
        var output = new CsvReporter(Console.Out);
        if (args.Length > 1 || (args.Length == 1 && args[0] is not ("--preflight" or "--help")))
        {
            new CsvReporter(Console.Error).Report("Usage: RPF.Interaction.Benchmarks [--preflight|--help]");
            return 1;
        }

        if (args.Length == 1 && args[0] == "--help")
        {
            output.Report("Portable DispatcherTimer, RepeatButton, GridSplitter, and PasswordBox benchmarks; --preflight verifies input reset and masked state only.");
            return 0;
        }

        TextServices.Measurer = new SkiaTextMeasurer();
        output.Report($"# {RuntimeInformation.FrameworkDescription}; {RuntimeInformation.OSDescription}; {RuntimeInformation.ProcessArchitecture}");
        output.Report($"# WindowsBase module={typeof(DispatcherTimer).Assembly.ManifestModule.ModuleVersionId}");
        output.Report($"# PresentationFramework module={typeof(RepeatButton).Assembly.ManifestModule.ModuleVersionId}");
        output.Report($"# Skia backend module={typeof(SkiaTextMeasurer).Assembly.ManifestModule.ModuleVersionId}");
        output.Report($"# Stopwatch frequency={Stopwatch.Frequency}; warmups={Warmups}; samples={Samples}; target batch={TargetMilliseconds} ms; cap={MaximumOperations} operations");
        output.Report("# Current-thread managed allocations; actual Skia font measurement included; native input/window/raster/native allocation excluded.");
        output.Report("# Real Dispatcher/DispatcherTimer with virtual monotonic time; reflection installs one UI dispatcher during setup only, outside every measured loop.");
        output.Report("# Repeat operation=one press + two timer clicks + release; drag operation=two committed opposing gestures + two layouts.");
        output.Report("# Typing operation=eight synthetic single-character events + Clear; validation uses secure lengths and concealed commands.");
        output.Report("# Password setup uses only fixed known synthetic input; reports contain lengths/counts and never read Password or emit plaintext input.");
        using var session = new InteractionSession();
        session.Preflight();
        output.Report("# Preflight passed: real callback counts, released gestures, restored grid tracks, empty cleared input, retained masked layout/drawing.");
        if (args.Length == 1)
        {
            return 0;
        }

        output.Report("control,workload,operations_per_sample,median_ns_per_op,min_ns_per_op,max_ns_per_op,median_bytes_per_op,min_bytes_per_op,max_bytes_per_op,gen0,gen1,gen2");
        foreach (var workload in session.Workloads)
        {
            workload.Prepare();
            Measure(workload, output);
            workload.Validate(workload.Invoke());
        }

        output.Report($"# Consumed result: {Volatile.Read(ref _consumed)}");
        return 0;
    }

    /// <summary>Calibrates, warms, and measures one state-restoring synchronous operation.</summary>
    /// <param name="workload">The labeled operation.</param>
    /// <param name="output">The invariant-culture CSV report destination.</param>
    private static void Measure(InteractionWorkload workload, CsvReporter output)
    {
        var operations = Calibrate(workload.Invoke);
        for (var i = 0; i < Warmups; i++)
        {
            _ = RunBatch(workload.Invoke, operations);
        }

        var times = new double[Samples];
        var allocations = new double[Samples];
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(LastGeneration);
        for (var i = 0; i < Samples; i++)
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
        output.Report(string.Create(
            CultureInfo.InvariantCulture,
            $"{workload.Control},{workload.Name},{operations},{times[MedianIndex]:F2},{times[0]:F2},{times[^1]:F2}," +
            $"{allocations[MedianIndex]:F2},{allocations[0]:F2},{allocations[^1]:F2},{gen0},{gen1},{gen2}"));
    }

    /// <summary>Finds a batch near 20 milliseconds within a fixed operation cap.</summary>
    /// <param name="operation">The synchronous result-producing operation.</param>
    /// <returns>The bounded operation count per sample.</returns>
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

    /// <summary>Measures elapsed time and allocation for one synchronous batch, consuming all results.</summary>
    /// <param name="operation">The measured operation.</param>
    /// <param name="operations">The invocation count.</param>
    /// <returns>The elapsed stopwatch ticks and current-thread allocation delta.</returns>
    private static (long Ticks, long Bytes) RunBatch(Func<long> operation, int operations)
    {
        var result = 0L;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var i = 0; i < operations; i++)
        {
            result = unchecked(result + operation());
        }

        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Volatile.Write(ref _consumed, unchecked(Volatile.Read(ref _consumed) + result));
        return (elapsed, allocated);
    }
}
