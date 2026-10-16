using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

var observations = new List<object>();
foreach (var scenario in new[] { "success", "fault", "abort", "late", "completed-throws", "aborted-throws" })
{
    using var prepared = new ManualResetEventSlim();
    using var remove = new ManualResetEventSlim();
    using var removed = new ManualResetEventSlim();
    using var release = new ManualResetEventSlim();
    using var released = new ManualResetEventSlim();
    using var stop = new ManualResetEventSlim();
    Ownership? state = null;
    Exception? error = null;
    var worker = new Thread(() =>
    {
        try
        {
            state = Create(scenario);
            prepared.Set();
            Require(remove);
            RemoveSubscribers(state);
            removed.Set();
            Require(release);
            state.RetainedOperation = null;
            released.Set();
            Require(stop);
            GC.KeepAlive(state.Dispatcher);
            GC.KeepAlive(state.Task);
        }
        catch (Exception exception)
        {
            Volatile.Write(ref error, exception);
            prepared.Set();
            removed.Set();
            released.Set();
        }
    }) { IsBackground = true };
    worker.Start();
    Require(prepared);
    if (Volatile.Read(ref error) is not null || state is null) throw new InvalidOperationException("Lifetime setup failed.", error);
    Collect();
    var positiveSubscriber = state.Subscriber.IsAlive;
    var positiveOperation = state.Operation.IsAlive;
    remove.Set();
    Require(removed);
    Collect();
    var subscriberCollected = !state.Subscriber.IsAlive;
    release.Set();
    Require(released);
    Collect();
    var operationCollected = !state.Operation.IsAlive;
    var idleThreadAlive = worker.IsAlive;
    var taskStillHeld = state.Task.IsCompleted;
    stop.Set();
    var joined = worker.Join(TimeSpan.FromSeconds(5));
    var finalError = Volatile.Read(ref error);
    var passed = positiveSubscriber && positiveOperation && subscriberCollected && operationCollected && idleThreadAlive && taskStillHeld && joined && finalError is null;
    observations.Add(new { scenario, passed, positiveSubscriber, positiveOperation, subscriberCollected, operationCollected, idleThreadAlive, taskStillHeld, joined, error = finalError?.ToString(), state.NotificationCalls });
    if (!passed) throw new InvalidOperationException("Lifetime control failed: " + JsonSerializer.Serialize(observations));
    GC.KeepAlive(state.Task);
    GC.KeepAlive(state.Dispatcher);
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    product = typeof(DispatcherOperation).Assembly.Location,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(DispatcherOperation).Assembly.Location))),
    observations,
    scope = "Persistent subscription ownership, removal, and retained-Task collection on live idle physical threads; forced managed collection, not total process/native memory.",
}, new JsonSerializerOptions { WriteIndented = true }));

[MethodImpl(MethodImplOptions.NoInlining)]
static Ownership Create(string scenario)
{
    var dispatcher = new Dispatcher();
    dispatcher.UnhandledException += static (_, args) => args.Handled = true;
    var operation = scenario == "fault"
        ? dispatcher.InvokeAsync(static () => throw new InvalidOperationException("task callback fault"))
        : dispatcher.InvokeAsync(static () => { });
    var subscriber = new Subscriber(scenario.EndsWith("throws", StringComparison.Ordinal));
    if (scenario == "late") dispatcher.Pump();
    operation.Completed += subscriber.Handle;
    operation.Aborted += subscriber.Handle;
    if (scenario is "abort" or "aborted-throws")
    {
        try { _ = operation.Abort(); }
        catch (InvalidOperationException) when (scenario == "aborted-throws") { }
    }

    dispatcher.Pump();
    _ = operation.Task.Exception;
    var expectedCalls = scenario == "late" ? 0 : 1;
    if (subscriber.Calls != expectedCalls) throw new InvalidOperationException("Notification ownership control did not execute.");
    return new Ownership
    {
        Dispatcher = dispatcher,
        RetainedOperation = operation,
        Operation = new WeakReference(operation),
        Subscriber = new WeakReference(subscriber),
        Task = operation.Task,
        NotificationCalls = subscriber.Calls,
    };
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void RemoveSubscribers(Ownership state)
{
    var subscriber = (Subscriber?)state.Subscriber.Target ?? throw new InvalidOperationException("The positive subscriber vanished.");
    state.RetainedOperation!.Completed -= subscriber.Handle;
    state.RetainedOperation.Aborted -= subscriber.Handle;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Collect()
{
    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    GC.WaitForPendingFinalizers();
    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
}

static void Require(ManualResetEventSlim signal)
{
    if (!signal.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Lifetime worker phase timed out.");
}

internal sealed class Ownership
{
    internal required Dispatcher Dispatcher { get; init; }
    internal required WeakReference Subscriber { get; init; }
    internal required WeakReference Operation { get; init; }
    internal required Task Task { get; init; }
    internal DispatcherOperation? RetainedOperation { get; set; }
    internal int NotificationCalls { get; init; }
}

internal sealed class Subscriber(bool throws)
{
    internal int Calls { get; private set; }

    internal void Handle(object? sender, EventArgs args)
    {
        Calls++;
        if (throws) throw new InvalidOperationException("subscriber failure");
    }
}
