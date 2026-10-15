using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

public static class LogicalMutationReferenceFixture
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureTextConstruction()
    {
        const int iterations = 4096;
        for (var index = 0; index < iterations; index++) GC.KeepAlive(new Run("text construction"));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) GC.KeepAlive(new Run("text construction"));
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, timestampFrequency = Stopwatch.Frequency }));
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureTextPropertyMutation()
    {
        const int iterations = 4096;
        var child = new Run("formatting mutation");
        for (var index = 0; index < iterations; index++) { child.Foreground = Brushes.Red; child.Foreground = Brushes.Blue; }
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) { child.Foreground = Brushes.Red; child.Foreground = Brushes.Blue; }
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, timestampFrequency = Stopwatch.Frequency }));
        return ReferenceEquals(child.Foreground, Brushes.Blue) ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureVisualOwnershipMutation()
    {
        const int iterations = 4096;
        var owner = new StackPanel { DataContext = "inherited context" };
        var child = new FrameworkElement();
        for (var index = 0; index < iterations; index++) { owner.Children.Add(child); owner.Children.RemoveAt(0); }
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) { owner.Children.Add(child); owner.Children.RemoveAt(0); }
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, finalCount = owner.Children.Count, timestampFrequency = Stopwatch.Frequency }));
        return owner.Children.Count == 0 && child.DataContext is null ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureInheritedPropertyMutation()
    {
        const int iterations = 4096;
        var owner = new StackPanel();
        var child = new FrameworkElement();
        owner.Children.Add(child);
        for (var index = 0; index < iterations; index++) { owner.DataContext = "first"; owner.DataContext = "second"; }
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) { owner.DataContext = "first"; owner.DataContext = "second"; }
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var coherent = Equals(child.DataContext, "second");
        owner.Children.RemoveAt(0);
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, coherent, timestampFrequency = Stopwatch.Frequency }));
        return coherent && child.DataContext is null ? 31 : 1;
    }
}
