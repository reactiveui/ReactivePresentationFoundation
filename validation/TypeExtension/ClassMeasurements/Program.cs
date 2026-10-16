using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows.Markup;

namespace TypeExtensionMeasurements;

public static class Measure
{
    private const int Warmup = 2048;
    private const int Iterations = 16384;
    private static object? _escape;

    public static int Control() => typeof(IXamlTypeResolver).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int Run()
    {
        var provider = new Resolver();
        var direct = new TypeExtension(type: typeof(string));
        var cached = new TypeExtension(typeName: "sample:Type");
        var reset = new TypeExtension(typeName: "sample:Type");
        _ = cached.ProvideValue(serviceProvider: provider);
        var rows = new List<object>();
        void Row(string mode, Action action)
        {
            for (var index = 0; index < Warmup; index++) action();
            var servicesBefore = provider.Services;
            var resolutionsBefore = provider.Resolutions;
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var timestamp = Stopwatch.GetTimestamp();
            for (var index = 0; index < Iterations; index++) action();
            var elapsed = Stopwatch.GetTimestamp() - timestamp;
            var bytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            rows.Add(new { mode, iterations = Iterations, bytes, bytesPerOperation = (double)bytes / Iterations,
                elapsedTicks = elapsed, serviceCalls = provider.Services - servicesBefore,
                resolverCalls = provider.Resolutions - resolutionsBefore });
        }
        Row("positive-object", () => Volatile.Write(ref _escape, new object()));
        Row("constructor-default", () => Volatile.Write(ref _escape, new TypeExtension()));
        Row("constructor-type", () => Volatile.Write(ref _escape, new TypeExtension(type: typeof(string))));
        Row("constructor-name", () => Volatile.Write(ref _escape, new TypeExtension(typeName: "sample:Type")));
        Row("cached-Type-getter", () => Volatile.Write(ref _escape, cached.Type));
        Row("direct-ProvideValue", () => Volatile.Write(ref _escape, direct.ProvideValue(serviceProvider: null)));
        Row("cached-ProvideValue", () => Volatile.Write(ref _escape, cached.ProvideValue(serviceProvider: provider)));
        Row("reset-and-resolve", () => { reset.TypeName = "sample:Type"; Volatile.Write(ref _escape, reset.ProvideValue(serviceProvider: provider)); });
        var path = Environment.GetEnvironmentVariable("RPF_TYPE_EXTENSION_COST_REPORT") ?? throw new InvalidOperationException("Explicit report path required.");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, new { framework = RuntimeInformation.FrameworkDescription, rows,
            scope = "One fixed genuine-reference typed actor. Synchronous thread allocation counters; CPU ticks diagnostic only. Class absent before is a real TypeLoad result, not an allocation baseline." }, new JsonSerializerOptions { WriteIndented = true });
        GC.KeepAlive(_escape);
        return 31;
    }

    private sealed class Resolver : IServiceProvider, IXamlTypeResolver
    {
        public int Services { get; private set; }
        public int Resolutions { get; private set; }
        public object? GetService(Type serviceType) { Services++; return serviceType == typeof(IXamlTypeResolver) ? this : null; }
        public Type Resolve(string qualifiedTypeName) { Resolutions++; return typeof(string); }
    }
}
