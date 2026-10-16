using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

namespace TypeExtensionDescriptorMeasurements;

public static class Measure
{
    private const int Warmup = 2048;
    private const int Iterations = 16384;
    private static object? escaped;

    public static int Run()
    {
        var owner = AssemblyLoadContext.GetLoadContext(typeof(TypeExtension).Assembly) ?? throw new InvalidOperationException("Missing assembly owner.");
        using var reflectionScope = owner.EnterContextualReflection();
        var reflectionScopeIsOwner = ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, owner);
        if (!reflectionScopeIsOwner) throw new InvalidOperationException("Actual owner contextual-reflection scope guard failed.");
        var converter = TypeDescriptor.GetConverter(typeof(TypeExtension));
        var direct = new TypeExtension(typeof(string));
        var named = new TypeExtension("sample:Type");
        var provider = new Services();
        var resolved = new TypeExtension("sample:Type");
        _ = resolved.ProvideValue(provider);
        if (!converter.CanConvertTo(typeof(InstanceDescriptor))
            || converter.ConvertTo(null, CultureInfo.InvariantCulture, named, typeof(InstanceDescriptor)) is not InstanceDescriptor first
            || first.Arguments.Cast<object?>().ToArray() is not [null])
        {
            throw new InvalidOperationException("Real descriptor capability/null-Type positive control failed before measurement.");
        }

        var rows = new List<object>();
        Add(rows, "positive-object", static () => new object());
        Add(rows, "cached-converter-discovery", static () => TypeDescriptor.GetConverter(typeof(TypeExtension)));
        Add(rows, "descriptor-direct", () => converter.ConvertTo(null, CultureInfo.InvariantCulture, direct, typeof(InstanceDescriptor)));
        Add(rows, "descriptor-named", () => converter.ConvertTo(null, CultureInfo.InvariantCulture, named, typeof(InstanceDescriptor)));
        Add(rows, "descriptor-resolved", () => converter.ConvertTo(null, CultureInfo.InvariantCulture, resolved, typeof(InstanceDescriptor)));
        Add(rows, "fallback-string", () => converter.ConvertTo(null, CultureInfo.InvariantCulture, direct, typeof(string)));
        var assembly = typeof(TypeExtension).Assembly;
        var report = new
        {
            marker = 31,
            runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            thread = Environment.CurrentManagedThreadId,
            owner = new { path = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) },
            converter = converter.GetType().AssemblyQualifiedName,
            reflectionContext = AssemblyLoadContext.CurrentContextualReflectionContext?.Name,
            reflectionScopeIsOwner,
            ownerIsDefault = ReferenceEquals(owner, AssemblyLoadContext.Default),
            warmup = Warmup,
            iterations = Iterations,
            provider.GetServiceCalls,
            provider.ResolveCalls,
            descriptorInvoked = false,
            rows,
            limits = "Synchronous per-thread managed allocations; diagnostic CPU only. BCL TypeDescriptor owns its discovery cache. No native/performance ranking claim.",
        };
        var path = Environment.GetEnvironmentVariable("RPF_TYPE_EXTENSION_DESCRIPTOR_COST_REPORT")
            ?? throw new InvalidOperationException("Set new descriptor cost report path.");
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, report, new JsonSerializerOptions { WriteIndented = true });
        GC.KeepAlive(escaped);
        return 31;
    }

    private static void Add(List<object> rows, string mode, Func<object?> operation)
    {
        for (var index = 0; index < Warmup; index++) escaped = operation();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var ticks = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) escaped = operation();
        var elapsed = Stopwatch.GetTimestamp() - ticks;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        rows.Add(new { mode, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations, elapsedTicks = elapsed });
    }

    private sealed class Services : IServiceProvider, IXamlTypeResolver
    {
        public int GetServiceCalls { get; private set; }
        public int ResolveCalls { get; private set; }
        public object? GetService(Type serviceType)
        {
            GetServiceCalls++;
            return serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        public Type Resolve(string qualifiedTypeName)
        {
            ResolveCalls++;
            return typeof(string);
        }
    }
}
