using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static readonly DependencyProperty Plain = DependencyProperty.RegisterAttached("ObservedPlain", typeof(object), typeof(Program), new PropertyMetadata((object?)null));
    private static readonly DependencyProperty Callback = DependencyProperty.RegisterAttached("ObservedCallback", typeof(object), typeof(Program), new PropertyMetadata(null, OnChanged));
    private static object? _sink;
    private static DependencyObject? _expectedOwner;
    private static int _callbacks;
    private static bool _callbackCoherent = true;

    private static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Use <immutable-runtime-directory> <case-name>.");
        var runtime = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(runtime, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        return Run(args[1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string name)
    {
        if (name == "foreign-thread") return CheckForeignThread();
        DependencyObject owner = name.StartsWith("fe-", StringComparison.Ordinal) ? new FrameworkElement() : new DependencyObject();
        _expectedOwner = owner;
        var first = new object();
        var second = new object();
        var coherent = true;
        Action operation;
        if (name.EndsWith("construction", StringComparison.Ordinal))
        {
            operation = name.StartsWith("fe-", StringComparison.Ordinal)
                ? static () => _sink = new FrameworkElement()
                : static () => _sink = new DependencyObject();
        }
        else if (name.EndsWith("set-clear", StringComparison.Ordinal))
        {
            operation = () => { owner.SetValue(Plain, first); coherent &= ReferenceEquals(owner.GetValue(Plain), first); owner.ClearValue(Plain); coherent &= owner.GetValue(Plain) is null; };
        }
        else if (name.EndsWith("current-clear", StringComparison.Ordinal))
        {
            operation = () => { owner.SetCurrentValue(Plain, first); coherent &= ReferenceEquals(owner.GetValue(Plain), first); owner.ClearValue(Plain); coherent &= owner.GetValue(Plain) is null; };
        }
        else if (name.EndsWith("replacement", StringComparison.Ordinal))
        {
            owner.SetValue(Plain, first);
            operation = () => { owner.SetValue(Plain, second); coherent &= ReferenceEquals(owner.GetValue(Plain), second); owner.SetValue(Plain, first); coherent &= ReferenceEquals(owner.GetValue(Plain), first); };
        }
        else if (name.EndsWith("read", StringComparison.Ordinal))
        {
            owner.SetValue(Plain, first);
            operation = () => { _sink = owner.GetValue(Plain); coherent &= ReferenceEquals(_sink, first); };
        }
        else if (name.EndsWith("callback-pair", StringComparison.Ordinal))
        {
            operation = () => { owner.SetValue(Callback, first); coherent &= ReferenceEquals(owner.GetValue(Callback), first); owner.ClearValue(Callback); coherent &= owner.GetValue(Callback) is null; };
        }
        else if (name == "allocation-gc-positive-control")
        {
            operation = static () => _sink = new byte[65536];
        }
        else throw new ArgumentException("Unknown case: " + name);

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
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        coherent &= _callbackCoherent && thread == Environment.CurrentManagedThreadId;
        if (name.EndsWith("callback-pair", StringComparison.Ordinal)) coherent &= _callbacks == 2 * (Warmup + Iterations);
        else coherent &= _callbacks == 0;
        if (name.EndsWith("construction", StringComparison.Ordinal)) coherent &= _sink?.GetType() == owner.GetType();
        if (name == "allocation-gc-positive-control") coherent &= _sink is byte[] { Length: 65536 } && allocated >= (long)Iterations * 65536 && GC.CollectionCount(0) > gen0;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, ownerType = owner.GetType().FullName, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, thread, callbackCount = _callbacks, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(owner);
        return coherent ? 0 : 1;
    }

    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        _callbacks++;
        _callbackCoherent &= ReferenceEquals(sender, _expectedOwner) && args.Property == Callback && !ReferenceEquals(args.OldValue, args.NewValue);
    }

    private static int CheckForeignThread()
    {
        var observations = new List<object>();
        var ownerThread = Environment.CurrentManagedThreadId;
        var coherent = true;
        foreach (var owner in new DependencyObject[] { new DependencyObject(), new FrameworkElement() })
        {
            var first = new object();
            owner.SetValue(Plain, first);
            foreach (var name in new[] { "set", "current", "clear", "read" })
            {
                Exception? error = null;
                var workerThread = ownerThread;
                var thread = new Thread(() =>
                {
                    workerThread = Environment.CurrentManagedThreadId;
                    try
                    {
                        switch (name)
                        {
                            case "set": owner.SetValue(Plain, new object()); break;
                            case "current": owner.SetCurrentValue(Plain, new object()); break;
                            case "clear": owner.ClearValue(Plain); break;
                            case "read": _ = owner.GetValue(Plain); break;
                        }
                    }
                    catch (Exception failure) { error = failure; }
                });
                thread.Start();
                var completed = thread.Join(TimeSpan.FromSeconds(10));
                var valid = completed && workerThread != ownerThread && error is InvalidOperationException && ReferenceEquals(owner.GetValue(Plain), first);
                coherent &= valid;
                observations.Add(new { ownerType = owner.GetType().FullName, name, completed, ownerThread, workerThread, error = error?.GetType().FullName, coherent = valid });
            }
        }
        Console.WriteLine(JsonSerializer.Serialize(new { name = "foreign-thread", observations, coherent, result = coherent ? 31 : 0 }));
        return coherent ? 0 : 1;
    }
}
