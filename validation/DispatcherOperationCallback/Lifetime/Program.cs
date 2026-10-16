using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

var observations = new List<object>();
var passed = true;
foreach (var mode in new[] { "completed", "faulted", "aborted", "shutdown" })
{
    using var ready = new ManualResetEventSlim();
    using var release = new ManualResetEventSlim();
    using var settled = new ManualResetEventSlim();
    using var drop = new ManualResetEventSlim();
    using var dropped = new ManualResetEventSlim();
    using var finish = new ManualResetEventSlim();
    Ownership? published = null;
    Exception? error = null;
    var thread = new Thread(() =>
    {
        try
        {
            var state = Create(mode);
            Volatile.Write(ref published, state);
            ready.Set();
            Require(release.Wait(TimeSpan.FromSeconds(10)), "termination request");
            Settle(state, mode);
            settled.Set();
            Require(drop.Wait(TimeSpan.FromSeconds(10)), "drop request");
            DropOperation(state);
            dropped.Set();
            Require(finish.Wait(TimeSpan.FromSeconds(10)), "finish request");
            if (!state.Dispatcher.HasShutdownStarted) state.Dispatcher.InvokeShutdown();
        }
        catch (Exception failure)
        {
            Volatile.Write(ref error, failure);
            ready.Set(); settled.Set(); dropped.Set();
        }
    }) { IsBackground = true };
    thread.Start();
    var positive = false;
    var released = false;
    var operationReleased = false;
    var taskCorrect = false;
    var idleThreadAlive = false;
    try
    {
        Require(ready.Wait(TimeSpan.FromSeconds(10)), "ready");
        var state = Volatile.Read(ref published) ?? throw new InvalidOperationException("No ownership published.");
        Collect();
        positive = state.Target.IsAlive && state.Callback.IsAlive && state.Argument.IsAlive && state.OperationReference.IsAlive;
        release.Set();
        Require(settled.Wait(TimeSpan.FromSeconds(10)), "settled");
        Require(Volatile.Read(ref error) is null, "worker termination");
        taskCorrect = CheckTask(state, mode);
        Collect();
        released = !state.Target.IsAlive && !state.Callback.IsAlive && !state.Argument.IsAlive && state.OperationReference.IsAlive;
        drop.Set();
        Require(dropped.Wait(TimeSpan.FromSeconds(10)), "dropped");
        Collect();
        operationReleased = !state.OperationReference.IsAlive;
        idleThreadAlive = thread.IsAlive && state.Dispatcher.Thread.IsAlive;
        GC.KeepAlive(state.Task);
    }
    catch (Exception failure) { Volatile.Write(ref error, failure); }
    finally { release.Set(); drop.Set(); finish.Set(); }
    var joined = thread.Join(TimeSpan.FromSeconds(10));
    var failureText = Volatile.Read(ref error)?.ToString();
    var scenarioPassed = positive && released && operationReleased && taskCorrect && idleThreadAlive && joined && failureText is null;
    passed &= scenarioPassed;
    observations.Add(new { mode, passed = scenarioPassed, positivePendingOwnership = positive, targetDelegateArgumentReleased = released, operationCollectedWhileTaskHeld = operationReleased, taskCorrect, idleThreadAlive, joined, error = failureText });
}

var path = typeof(DispatcherOperationCallback).Assembly.Location;
Console.WriteLine(JsonSerializer.Serialize(new { passed, product = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), observations, scope = "Positive pending ownership, terminal delegate/argument cleanup, and retained-task operation collection on live idle physical threads. Forced managed GC only, no native/process-memory claim." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

[MethodImpl(MethodImplOptions.NoInlining)]
static Ownership Create(string mode)
{
    var dispatcher = new Dispatcher();
    var route = new FailureRoute();
    dispatcher.UnhandledException += route.Handle;
    var target = new CallbackTarget(mode == "faulted" ? route.Expected : null);
    var argument = new object();
    DispatcherOperationCallback callback = target.Invoke;
    var operation = dispatcher.BeginInvoke(method: callback, args: [argument]);
    return new Ownership(dispatcher, operation, new WeakReference(target), new WeakReference(callback), new WeakReference(argument), route);
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Settle(Ownership state, string mode)
{
    var operation = state.Operation ?? throw new InvalidOperationException("Missing operation.");
    if (mode == "shutdown") state.Dispatcher.InvokeShutdown();
    else if (mode == "aborted") { Require(operation.Abort(), "abort winner"); state.Dispatcher.Pump(); }
    else state.Dispatcher.Pump();
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void DropOperation(Ownership state) => state.Operation = null;

[MethodImpl(MethodImplOptions.NoInlining)]
static bool CheckTask(Ownership state, string mode)
{
    var task = state.Task;
    if (mode == "completed") return task.IsCompletedSuccessfully;
    if (mode != "faulted") return task.IsCanceled;
    var failure = task.Exception;
    return task.IsFaulted && failure?.InnerExceptions.Count == 1 &&
        failure.InnerException is System.Reflection.TargetInvocationException wrapper &&
        ReferenceEquals(wrapper, Volatile.Read(ref state.Route.Routed)) &&
        ReferenceEquals(wrapper.GetBaseException(), state.Route.Expected);
}

static void Collect()
{
    for (var cycle = 0; cycle < 4; ++cycle)
    {
        GC.Collect(2, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
    }
}

static void Require(bool condition, string phase)
{
    if (!condition) throw new InvalidOperationException("Lifetime control failed: " + phase);
}

sealed class Ownership(Dispatcher dispatcher, DispatcherOperation operation, WeakReference target, WeakReference callback, WeakReference argument, FailureRoute route)
{
    public FailureRoute Route { get; } = route;
    public Dispatcher Dispatcher { get; } = dispatcher;
    public DispatcherOperation? Operation { get; set; } = operation;
    public Task Task { get; } = operation.Task;
    public WeakReference OperationReference { get; } = new(operation);
    public WeakReference Target { get; } = target;
    public WeakReference Callback { get; } = callback;
    public WeakReference Argument { get; } = argument;
}

sealed class CallbackTarget(Exception? failure)
{
    public object? Invoke(object? arg) => failure is not null ? throw failure : null;
}

sealed class FailureRoute
{
    public Exception Expected { get; } = new InvalidOperationException("expected callback failure");
    public Exception? Routed;
    public void Handle(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        Volatile.Write(ref Routed, args.Exception);
        args.Handled = true;
    }
}
