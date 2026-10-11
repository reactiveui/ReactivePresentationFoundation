using System.Windows.Threading;
using System.Diagnostics;
using System.Text.Json;

namespace GenuineOperations;

public static class CanonicalOperations
{
    public static string Measure(object owner, Action pump)
    {
        var dispatcher = (Dispatcher)owner;
        Func<int> callback = static () => 42;
        const int iterations = 200000;
        for (var i = 0; i < 20000; i++)
        {
            _ = dispatcher.InvokeAsync(callback);
            pump();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var i = 0; i < iterations; i++)
        {
            _ = dispatcher.InvokeAsync(callback);
            pump();
        }

        var elapsed = Stopwatch.GetTimestamp() - started;
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        return JsonSerializer.Serialize(new { scenario = "cached-int-function-queue-and-pump", iterations, allocated, bytesPerOperation = (double)allocated / iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency });
    }

    public static object Queue(object owner)
    {
        var dispatcher = (Dispatcher)owner;
        DispatcherOperation<int> operation = dispatcher.InvokeAsync(static () => 42);
        DispatcherOperation untyped = operation;
        if (!ReferenceEquals(operation.Task, untyped.Task) || !ReferenceEquals(operation.Dispatcher, dispatcher))
        {
            throw new InvalidOperationException("The operation does not expose one task and its actual owner.");
        }

        return operation;
    }

    public static int Check(object value)
    {
        var operation = (DispatcherOperation<int>)value;
        return operation.Result == 42 && operation.Task.Result == 42 && operation.GetAwaiter().GetResult() == 42 && operation.Status == DispatcherOperationStatus.Completed ? 31 : 0;
    }
}
