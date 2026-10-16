using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Threading;
namespace PrioritySetterCosts;
public static class PublicCalls
{
    private const int Large = 4096;
    private static readonly Action Callback = OnAction;
    private static int _calls;
    public static object Cold()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(Callback);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        operation.Priority = DispatcherPriority.Background;
        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (operation.Priority != DispatcherPriority.Background) throw new InvalidOperationException("Cold setter failed.");
        dispatcher.Pump();
        return new { mode = "cold-first-use", iterations = 1, allocated, elapsed, frequency = Stopwatch.Frequency,
            ownerThread = Environment.CurrentManagedThreadId, qualification = "First setter use on fresh context/thread; JIT/pool/static initialization included." };
    }
    public static object Measure(string mode, int size)
    {
        var clock = new Clock();
        var dispatcher = new Dispatcher(clock);
        _calls = 0;
        var operations = new DispatcherOperation[size];
        var schedule = typeof(Dispatcher).GetMethod("Schedule", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (var index = 0; index < size; index++) operations[index] = mode == "delayed"
            ? (DispatcherOperation)schedule.Invoke(dispatcher, [Callback, DispatcherPriority.Normal, (long)TimeSpan.TicksPerSecond, true, CancellationToken.None])!
            : dispatcher.InvokeAsync(Callback);
        var target = operations[^1];
        var sequence = (long)Field("_sequence").GetValue(dispatcher)!;
        var key = mode == "delayed" ? Delayed(dispatcher, target) : default;
        var iterations = size == Large ? 128 : 1024;
        for (var index = 0; index < 32; index++) Change(target, index);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) Change(target, index);
        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (target.Priority != DispatcherPriority.Normal || (long)Field("_sequence").GetValue(dispatcher)! != sequence || _calls != 0 ||
            Count(dispatcher, mode) != size || (mode == "delayed" && key != Delayed(dispatcher, target)))
            throw new InvalidOperationException("Setter count/sequence/due/admission control failed.");
        clock.Advance();
        dispatcher.Pump();
        if (_calls != size || operations.Any(operation => operation.Status != DispatcherOperationStatus.Completed))
            throw new InvalidOperationException("Setter callbacks did not complete exactly once.");
        return new { mode, size, iterations, allocated, elapsed, frequency = Stopwatch.Frequency,
            ownerThread = Environment.CurrentManagedThreadId, callbacks = _calls, sequencePreserved = true, duePreserved = true,
            placement = "Original last sequence; both Normal/Background remain logical tail behind other Normal entries." };
    }
    public static object Noop(string state)
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(Callback);
        if (state == "completed") dispatcher.Pump();
        else if (state == "aborted") _ = operation.Abort();
        var requested = state == "same" ? DispatcherPriority.Normal : DispatcherPriority.Send;
        for (var index = 0; index < 32; index++) operation.Priority = requested;
        var count = Count(dispatcher, "ready");
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 1024; index++) operation.Priority = requested;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (operation.Priority != DispatcherPriority.Normal || Count(dispatcher, "ready") != count)
            throw new InvalidOperationException("Noop changed priority/membership.");
        dispatcher.Pump();
        return new { mode = "noop", state, iterations = 1024, allocated, ownerThread = Environment.CurrentManagedThreadId, unchanged = true };
    }
    public static object Invalid()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(Callback);
        var errors = 0;
        for (var index = 0; index < 32; index++)
        {
            try { operation.Priority = DispatcherPriority.Invalid; }
            catch (InvalidEnumArgumentException exception) when (exception.ParamName == "value") { errors++; }
        }
        if (errors != 32 || operation.Priority != DispatcherPriority.Normal || Count(dispatcher, "ready") != 1)
            throw new InvalidOperationException("Invalid setter changed its original queue or error identity.");
        dispatcher.Pump();
        return new { mode = "invalid", errors, parameter = "value", unchanged = true, ownerThread = Environment.CurrentManagedThreadId };
    }
    private static void Change(DispatcherOperation operation, int index) =>
        operation.Priority = (index & 1) == 0 ? DispatcherPriority.Background : DispatcherPriority.Normal;
    private static int Count(Dispatcher dispatcher, string mode) => mode == "delayed"
        ? ((PriorityQueue<DispatcherOperation, (long, long)>)Field("_delayed").GetValue(dispatcher)!).Count
        : ((PriorityQueue<DispatcherOperation, (int, long)>)Field("_queue").GetValue(dispatcher)!).Count;
    private static (long Due, long Sequence) Delayed(Dispatcher dispatcher, DispatcherOperation target)
    {
        var found = false;
        (long Due, long Sequence) key = default;
        foreach (var entry in ((PriorityQueue<DispatcherOperation, (long Due, long Sequence)>)Field("_delayed").GetValue(dispatcher)!).UnorderedItems)
        {
            if (!ReferenceEquals(entry.Element, target)) continue;
            if (found) throw new InvalidOperationException("Duplicate delayed target.");
            key = entry.Priority; found = true;
        }
        return found ? key : throw new InvalidOperationException("The delayed target is absent.");
    }
    private static FieldInfo Field(string name) => typeof(Dispatcher).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static void OnAction() => _calls++;
    private sealed class Clock : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        internal void Advance() => _ticks = TimeSpan.TicksPerSecond;
    }
}
