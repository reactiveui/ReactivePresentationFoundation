using System.Collections;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

public static class CollectionObserver
{
    private const int Iterations = 4096;

    public static int ObserveReentry()
    {
        var panel = new StackPanel();
        var child = new Border();
        child.Initialized += (_, _) => panel.Children.Add(new Border());
        var result = ((IList)panel.Children).Add(child);
        var count = panel.Children.Count;
        var firstIsChild = ReferenceEquals(panel.Children[0], child);
        Console.WriteLine(JsonSerializer.Serialize(new { result, count, firstIsChild }));
        panel.Children.Clear();
        return result;
    }

    public static int Measure()
    {
        var panel = new StackPanel();
        var child = new Border();
        var generic = (ICollection<UIElement>)panel.Children;
        var untyped = (IList)panel.Children;
        for (var index = 0; index < Iterations; index++)
        {
            generic.Add(child);
            panel.Children.RemoveAt(0);
            untyped.Add(child);
            panel.Children.RemoveAt(0);
        }

        var genericResult = Observe(generic, untyped, child, panel.Children, useUntyped: false);
        var untypedResult = Observe(generic, untyped, child, panel.Children, useUntyped: true);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            iterations = Iterations, generic = genericResult, untyped = untypedResult,
            timestampFrequency = Stopwatch.Frequency, finalCount = panel.Children.Count,
            limits = "Actual warmed Add/RemoveAt membership and callback/layout machinery; new child, arrays and cold initialization excluded. No speedup, native host, WPF runtime or cross-platform parity claim.",
        }));
        return panel.Children.Count == 0 ? 31 : 1;
    }

    private static Measurement Observe(ICollection<UIElement> generic, IList untyped, UIElement child, UIElementCollection collection, bool useUntyped)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        var checksum = 0;
        for (var index = 0; index < Iterations; index++)
        {
            if (useUntyped) checksum += untyped.Add(child);
            else generic.Add(child);
            collection.RemoveAt(0);
        }

        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        return new(allocated, elapsed, checksum);
    }

    private readonly record struct Measurement(long AllocatedBytes, long ElapsedTicks, int Checksum);
}
