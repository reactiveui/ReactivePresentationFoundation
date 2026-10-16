using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

public static class UsableInitializationMeasurements
{
    private const int Iterations = 10_000;
    private const int Warmup = 128;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int NewApi()
    {
        var slots = new object?[Iterations];
        var shared = new UsableDuringInitializationAttribute(true);
        var cases = new[] {
            Run("ConstructorTrue", i => slots[i] = new UsableDuringInitializationAttribute(true)),
            Run("ConstructorFalse", i => slots[i] = new UsableDuringInitializationAttribute(false)),
            Run("UsableGetter", _ => { if (!shared.Usable) throw new InvalidOperationException("The getter must return the actual capability."); }),
            Run("UsageReflection", i => { var usage = typeof(UsableDuringInitializationAttribute).GetCustomAttribute<AttributeUsageAttribute>(); if (usage is not { ValidOn: AttributeTargets.Class, AllowMultiple: false, Inherited: true }) throw new InvalidOperationException("Expected nonnull canonical usage."); slots[i] = usage; }),
            Run("Positive4096", i => slots[i] = new byte[4096]) };
        Report("Post-only new attribute API", typeof(UsableDuringInitializationAttribute), cases);
        GC.KeepAlive(slots);
        GC.KeepAlive(shared);
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int RetainedApi()
    {
        var slots = new object?[Iterations];
        var retained = new ConstructorArgumentAttribute("parameter");
        var cases = new[] {
            Run("RetainedConstructorArgument", i => slots[i] = new ConstructorArgumentAttribute("parameter")),
            Run("RetainedArgumentNameGetter", _ => { if (retained.ArgumentName != "parameter") throw new InvalidOperationException("Expected nonnull retained name."); }),
            Run("Positive4096", i => slots[i] = new byte[4096]) };
        Report("Same physical actor before/after retained API", typeof(ConstructorArgumentAttribute), cases);
        GC.KeepAlive(slots);
        GC.KeepAlive(retained);
        return 31;
    }

    private static object Run(string name, Action<int> operation)
    {
        for (var i = 0; i < Warmup; i++) operation(i);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var i = 0; i < Iterations; i++) operation(i);
        var elapsedTicks = Stopwatch.GetTimestamp() - started;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        return new { name, allocatedBytes = bytes, bytesPerOperation = (double)bytes / Iterations, elapsedTicks };
    }

    private static void Report(string scope, Type owner, object[] cases)
    {
        var assembly = owner.Assembly;
        Console.WriteLine("USABLE_ALLOCATIONS:" + JsonSerializer.Serialize(new { scope, claim = "Managed allocations only; no native WPF performance comparison or CPU ranking", iterations = Iterations, warmup = Warmup, runtime = Environment.Version.ToString(), owner = assembly.Location, ownerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), cases }));
    }
}
