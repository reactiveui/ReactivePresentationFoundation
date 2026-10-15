using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace RPF.BindingBase.Evidence;

internal static partial class Program
{
    private static readonly string[] Cases = ["defaultBindingCreation", "bindAndClear", "retainedSourceNotificationAndRead", "explicitUpdateTarget", "retainedBindingContextRefresh", "targetDataContextReplacementAndRead", "unboundDependencyObjectSetAndClear", "unboundFrameworkElementSetAndClear", "unboundDependencyObjectCurrentAndClear", "unboundFrameworkElementCurrentAndClear"];

    private static int Main(string[] args)
    {
        if (args.Length is < 3 or > 5) throw new ArgumentException("baseline candidate output [iterations] [blocks]");
        var count = args.Length > 3 ? int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : Iterations;
        var blocks = args.Length > 4 ? int.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture) : 5;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(blocks);
        var baseline = new ProductContext("binding-baseline", args[0]);
        var candidate = new ProductContext("binding-candidate", args[1]);
        var before = baseline.LoadFromAssemblyPath(Path.Combine(baseline.Directory, "PresentationFramework.dll"));
        var after = candidate.LoadFromAssemblyPath(Path.Combine(candidate.Directory, "PresentationFramework.dll"));
        var oldBridge = new BindingRuntime(before);
        var newBridge = new BindingRuntime(after);
        if (ReferenceEquals(before.GetType("System.Windows.Data.Binding"), after.GetType("System.Windows.Data.Binding"))) throw new InvalidOperationException("Product contexts were unified.");
        using var process = Process.GetCurrentProcess();
        var samples = new List<Sample>();
        var completions = new List<object>();
        foreach (var name in Cases)
        {
            using var oldCase = CreateCase(name, oldBridge);
            using var newCase = CreateCase(name, newBridge);
            for (var index = 0; index < Warmup; index++) { oldCase.Operation(); newCase.Operation(); }
            _ = oldCase.Verify();
            _ = newCase.Verify();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            for (var block = 0; block < blocks; block++)
            {
                var order = block % 2 == 0 ? new[] { "baseline", "candidate", "candidate", "baseline" } : new[] { "candidate", "baseline", "baseline", "candidate" };
                for (var ordinal = 0; ordinal < order.Length; ordinal++)
                {
                    var phase = order[ordinal];
                    samples.Add(MeasurePaired(name, phase, block, ordinal, phase == "baseline" ? oldCase : newCase, count, process));
                }
            }

            oldCase.Dispose();
            newCase.Dispose();
            completions.Add(new { name, baseline = oldCase.Complete(), candidate = newCase.Complete() });
        }

        var loaded = new[] { baseline, candidate }.Select(context => new
        {
            context.Name,
            context.Directory,
            assemblies = context.Assemblies.OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal).Select(assembly => new { name = assembly.GetName().Name, path = assembly.Location, sha256 = Hash(assembly.Location) }).ToArray(),
        }).ToArray();
        var leaked = AssemblyLoadContext.Default.Assemblies.Select(assembly => assembly.GetName().Name!).Where(ProductContext.IsProductName).ToArray();
        if (leaked.Length != 0) throw new InvalidOperationException("A product dependency escaped into the Default context.");
        File.WriteAllText(args[2], JsonSerializer.Serialize(new
        {
            success = true,
            scope = "Same-process BCL-only paired observer, separate named noncollectible product AssemblyLoadContexts and shared BCL source model; setup-only reflection and identical compiled delegate bridge. GC costs are included and recorded per interval.",
            observerSha256 = Hash(typeof(Program).Assembly.Location),
            count,
            blocks,
            warmup = Warmup,
            retentionCapacityPerSide = Iterations,
            gcServer = System.Runtime.GCSettings.IsServerGC,
            gcLatencyMode = System.Runtime.GCSettings.LatencyMode.ToString(),
            runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            frameworkHashes = new { baseline = Hash(before.Location), candidate = Hash(after.Location) },
            leakedDefaultProductAssemblies = leaked,
            loaded,
            completions,
            samples,
        }, Options));
        return 0;
    }

    private static Sample MeasurePaired(string name, string phase, int block, int ordinal, RuntimeCase workload, int count, Process process)
    {
        var cpu = process.TotalProcessorTime;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var pause = GC.GetTotalPauseDuration();
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < count; index++) workload.Operation();
        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var paused = GC.GetTotalPauseDuration() - pause;
        var gen0Delta = GC.CollectionCount(0) - gen0;
        var gen1Delta = GC.CollectionCount(1) - gen1;
        var gen2Delta = GC.CollectionCount(2) - gen2;
        var cpuElapsed = process.TotalProcessorTime - cpu;
        var checksum = workload.Verify();
        return new(name, phase, block, ordinal, count, (double)elapsed * NanosecondsPerSecond / Stopwatch.Frequency / count,
            cpuElapsed.TotalNanoseconds / count, (double)allocatedBytes / count, gen0Delta, gen1Delta, gen2Delta, paused.TotalNanoseconds, checksum);
    }

    private static RuntimeCase CreateCase(string name, BindingRuntime bridge)
    {
        if (name == "defaultBindingCreation") return CreationCase(bridge);
        if (name == "bindAndClear") return AttachCase(bridge);
        if (name == "targetDataContextReplacementAndRead") return ContextCase(bridge);
        if (name.StartsWith("unbound", StringComparison.Ordinal)) return UnboundCase(name, bridge);
        return RetainedCase(name, bridge);
    }

    private static RuntimeCase CreationCase(BindingRuntime bridge)
    {
        var retained = new object[Iterations];
        var index = 0;
        return new(() => { retained[index % Iterations] = bridge.NewBinding(); index++; },
            () =>
            {
                var populated = retained.Count(value => value is not null);
                if (populated == 0 || retained[0].GetType().FullName != "System.Windows.Data.Binding") throw new InvalidOperationException("Constructor control did not retain real definitions.");
                return $"retained={populated};created={index}";
            }, () => GC.KeepAlive(retained), () => "no producer subscriptions");
    }

    private static RuntimeCase AttachCase(BindingRuntime bridge)
    {
        var target = bridge.NewTarget();
        var source = new Model();
        return new(() =>
            {
                Attach(bridge, target, source);
                bridge.Clear(target);
                if (source.Subscribers != 0) throw new InvalidOperationException("Attachment retained a retired producer subscription.");
            },
            () =>
            {
                if (source.Subscribers != 0 || bridge.GetExpression(target) is not null) throw new InvalidOperationException("Clear retained an expression.");
                return $"subscribers={source.Subscribers};target={bridge.GetText(target)}";
            }, () => bridge.Clear(target), () => RequireNoSubscribers(source));
    }

    private static RuntimeCase RetainedCase(string name, BindingRuntime bridge)
    {
        var target = bridge.NewTarget();
        var source = new Model();
        Attach(bridge, target, source);
        var expression = bridge.GetExpression(target);
        Action operation = name switch
        {
            "retainedSourceNotificationAndRead" => () => { source.Text = source.Text == InitialText ? ChangedText : InitialText; RequireTransfer(bridge, target, source); },
            "explicitUpdateTarget" => () => bridge.UpdateTarget(expression),
            "retainedBindingContextRefresh" => () => { bridge.RefreshBindings(target); RequireTransfer(bridge, target, source); },
            _ => throw new ArgumentException("Unknown retained case.", nameof(name)),
        };
        return new(operation, () =>
            {
                RequireTransfer(bridge, target, source);
                if (source.Subscribers != 1) throw new InvalidOperationException("Retained transfer lost its source observation.");
                return $"value={bridge.GetText(target)};subscribers={source.Subscribers}";
            }, () => bridge.Clear(target), () => RequireNoSubscribers(source));
    }

    private static RuntimeCase ContextCase(BindingRuntime bridge)
    {
        var target = bridge.NewTarget();
        var first = new Model();
        var second = new Model { Text = ChangedText };
        var current = first;
        bridge.SetDataContext(target, current);
        _ = bridge.Attach(target, bridge.NewPathBinding());
        return new(() =>
            {
                current = ReferenceEquals(current, first) ? second : first;
                bridge.SetDataContext(target, current);
                RequireTransfer(bridge, target, current);
            }, () =>
            {
                RequireTransfer(bridge, target, current);
                if (first.Subscribers + second.Subscribers != 1) throw new InvalidOperationException("Context replacement has an incorrect producer count.");
                return $"value={bridge.GetText(target)};subscribers={first.Subscribers + second.Subscribers}";
            }, () => bridge.Clear(target), () => RequireNoSubscribers(first, second));
    }

    private static RuntimeCase UnboundCase(string name, BindingRuntime bridge)
    {
        var target = name.Contains("FrameworkElement", StringComparison.Ordinal) ? bridge.NewFrameworkElement() : bridge.NewDependencyObject();
        var current = name.Contains("Current", StringComparison.Ordinal);
        return new(() => CheckUnbound(bridge, target, current), () =>
            {
                if (bridge.ReadUnbound(target) is not null) throw new InvalidOperationException("Ordinary clear did not retain its default.");
                return "default=null;no binding";
            }, () => bridge.ClearUnbound(target), () => "no producer subscriptions");
    }

    private static string RequireNoSubscribers(params Model[] sources)
    {
        var subscribers = sources.Sum(source => source.Subscribers);
        if (subscribers != 0) throw new InvalidOperationException("Cleanup retained a producer subscription.");
        return $"subscribers={subscribers}";
    }

    private sealed class RuntimeCase(Action operation, Func<string> verify, Action cleanup, Func<string> complete) : IDisposable
    {
        private bool _disposed;
        internal Action Operation { get; } = operation;
        internal Func<string> Verify { get; } = verify;
        internal Func<string> Complete { get; } = complete;
        public void Dispose() { if (_disposed) return; _disposed = true; cleanup(); }
    }

    private sealed class ProductContext(string name, string directory) : AssemblyLoadContext(name, isCollectible: false)
    {
        internal string Directory { get; } = Path.GetFullPath(directory);
        internal static bool IsProductName(string name) => name.StartsWith("RPF.", StringComparison.Ordinal) || name.StartsWith("ReactiveUI.", StringComparison.Ordinal) || name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml" or "AngleSharp";
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (!IsProductName(assemblyName.Name!)) return null;
            var path = Path.Combine(Directory, $"{assemblyName.Name}.dll");
            if (!File.Exists(path)) throw new FileNotFoundException("An isolated product dependency is missing.", path);
            return LoadFromAssemblyPath(path);
        }
    }

    private sealed record Sample(string Name, string Phase, int Block, int Ordinal, int Operations, double NanosecondsPerOperation,
        double CpuNanosecondsPerOperation, double BytesPerOperation, int Gen0Collections, int Gen1Collections, int Gen2Collections,
        double GcPauseNanoseconds, string Checksum);
}
