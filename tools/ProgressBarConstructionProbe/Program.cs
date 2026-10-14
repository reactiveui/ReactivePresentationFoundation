using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Windows.Controls;

internal static class ProgressConstructionProbe
{
    private const int DefaultCount = 100000;
    private const int MaximumCount = 1000000;
    private const int WarmCount = 64;

    private static int Main(string[] args)
    {
        try
        {
            Run(args);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Run(string[] args)
    {
        if (args.Length is < 2 or > 3) throw new ArgumentException("SOURCE_ROOT LABEL [COUNT]");
        var count = args.Length == 3 ? int.Parse(args[2], CultureInfo.InvariantCulture) : DefaultCount;
        if (count is < 1 or > MaximumCount) throw new ArgumentOutOfRangeException(nameof(args), "Count must be between1 and1000000.");
        var owner = Environment.CurrentManagedThreadId;
        var before = ProbeEvidence.Capture(Path.GetFullPath(args[0]));
        var warm = new ProgressBar[WarmCount];
        for (var index = 0; index < warm.Length; index++) warm[index] = new ProgressBar();
        var controls = new ProgressBar[count];
        _ = Stopwatch.GetTimestamp();
        _ = GC.GetAllocatedBytesForCurrentThread();
        var generationBefore = CollectionCounts();

        var bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < controls.Length; index++) controls[index] = new ProgressBar();
        var elapsedTicks = Stopwatch.GetTimestamp() - start;
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;

        var generationAfter = CollectionCounts();
        if (owner != Environment.CurrentManagedThreadId) throw new InvalidOperationException("Measured construction left its owner thread.");
        var sampleIndices = new[] { 0, count / 2, count - 1 };
        var samples = sampleIndices.Select(index => new { index, value = controls[index].Value, loaded = controls[index].IsLoaded }).ToArray();
        var after = ProbeEvidence.Capture(Path.GetFullPath(args[0]));
        ProbeEvidence.RequireSame(before, after);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            label = args[1],
            actualConstructedCount = controls.Length,
            warmupConstructedCount = warm.Length,
            ownerManagedThreadId = owner,
            allocatedBytes,
            allocatedBytesPerActualControl = (double)allocatedBytes / count,
            elapsedTicks,
            stopwatchFrequency = Stopwatch.Frequency,
            elapsedSeconds = (double)elapsedTicks / Stopwatch.Frequency,
            generationBefore,
            generationAfter,
            samples,
            before,
            after,
            sourcesAndRuntimeUnchanged = true,
            limits = "Actual retained ProgressBar construction on one owner thread; no forced GC, lifecycle activation, private flags, native rendering, FPS or hardware claim. Source hashes attribute selected inputs; assembly hashes/MVID identify actual loaded runtime independently.",
        }));
        GC.KeepAlive(controls);
        GC.KeepAlive(warm);
    }

    private static int[] CollectionCounts() => [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];
}
