using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;

public static class DependencyCurrentValueCalls
{
    public static object Measure(string countText)
    {
        var count = int.Parse(countText, System.Globalization.CultureInfo.InvariantCulture);
        if (count is not (0 or 1 or 16 or 256)) throw new ArgumentOutOfRangeException(nameof(countText));
        var owner = new DependencyObject();
        object original = 10;
        object current = 20;
        var properties = new DependencyProperty[256];
        for (var index = 0; index < properties.Length; index++)
            properties[index] = DependencyProperty.RegisterAttached("Cold" + index, typeof(int), typeof(DependencyCurrentValueCalls), new PropertyMetadata(original));
        for (var index = 0; index < count; index++) owner.SetValue(properties[index], original);
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        owner.SetCurrentValue(properties[0], current);
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new
        {
            name = "process-first-current-value-" + count,
            rawLocalCount = count,
            iterations = 1,
            bytes,
            elapsedTicks = elapsed,
            frequency = Stopwatch.Frequency,
            sameThread = thread == Environment.CurrentManagedThreadId,
            effective = owner.GetValue(properties[0]),
            valuePublicationStackBytes = StackSize("ValuePublication"),
            sourceStampStackBytes = StackSize("CurrentValueSourceStamp"),
        };
    }

    private static int? StackSize(string name)
    {
        var type = typeof(DependencyObject).Assembly.GetType("System.Windows.DependencyObject+" + name);
        return type is null ? null : (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!.MakeGenericMethod(type).Invoke(null, null)!;
    }
}
