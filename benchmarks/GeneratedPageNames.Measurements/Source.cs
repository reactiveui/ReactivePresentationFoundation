using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

namespace GeneratedPageNames.Measurements;

public interface IPageObservation
{
    object Root { get; }
    int TargetCount { get; }
    int DeclaredNameCount { get; }
    object Target(int index);
    string ReadName(int index);
    void Rename(int index, string name);
    object? Lookup(string name);
}

internal static class Program
{
    private static object? _sink;

    private static int Main(string[] args)
    {
        if (args.Length != 3) throw new ArgumentException("Use <immutable-runtime-directory> <page-fixture-assembly> <case>.");
        var runtime = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(runtime, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        return Run(Path.GetFullPath(args[1]), args[2]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string fixturePath, string name)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(fixturePath);
        var factories = assembly.GetType("PageNamesFixture.Factories", throwOnError: true)!;
        var construction = name.StartsWith("construct-", StringComparison.Ordinal);
        var width = construction ? int.Parse(name.AsSpan("construct-".Length), CultureInfo.InvariantCulture) : 1;
        if (construction && width is not (0 or 1 or 4 or 32)) throw new ArgumentException("Unknown construction width.");
        var factoryName = name is "hidden-before-layout" or "lifetime" ? "CreateHidden" : "Create" + width.ToString(CultureInfo.InvariantCulture);
        var factory = factories.GetMethod(factoryName, BindingFlags.Public | BindingFlags.Static)!.CreateDelegate<Func<IPageObservation>>();
        if (name == "hidden-before-layout" || name == "alias-after-rename") return CheckName(factory, name);
        if (name == "lifetime") return CheckLifetime(factory);
        var warmup = construction ? 16 : 128;
        var iterations = construction ? 512 : 4096;
        var coherent = true;
        IPageObservation? prepared = null;
        object? expected = null;
        Action operation;
        if (construction) operation = () => _sink = factory();
        else if (name == "lookup-visual")
        {
            prepared = factory();
            expected = prepared.Target(0);
            operation = () => { _sink = prepared.Lookup("N00"); coherent &= ReferenceEquals(_sink, expected); };
        }
        else if (name == "allocation-gc-positive-control") operation = static () => _sink = new byte[65536];
        else throw new ArgumentException("Unknown page observer case: " + name);
        for (var index = 0; index < warmup; index++) operation();
        if (construction) coherent &= CheckShape((IPageObservation)_sink!, width);
        if (!coherent) throw new InvalidOperationException("Page warmup coherence failed.");
        var ownerThread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        coherent &= ownerThread == Environment.CurrentManagedThreadId;
        if (construction) coherent &= CheckShape((IPageObservation)_sink!, width);
        if (name == "lookup-visual") coherent &= ReferenceEquals(_sink, expected);
        if (name == "allocation-gc-positive-control") coherent &= _sink is byte[] { Length: 65536 } && allocated >= (long)iterations * 65536 && GC.CollectionCount(0) > gen0;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, declaredNames = construction ? width : 1, fixedVisualChildren = 32, warmup, iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, ownerThread, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(prepared);
        GC.KeepAlive(expected);
        GC.KeepAlive(_sink);
        return coherent ? 0 : 1;
    }

    private static bool CheckShape(IPageObservation page, int width)
    {
        if (!ReferenceEquals(page.Root, page) || page.TargetCount != 32 || page.DeclaredNameCount != width) return false;
        for (var index = 0; index < 32; index++)
        {
            if (page.Target(index) is null || page.ReadName(index) != (index < width ? "N" + index.ToString("D2", CultureInfo.InvariantCulture) : string.Empty)) return false;
            for (var prior = 0; prior < index; prior++) if (ReferenceEquals(page.Target(prior), page.Target(index))) return false;
        }
        return true;
    }

    private static int CheckName(Func<IPageObservation> factory, string name)
    {
        var page = factory();
        var index = name == "hidden-before-layout" ? 1 : 0;
        var expected = page.Target(index);
        var alias = name == "hidden-before-layout" ? "HiddenTarget" : "N00";
        if (name == "alias-after-rename") page.Rename(index, "Renamed");
        var actual = page.Lookup(alias);
        var supported = ReferenceEquals(actual, expected);
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, supported, foundObject = actual is not null, originalAlias = alias, currentName = page.ReadName(index), expectedIdentity = supported, result = supported ? 31 : 1, limitation = supported ? null : "This old generated page lacks the required registration behavior; no timing comparison is made." }));
        GC.KeepAlive(page);
        return 0;
    }

    private static int CheckLifetime(Func<IPageObservation> factory)
    {
        _sink = null;
        var targets = Retire(factory);
        for (var round = 0; round < 3; round++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        var ownerReleased = !targets[0].IsAlive;
        var childrenReleased = !targets[1].IsAlive && !targets[2].IsAlive;
        var coherent = ownerReleased && childrenReleased;
        Console.WriteLine(JsonSerializer.Serialize(new { name = "lifetime", measured = false, ownerReleased, childrenReleased, namedChildren = 2, collectionRounds = 3, coherent, result = coherent ? 31 : 0 }));
        return coherent ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] Retire(Func<IPageObservation> factory)
    {
        var page = factory();
        return [new WeakReference(page.Root), new WeakReference(page.Target(0)), new WeakReference(page.Target(1))];
    }
}
