using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static object? _lastOwner;
    private static object? _lastRead;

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
        var sharedContent = new object();
        var sharedTemplate = new DataTemplate();
        Func<ContentControl> factory = name.StartsWith("user-", StringComparison.Ordinal)
            ? static () => new UserControl() : static () => new ContentControl();
        var coherent = true;
        Action operation;
        switch (name)
        {
            case "content-construction":
            case "user-construction":
                operation = () => _lastOwner = factory();
                break;
            case "content-first-set":
            case "user-first-set":
                operation = () =>
                {
                    var owner = factory();
                    owner.Content = sharedContent;
                    _lastRead = owner.Content;
                    coherent &= ReferenceEquals(_lastRead, sharedContent);
                    _lastOwner = owner;
                };
                break;
            case "content-first-set-clear":
            case "user-first-set-clear":
                operation = () =>
                {
                    var owner = factory();
                    owner.Content = sharedContent;
                    _lastRead = owner.Content;
                    coherent &= ReferenceEquals(_lastRead, sharedContent);
                    owner.Content = null;
                    coherent &= owner.Content is null;
                    _lastOwner = owner;
                };
                break;
            case "content-first-template-clear":
            case "user-first-template-clear":
                operation = () =>
                {
                    var owner = factory();
                    owner.ContentTemplate = sharedTemplate;
                    _lastRead = owner.ContentTemplate;
                    coherent &= ReferenceEquals(_lastRead, sharedTemplate);
                    owner.ContentTemplate = null;
                    coherent &= owner.ContentTemplate is null;
                    _lastOwner = owner;
                };
                break;
            case "fce-construction":
                operation = static () => _lastOwner = new FrameworkContentElement();
                break;
            case "fce-default-context-read":
                operation = () =>
                {
                    var owner = new FrameworkContentElement();
                    _lastRead = owner.GetValue(FrameworkElement.DataContextProperty);
                    coherent &= _lastRead is null;
                    _lastOwner = owner;
                };
                break;
            case "allocation-gc-positive-control":
                operation = static () => _lastOwner = new byte[65536];
                break;
            default:
                throw new ArgumentException("Unknown first-use case: " + name);
        }
        for (var index = 0; index < Warmup; index++) operation();
        if (!coherent) throw new InvalidOperationException("First-use warmup coherence failed.");
        var ownerThread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        coherent &= ownerThread == Environment.CurrentManagedThreadId;
        if (name.StartsWith("user-", StringComparison.Ordinal)) coherent &= _lastOwner?.GetType() == typeof(UserControl);
        if (name.StartsWith("content-", StringComparison.Ordinal)) coherent &= _lastOwner?.GetType() == typeof(ContentControl);
        if (name.StartsWith("fce-", StringComparison.Ordinal)) coherent &= _lastOwner?.GetType() == typeof(FrameworkContentElement);
        if (name.EndsWith("first-set", StringComparison.Ordinal)) coherent &= ReferenceEquals(((ContentControl)_lastOwner!).Content, sharedContent);
        if (name.EndsWith("first-set-clear", StringComparison.Ordinal)) coherent &= ((ContentControl)_lastOwner!).Content is null;
        if (name.EndsWith("first-template-clear", StringComparison.Ordinal)) coherent &= ((ContentControl)_lastOwner!).ContentTemplate is null;
        if (name == "allocation-gc-positive-control") coherent &= _lastOwner is byte[] { Length: 65536 } && allocated >= (long)Iterations * 65536 && GC.CollectionCount(0) > gen0;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, warmup = Warmup, iterations = Iterations, freshOwnerPerOperation = true, sharedPayloadSetupExcluded = true, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, ownerThread, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(sharedContent);
        GC.KeepAlive(sharedTemplate);
        GC.KeepAlive(_lastOwner);
        GC.KeepAlive(_lastRead);
        return coherent ? 0 : 1;
    }
}
