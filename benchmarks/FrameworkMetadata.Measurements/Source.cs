using System.Diagnostics;
using Expression = System.Linq.Expressions.Expression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private const FrameworkPropertyMetadataOptions Flags = FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault;
    private static object? _sink;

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
        var sharedDefault = new object();
        var alternateDefault = new object();
        PropertyChangedCallback sharedChanged = static (_, _) => { };
        CoerceValueCallback sharedCoerce = static (_, value) => value;
        var warmMetadata = new FrameworkPropertyMetadata(sharedDefault);
        var coherent = true;
        Action operation;
        switch (name)
        {
            case "fresh-default":
                operation = () => { var metadata = new FrameworkPropertyMetadata(); _sink = metadata; coherent &= HasFlags(metadata, false) && metadata.PropertyChangedCallback is null && metadata.CoerceValueCallback is null; };
                break;
            case "fresh-default-value":
                operation = () => { var metadata = new FrameworkPropertyMetadata(sharedDefault); _sink = metadata; coherent &= ReferenceEquals(metadata.DefaultValue, sharedDefault) && HasFlags(metadata, false); };
                break;
            case "fresh-flags":
                operation = () => { var metadata = new FrameworkPropertyMetadata(sharedDefault, Flags); _sink = metadata; coherent &= ReferenceEquals(metadata.DefaultValue, sharedDefault) && HasFlags(metadata, true); };
                break;
            case "fresh-callback-inputs":
                operation = () => { var metadata = new FrameworkPropertyMetadata(sharedDefault, Flags, sharedChanged) { CoerceValueCallback = sharedCoerce }; _sink = metadata; coherent &= ReferenceEquals(metadata.DefaultValue, sharedDefault) && HasFlags(metadata, true) && ReferenceEquals(metadata.PropertyChangedCallback, sharedChanged) && ReferenceEquals(metadata.CoerceValueCallback, sharedCoerce); };
                break;
            case "warm-flag-set-read":
                operation = () => { SetFlags(warmMetadata, true); coherent &= HasFlags(warmMetadata, true); SetFlags(warmMetadata, false); coherent &= HasFlags(warmMetadata, false); _sink = warmMetadata; };
                break;
            case "warm-default-value-set-read":
                operation = () => { warmMetadata.DefaultValue = sharedDefault; coherent &= ReferenceEquals(warmMetadata.DefaultValue, sharedDefault); warmMetadata.DefaultValue = alternateDefault; coherent &= ReferenceEquals(warmMetadata.DefaultValue, alternateDefault); _sink = warmMetadata; };
                break;
            case "merge-fresh":
                var merge = typeof(FrameworkPropertyMetadata).GetMethod("Merge", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, [typeof(PropertyMetadata), typeof(DependencyProperty)]);
                if (merge is null) return Unavailable(name, "Framework-specific protected Merge override is absent.");
                var inherited = new FrameworkPropertyMetadata(sharedDefault, Flags, sharedChanged) { CoerceValueCallback = sharedCoerce };
                var property = DependencyProperty.RegisterAttached("ObservedMetadataMerge", typeof(object), typeof(Program), inherited);
                var target = Expression.Parameter(typeof(FrameworkPropertyMetadata));
                var mergeAction = Expression.Lambda<Action<FrameworkPropertyMetadata>>(Expression.Call(target, merge, Expression.Constant(inherited, typeof(PropertyMetadata)), Expression.Constant(property)), target).Compile();
                operation = () => { var metadata = new FrameworkPropertyMetadata(); mergeAction(metadata); _sink = metadata; coherent &= ReferenceEquals(metadata.DefaultValue, sharedDefault) && HasFlags(metadata, true) && ReferenceEquals(metadata.PropertyChangedCallback, sharedChanged) && ReferenceEquals(metadata.CoerceValueCallback, sharedCoerce); };
                break;
            case "allocation-gc-positive-control":
                operation = static () => _sink = new byte[65536];
                break;
            default:
                throw new ArgumentException("Unknown metadata case: " + name);
        }
        for (var index = 0; index < Warmup; index++) operation();
        if (!coherent) throw new InvalidOperationException("Metadata warmup coherence failed.");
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
        if (name == "allocation-gc-positive-control") coherent &= _sink is byte[] { Length: 65536 } && allocated >= (long)Iterations * 65536 && GC.CollectionCount(0) > gen0;
        else coherent &= _sink is FrameworkPropertyMetadata;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, warmup = Warmup, iterations = Iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, gen0 = GC.CollectionCount(0) - gen0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2, elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, ownerThread, sinkType = _sink?.GetType().FullName, coherent, result = coherent ? 31 : 0 }));
        GC.KeepAlive(sharedDefault);
        GC.KeepAlive(alternateDefault);
        GC.KeepAlive(sharedChanged);
        GC.KeepAlive(sharedCoerce);
        GC.KeepAlive(_sink);
        return coherent ? 0 : 1;
    }

    private static bool HasFlags(FrameworkPropertyMetadata metadata, bool value) => metadata.AffectsMeasure == value && metadata.AffectsArrange == value && metadata.AffectsParentMeasure == value && metadata.AffectsParentArrange == value && metadata.AffectsRender == value && metadata.Inherits == value && metadata.BindsTwoWayByDefault == value;

    private static void SetFlags(FrameworkPropertyMetadata metadata, bool value)
    {
        metadata.AffectsMeasure = value;
        metadata.AffectsArrange = value;
        metadata.AffectsParentMeasure = value;
        metadata.AffectsParentArrange = value;
        metadata.AffectsRender = value;
        metadata.Inherits = value;
        metadata.BindsTwoWayByDefault = value;
    }

    private static int Unavailable(string name, string reason)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, reason }));
        return 0;
    }
}
