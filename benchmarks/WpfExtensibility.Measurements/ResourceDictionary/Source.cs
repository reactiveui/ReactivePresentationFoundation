using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static object? _sink;

    private static int Main(string[] args)
    {
        if (args.Length != 3) throw new ArgumentException("Use <immutable-runtime> <genuine-factory.dll> <case>.");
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
        Func<object>? factory = null;
        var derived = name.StartsWith("derived-", StringComparison.Ordinal);
        if (derived || name == "base-construction")
        {
            try
            {
                var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(fixturePath);
                var method = assembly.GetType("DictionaryFactories", true)!.GetMethod(derived ? "Derived" : "Ordinary", BindingFlags.Public | BindingFlags.Static)!;
                factory = method.CreateDelegate<Func<object>>();
                var probe = (ResourceDictionary)factory();
                if (probe.Count != 0 || derived && probe.GetType().FullName != "ObservedDerivedDictionary") throw new InvalidOperationException("Factory coherence failed.");
            }
            catch (Exception error) when (derived && error is TypeLoadException or MissingMethodException or TargetInvocationException)
            {
                Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, supported = false, errorType = error.GetType().FullName, error.Message }));
                return 0;
            }
        }
        if (name is "weak-owner" or "derived-weak-owner") return Lifetime(name, factory ?? (static () => new ResourceDictionary()));
        var key = new object();
        var first = new object();
        var second = new object();
        var dictionary = derived ? (ResourceDictionary)factory!() : new ResourceDictionary();
        dictionary[key] = first;
        var merged = new ResourceDictionary();
        merged.MergedDictionaries.Add(new ResourceDictionary { [key] = second });
        merged.MergedDictionaries.Add(dictionary);
        var coherent = true;
        Action operation;
        switch (name)
        {
            case "base-construction":
            case "derived-construction":
                operation = () => { var current = (ResourceDictionary)factory!(); _sink = current; coherent &= current.Count == 0; };
                break;
            case "local-read":
                operation = () => { var value = dictionary[key]; _sink = value; coherent &= ReferenceEquals(value, first); };
                break;
            case "merged-read":
                operation = () => { var value = merged[key]; _sink = value; coherent &= ReferenceEquals(value, first); };
                break;
            case "key-replace":
            case "derived-key-replace":
                operation = () => { dictionary[key] = second; coherent &= ReferenceEquals(dictionary[key], second); dictionary[key] = first; coherent &= ReferenceEquals(dictionary[key], first); _sink = dictionary; };
                break;
            case "key-add-remove":
                dictionary.Remove(key);
                operation = () => { dictionary.Add(key, first); coherent &= dictionary.Count == 1 && ReferenceEquals(dictionary[key], first); coherent &= ((IDictionary<object, object>)dictionary).Remove(key) && dictionary.Count == 0; _sink = dictionary; };
                break;
            case "allocation-gc-positive-control":
                operation = static () => _sink = new byte[65536];
                break;
            default:
                throw new ArgumentException("Unknown case: " + name);
        }
        for (var index = 0; index < Warmup; index++) operation();
        if (!coherent) throw new InvalidOperationException("Warmup coherence failed.");
        var thread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) operation();
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        coherent &= thread == Environment.CurrentManagedThreadId;
        if (name == "allocation-gc-positive-control") coherent &= _sink is byte[] { Length: 65536 } && allocated >= (long)Iterations * 65536 && GC.CollectionCount(0) > gen0;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, supported = true, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = ticks, stopwatchFrequency = Stopwatch.Frequency, ownerThread = thread, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(dictionary);
        GC.KeepAlive(merged);
        GC.KeepAlive(_sink);
        return coherent ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Lifetime(string name, Func<object> factory)
    {
        var state = Retire(factory);
        Collect();
        var retiredReleased = !state.Dictionary.IsAlive && !state.Payload.IsAlive;
        var ownerAlive = state.OwnerWeak.IsAlive && state.Owner is not null;
        Release(state);
        Collect();
        var ownerReleased = !state.OwnerWeak.IsAlive;
        var coherent = state.Coherent && retiredReleased && ownerAlive && ownerReleased;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, supported = true, initialCoherence = state.Coherent, retiredReleased, ownerAlive, ownerReleased, coherent, result = coherent ? 31 : 0 }));
        return coherent ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Targets Retire(Func<object> factory)
    {
        var dictionary = (ResourceDictionary)factory();
        var key = new object();
        var payload = new object();
        dictionary[key] = payload;
        var owner = new FrameworkElement();
        owner.Resources.MergedDictionaries.Add(dictionary);
        owner.SetResourceReference(FrameworkElement.DataContextProperty, key);
        var coherent = ReferenceEquals(owner.GetValue(FrameworkElement.DataContextProperty), payload);
        owner.ClearValue(FrameworkElement.DataContextProperty);
        coherent &= owner.Resources.MergedDictionaries.Remove(dictionary);
        coherent &= owner.GetValue(FrameworkElement.DataContextProperty) is null;
        return new Targets { Owner = owner, OwnerWeak = new WeakReference(owner), Dictionary = new WeakReference(dictionary), Payload = new WeakReference(payload), Coherent = coherent };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Release(Targets state) => state.Owner = null;

    private static void Collect()
    {
        for (var index = 0; index < 4; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    private sealed class Targets
    {
        internal FrameworkElement? Owner;
        internal required WeakReference OwnerWeak;
        internal required WeakReference Dictionary;
        internal required WeakReference Payload;
        internal bool Coherent;
    }
}
