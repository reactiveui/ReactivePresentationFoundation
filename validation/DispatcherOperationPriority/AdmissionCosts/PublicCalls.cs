using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
namespace PriorityAdmissionCosts;
public static class PublicCalls
{
    private const int Samples = 4096;
    private const int Value = 17;
    private static readonly Action ActionCallback = OnAction;
    private static readonly Func<int> FunctionCallback = OnFunction;
    private static int _calls;
    public static object Measure(string mode)
    {
        if (mode == "positive")
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            var array = PositiveArray();
            var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            GC.KeepAlive(array);
            if (bytes < Samples) throw new InvalidOperationException("Allocation positive control failed.");
            return new { mode, iterations = 1, allocated = bytes, ownerThread = Environment.CurrentManagedThreadId, positive = true };
        }
        var dispatcher = new Dispatcher();
        if (mode == "getter") return Getter(dispatcher);
        var operations = new DispatcherOperation[Samples];
        for (var index = 0; index < Samples; index++) operations[index] = Create(dispatcher, mode);
        dispatcher.Pump();
        _calls = 0;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < Samples; index++) operations[index] = Create(dispatcher, mode);
        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        dispatcher.Pump();
        var last = operations[^1];
        var gate = typeof(DispatcherOperation).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(last);
        if (_calls != Samples || operations.Any(operation => operation.Status != DispatcherOperationStatus.Completed) || gate is not null)
            throw new InvalidOperationException("Admission callbacks/default cancellation gate differ.");
        var genericIdentity = mode != "generic" || ReferenceEquals(((DispatcherOperation<int>)last).Task, last.Task);
        if (!genericIdentity) throw new InvalidOperationException("Typed/base Task identity differs.");
        return new { mode, iterations = Samples, allocated, elapsed, frequency = Stopwatch.Frequency, callbacks = _calls,
            ownerThread = Environment.CurrentManagedThreadId, defaultTokenGateNull = gate is null, genericIdentity };
    }
    private static DispatcherOperation Create(Dispatcher dispatcher, string mode) => mode switch
    {
        "action" => dispatcher.InvokeAsync(ActionCallback),
        "action-none" => dispatcher.InvokeAsync(ActionCallback, DispatcherPriority.Normal, CancellationToken.None),
        "generic" => dispatcher.InvokeAsync(FunctionCallback),
        "legacy" => dispatcher.BeginInvoke((Delegate)FunctionCallback, Array.Empty<object>()),
        _ => throw new ArgumentException("Unknown admission mode.", nameof(mode)),
    };
    private static object Getter(Dispatcher dispatcher)
    {
        var operation = dispatcher.InvokeAsync(FunctionCallback);
        dispatcher.Pump();
        DispatcherOperation baseOperation = operation;
        var result = baseOperation.Result;
        var coldStart = GC.GetAllocatedBytesForCurrentThread();
        var coldStable = ReferenceEquals(result, baseOperation.Result) && ReferenceEquals(operation.Task, baseOperation.Task) && operation.Result == Value &&
            baseOperation.Priority == DispatcherPriority.Normal && baseOperation.Status == DispatcherOperationStatus.Completed;
        var coldAllocated = GC.GetAllocatedBytesForCurrentThread() - coldStart;
        if (!coldStable) throw new InvalidOperationException("Cold getter identity differs.");
        for (var index = 0; index < Samples; index++)
            if (!ReferenceEquals(result, baseOperation.Result) || !ReferenceEquals(operation.Task, baseOperation.Task) || operation.Result != Value ||
                baseOperation.Priority != DispatcherPriority.Normal || baseOperation.Status != DispatcherOperationStatus.Completed)
                throw new InvalidOperationException("Getter warmup identity differs.");
        var start = GC.GetAllocatedBytesForCurrentThread();
        var stable = true;
        for (var index = 0; index < Samples; index++)
            stable &= ReferenceEquals(result, baseOperation.Result) && ReferenceEquals(operation.Task, baseOperation.Task) && operation.Result == Value &&
                baseOperation.Priority == DispatcherPriority.Normal && baseOperation.Status == DispatcherOperationStatus.Completed;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        if (!stable) throw new InvalidOperationException("Existing getter/result/task identity differs.");
        return new { mode = "getter", iterations = Samples, allocated, stable, coldAllocated, coldStable, ownerThread = Environment.CurrentManagedThreadId };
    }
    private static void OnAction() => _calls++;
    private static int OnFunction() { _calls++; return Value; }
    [MethodImpl(MethodImplOptions.NoInlining)] private static byte[] PositiveArray() => new byte[Samples];
}
