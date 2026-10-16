using System;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Threading;
using System.Windows.Markup;

namespace StaticAdmission;

// Authored after the product proposal, before its first build. Post-only API costs,
// not speedups over an absent API. One selected mode per fresh hosted process.
public static class AllocationProbe
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private const int PositiveSize = 4096;
    private static object? escape;

    public static int Run()
    {
        var mode = Environment.GetEnvironmentVariable("RPF_STATIC_ALLOCATION_MODE")
            ?? throw new ArgumentException("Select one allocation mode.");
        var context = AssemblyLoadContext.GetLoadContext(typeof(StaticExtension).Assembly)!;
        using var scope = context.EnterContextualReflection();
        var services = new Services();
        var getterBefore = Values.Reads;
        Func<object?> operation = mode switch
        {
            "default-construction" => static () => new StaticExtension(),
            "named-construction" => static () => new StaticExtension("probe:Values.Reference"),
            "typed-construction" => static () => new StaticExtension(nameof(Values.Reference)) { MemberType = typeof(Values) },
            "member-get" => MemberGetter(),
            "type-get" => TypeGetter(),
            "typed-reference" => TypedOperation(nameof(Values.Reference)),
            "typed-property" => TypedOperation(nameof(Values.Property)),
            "qualified-reference" => QualifiedOperation(services),
            "enum" => EnumOperation(),
            "descriptor" => DescriptorOperation(),
            "positive-array" => static () => new byte[PositiveSize],
            _ => throw new ArgumentException("Unreviewed allocation mode.", nameof(mode)),
        };
        _ = Stopwatch.GetTimestamp();
        var thread = Environment.CurrentManagedThreadId;
        var coldStart = GC.GetAllocatedBytesForCurrentThread();
        Volatile.Write(ref escape, operation());
        var coldBytes = GC.GetAllocatedBytesForCurrentThread() - coldStart;
        Execute(operation, Warmup);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var clock = Stopwatch.GetTimestamp();
        Execute(operation, Iterations);
        var ticks = Stopwatch.GetTimestamp() - clock;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var expectedCalls = 1 + Warmup + Iterations;
        var workValid = mode == "qualified-reference" ? services.Calls == expectedCalls && services.Resolves == expectedCalls
            : mode != "typed-property" || Values.Reads - getterBefore == expectedCalls;
        var valueValid = mode switch
        {
            "default-construction" => escape is StaticExtension { Member: null, MemberType: null },
            "named-construction" => escape is StaticExtension { Member: "probe:Values.Reference", MemberType: null },
            "typed-construction" => escape is StaticExtension extension && extension.MemberType == typeof(Values),
            "member-get" => escape is string member && member == nameof(Values.Reference),
            "type-get" => ReferenceEquals(escape, typeof(Values)),
            "typed-reference" or "typed-property" or "qualified-reference" => ReferenceEquals(escape, Values.Reference),
            "enum" => escape is SampleFlags.A,
            "descriptor" => escape is InstanceDescriptor { MemberInfo: System.Reflection.ConstructorInfo { IsPublic: true }, IsComplete: true },
            "positive-array" => escape is byte[] { Length: PositiveSize },
            _ => false,
        };
        var report = new
        {
            mode,
            thread,
            threadAfter = Environment.CurrentManagedThreadId,
            coldBytes,
            warmup = Warmup,
            iterations = Iterations,
            totalBytes = bytes,
            bytesPerOperation = bytes / (double)Iterations,
            ticks,
            frequency = Stopwatch.Frequency,
            services.Calls,
            services.Resolves,
            getterCalls = Values.Reads - getterBefore,
            workValid,
            valueValid,
            scope = "Fixed post-only API costs; cold first measured path plus full warmed path, same physical caller, escaped result and positive allocation. Timing diagnostic only.",
        };
        Console.WriteLine(JsonSerializer.Serialize(report));
        GC.KeepAlive(escape);
        return workValid && valueValid && thread == Environment.CurrentManagedThreadId
            && (mode != "positive-array" || bytes > 0) ? 31 : -1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Execute(Func<object?> operation, int count)
    {
        for (var index = 0; index < count; index++) Volatile.Write(ref escape, operation());
    }

    private static Func<object?> MemberGetter()
    {
        var extension = Typed(nameof(Values.Reference));
        return () => extension.Member;
    }

    private static Func<object?> TypeGetter()
    {
        var extension = Typed(nameof(Values.Reference));
        return () => extension.MemberType;
    }

    private static Func<object?> TypedOperation(string member)
    {
        var extension = Typed(member);
        return () => extension.ProvideValue(null!);
    }

    private static Func<object?> QualifiedOperation(Services services)
    {
        var extension = new StaticExtension("probe:Values.Reference");
        return () => extension.ProvideValue(services);
    }

    private static Func<object?> EnumOperation()
    {
        var extension = new StaticExtension(nameof(SampleFlags.A)) { MemberType = typeof(SampleFlags) };
        return () => extension.ProvideValue(null!);
    }

    private static Func<object?> DescriptorOperation()
    {
        var converter = TypeDescriptor.GetConverter(typeof(StaticExtension));
        if (converter.GetType().FullName != "System.Windows.Markup.StaticExtensionConverter")
            throw new InvalidOperationException("Actual attributed converter required.");
        var extension = Typed(nameof(Values.Reference));
        return () => converter.ConvertTo(null, CultureInfo.InvariantCulture, extension, typeof(InstanceDescriptor));
    }

    private static StaticExtension Typed(string member) => new(member) { MemberType = typeof(Values) };

    public static class Values
    {
        public static readonly object Reference = new object();
        public static int Reads { get; private set; }
        public static object Property { get { Reads++; return Reference; } }
    }

    public enum SampleFlags { None, A }

    private sealed class Services : IServiceProvider, IXamlTypeResolver
    {
        public int Calls { get; private set; }
        public int Resolves { get; private set; }
        public object? GetService(Type serviceType) { Calls++; return serviceType == typeof(IXamlTypeResolver) ? this : null; }
        public Type Resolve(string qualifiedTypeName) { Resolves++; return typeof(Values); }
    }
}
