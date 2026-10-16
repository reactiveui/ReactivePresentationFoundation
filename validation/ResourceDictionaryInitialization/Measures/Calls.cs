using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

public static class ResourceInitializationMeasures
{
    private const int Warmup = 1000;
    private const int Iterations = 10000;
    private static readonly object Payload = new();
    private static object? _sink;

    public static int Run()
    {
        var local = new ResourceDictionary { ["value"] = Payload };
        var merged = new ResourceDictionary();
        merged.MergedDictionaries.Add(local);
        var constructor = Measure(static () => _sink = new ResourceDictionary());
        var localRead = Measure(() => _sink = local["value"]);
        var mergedRead = Measure(() => _sink = merged["value"]);
        var missing = Measure(() => _sink = merged.Contains("missing") ? Payload : null);
        var write = Measure(() => local["value"] = Payload);
        var mergedReplace = Measure(() => merged.MergedDictionaries[0] = local);
        var positive = Measure(static () => _sink = new byte[256]);
        var begin = typeof(ResourceDictionary).GetMethod("BeginInit")?.CreateDelegate<Action<ResourceDictionary>>();
        var end = typeof(ResourceDictionary).GetMethod("EndInit")?.CreateDelegate<Action<ResourceDictionary>>();
        double? phase = begin is null || end is null ? null : Measure(() => { begin(local); end(local); });
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            constructor,
            localRead,
            mergedRead,
            missing,
            write,
            mergedReplace,
            phase,
            positive,
            actualPresentationFramework = typeof(ResourceDictionary).Assembly.Location,
        }));
        GC.KeepAlive(_sink);
        return positive > 0 && ReferenceEquals(local["value"], Payload) ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Measure(Action action)
    {
        for (var iteration = 0; iteration < Warmup; iteration++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            action();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Iterations;
    }
}
