using System.Diagnostics.CodeAnalysis;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using ReactiveUI.Primitives.Concurrency;
using RPF.Threading;

namespace RPF.Validation.DispatcherHooks;

[SuppressMessage("Maintainability", "CA1508", Justification = "The analyzer cannot observe mutation of captured counters through dispatcher callbacks; these assertions verify those callbacks.")]
public sealed class HooksTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private static void Owner(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.Start(); Check(thread.Join(Bound), "Owner thread timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    [Test]
    public void CanonicalCallerAndLazyIdentity()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var product = typeof(Dispatcher).Assembly;
        var expectedHash = Environment.GetEnvironmentVariable("HOOKS_ACTOR_SHA256");
        var productHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(product.Location))).ToLowerInvariant();
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { product = product.Location, productHash, expectedHash, identity = product.GetName().Name }));
        var expectedPath = Environment.GetEnvironmentVariable("HOOKS_EXPECTED_PRODUCT_PATH");
        var receiptPath = Environment.GetEnvironmentVariable("HOOKS_EXECUTION_RECEIPT");
        Check(product.GetName().Name == "RPF.WindowsBase" && product.Location == expectedPath && receiptPath is not null, "Focused tests load the launcher-pinned actual product path and name.");
        using var receipt = System.Text.Json.JsonDocument.Parse(File.ReadAllText(receiptPath!));
        Check(expectedHash is not null && receipt.RootElement.GetProperty("files").GetProperty(product.Location).GetString() == expectedHash, "Independent prelaunch receipt pins the original copied product bytes.");
        var coverage = Environment.GetEnvironmentVariable("HOOKS_COVERAGE_RUN") == "1";
        Check(receipt.RootElement.GetProperty("coverage").GetBoolean() == coverage && (coverage || productHash == expectedHash), "Only a recorded collector launch permits temporary instrumented bytes; launcher verifies full restoration.");
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { product = product.Location, productHash }));
        var hooks = dispatcher.Hooks;
        Parallel.For(0, 128, _ => Check(ReferenceEquals(hooks, dispatcher.Hooks), "Hooks must be stable across threads."));
        Check(HooksCaller.Exercise(dispatcher) == "Pending,Pending,Executing,Callback,Completed,Pending,Aborted,Inactive", "Canonical public caller trace.");
        var other = new Dispatcher(); Check(!ReferenceEquals(hooks, other.Hooks), "Hooks are per-dispatcher.");
        var args = new DispatcherHookEventArgs(dispatcher.BeginInvoke(() => { }));
        Check(ReferenceEquals(args.Dispatcher, dispatcher), "Event args owner.");
        dispatcher.Pump();
    }

    [Test]
    public void PostingFamiliesAndStatusOrder()
    {
        Owner(() =>
        {
            var d = Dispatcher.CurrentDispatcher;
            var entries = new List<(string Kind, DispatcherOperation Op)>();
            d.Hooks.OperationPosted += (sender, e) => { Check(ReferenceEquals(sender, d.Hooks), "Posted sender."); entries.Add(("P", e.Operation)); };
            d.Hooks.OperationStarted += (_, e) => { Check(e.Operation.Status == DispatcherOperationStatus.Executing, "Started status."); entries.Add(("S", e.Operation)); };
            d.Hooks.OperationCompleted += (_, e) => { Check(e.Operation.Status == DispatcherOperationStatus.Completed && e.Operation.Task.IsCompleted, "Completed task/status."); entries.Add(("C", e.Operation)); };
            Action action = () => { };
            var ops = new List<DispatcherOperation> { d.BeginInvoke(action), d.BeginInvoke(action, DispatcherPriority.Input), d.BeginInvoke((Delegate)action), d.BeginInvoke(DispatcherPriority.Background, action), d.InvokeAsync(action), d.InvokeAsync(action, CancellationToken.None), d.InvokeAsync(action, DispatcherPriority.Render), d.InvokeAsync(action, DispatcherPriority.Normal, CancellationToken.None), d.InvokeAsync(() => 1), d.InvokeAsync(() => 2, DispatcherPriority.Loaded), d.InvokeAsync(() => 3, DispatcherPriority.Normal, CancellationToken.None) };
            d.Pump();
            d.Invoke(action, DispatcherPriority.Normal);
            Check(d.Invoke(() => 4, DispatcherPriority.Normal) == 4, "Generic Invoke result.");
            _ = d.Invoke((Delegate)(Func<int>)(() => 5), DispatcherPriority.Normal);
            var queuedCount = entries.Count(e => e.Kind == "P");
            d.Invoke(action); Check(d.Invoke(() => 6) == 6, "Inline generic result.");
            _ = d.Invoke((Delegate)(Func<int>)(() => 7));
            Check(entries.Count(e => e.Kind == "P") == queuedCount, "Inline send has no queued hooks.");
            foreach (var op in entries.Where(e => e.Kind == "P").Select(e => e.Op).Distinct())
                Check(string.Join("", entries.Where(e => ReferenceEquals(e.Op, op)).Select(e => e.Kind)) == "PSC", "Exactly posted-started-completed for every family.");
            Check(queuedCount == ops.Count + 3, "All queued families observed.");
            var context = new DispatcherSynchronizationContext(d);
            context.Post(_ => { }, null); d.Pump();
            context.Send(_ => { }, null);
            Check(entries.Count(e => e.Kind == "P") == queuedCount + 1, "SynchronizationContext post participates; inline send does not.");
        });
    }

    [Test]
    public void PriorityReadyDelayedAndNoOps()
    {
        var clock = new Clock(); var d = new Dispatcher(clock); var changes = new List<DispatcherOperation>(); var order = new List<int>();
        d.Hooks.OperationPriorityChanged += (_, e) => { Check(e.Operation.Status == DispatcherOperationStatus.Pending, "Priority status."); changes.Add(e.Operation); };
        var first = d.BeginInvoke(() => order.Add(1), DispatcherPriority.Background);
        var second = d.BeginInvoke(() => order.Add(2), DispatcherPriority.Normal);
        first.Priority = DispatcherPriority.Send; first.Priority = DispatcherPriority.Send;
        Check(changes.Count == 1, "Same priority is silent.");
        d.Pump(); Check(order.SequenceEqual(new[] { 1, 2 }), "Successful ready rekey changes ordering.");
        first.Priority = DispatcherPriority.Background; Check(changes.Count == 1, "Completed priority change is silent.");
        DispatcherOperation? delayed = null;
        d.Hooks.OperationPosted += (_, e) => delayed = e.Operation;
        new DispatcherSequencer(d, DispatcherPriority.Background).Schedule(new Work(() => order.Add(3)), Stopwatch.Frequency);
        Check(delayed is not null, "Delayed posted immediately.");
        delayed!.Priority = DispatcherPriority.Send; Check(changes.Count == 2, "Successful delayed rekey observed.");
        d.Pump(); Check(order.Count == 2, "Delayed deadline preserved."); clock.Ticks = TimeSpan.TicksPerSecond; d.Pump(); Check(order.Count == 3, "Delayed promoted once.");
        var aborted = d.BeginInvoke(() => { }); aborted.Abort(); aborted.Priority = DispatcherPriority.Send; Check(changes.Count == 2, "Aborted change silent.");
        var pending = d.BeginInvoke(() => { }); d.InvokeShutdown(); pending.Priority = DispatcherPriority.Send; Check(changes.Count == 2, "Shutdown change silent.");
    }

    [Test]
    public void FaultsAndTerminalEventErrors()
    {
        foreach (var startedFault in new[] { false, true })
        {
            var d = new Dispatcher(); var calls = 0; var terminal = 0; var marker = new Marker();
            if (startedFault) d.Hooks.OperationStarted += (_, _) => throw marker;
            d.Hooks.OperationCompleted += (_, _) => terminal++;
            var op = d.InvokeAsync((Action)(() => { calls++; throw marker; }));
            d.Pump(); Check(op.Status == DispatcherOperationStatus.Completed && op.Task.IsFaulted, "Fault remains completed task.");
            Check(ReferenceEquals(Throws<Marker>(() => op.Task.GetAwaiter().GetResult()), marker), "Original failure preserved.");
            Check(calls == (startedFault ? 0 : 1) && terminal == 1, "Started failure skips body; completion always raised.");
        }
        var legacy = new Dispatcher(); var handled = 0; var completed = 0;
        legacy.UnhandledException += (_, e) => { handled++; e.Handled = true; };
        legacy.Hooks.OperationCompleted += (_, _) => completed++;
        var bad = legacy.BeginInvoke(() => throw new Marker()); legacy.Pump();
        Check(bad.Task.IsFaulted && handled == 1 && completed == 1, "Legacy callback fault routed after completed.");
        var d2 = new Dispatcher(); var hookError = new Marker(); var eventError = new OtherMarker(); var hookCalls = 0;
        d2.UnhandledException += (_, e) => { Check(ReferenceEquals(e.Exception, eventError), "Earlier operation event error wins."); e.Handled = true; };
        d2.Hooks.OperationCompleted += (_, _) => { hookCalls++; throw hookError; };
        var op2 = d2.BeginInvoke(() => { }); op2.Completed += (_, _) => throw eventError; d2.Pump();
        Check(hookCalls == 1 && op2.Task.IsCompletedSuccessfully, "Completion hook attempted after operation event error.");
        var d3 = new Dispatcher(); var op3 = d3.InvokeAsync(() => { }); d3.Hooks.OperationCompleted += (_, _) => throw hookError;
        Check(ReferenceEquals(Throws<Marker>(d3.Pump), hookError) && op3.Task.IsCompletedSuccessfully, "Completed hook error follows owner route.");
        var d4 = new Dispatcher(); var abortHooks = 0; d4.Hooks.OperationAborted += (_, _) => { abortHooks++; throw hookError; };
        var op4 = d4.BeginInvoke(() => { }); op4.Aborted += (_, _) => throw eventError;
        Check(ReferenceEquals(Throws<OtherMarker>(() => op4.Abort()), eventError) && abortHooks == 1 && op4.Task.IsCanceled, "Aborted hook attempted despite earlier error.");
    }

    [Test]
    public void AbortAndCancellationStaging()
    {
        var d = new Dispatcher(); var trace = new List<string>();
        d.Hooks.OperationPosted += (_, e) => trace.Add("P:" + e.Operation.Status);
        d.Hooks.OperationAborted += (_, e) => { Check(e.Operation.Task.IsCanceled, "Canceled task precedes hook."); trace.Add("A:" + e.Operation.Status); };
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        var precanceled = d.InvokeAsync(() => throw new Marker(), DispatcherPriority.Normal, canceled.Token);
        Check(trace.SequenceEqual(new[] { "P:Aborted", "A:Aborted" }) && !precanceled.Abort(), "Pre-canceled publication precedes aborted hook exactly once.");
        using var token = new CancellationTokenSource(); var generic = d.InvokeAsync(() => 4, DispatcherPriority.Normal, token.Token); token.Cancel();
        var explicitAbort = d.BeginInvoke(() => { }); Check(explicitAbort.Abort() && !explicitAbort.Abort(), "Explicit abort only once.");
        d.Pump(); Check(trace.Count(x => x.StartsWith("A:", StringComparison.Ordinal)) == 3 && generic.Task.IsCanceled, "No duplicate canceled hooks during dequeue.");
        var reentrant = new Dispatcher(); var posted = 0; var aborted = 0;
        reentrant.Hooks.OperationPosted += (_, e) => { posted++; Check(e.Operation.Abort(), "Posted handler can abort."); };
        reentrant.Hooks.OperationAborted += (_, _) => { Check(posted == 1, "Aborted after posted."); aborted++; };
        reentrant.BeginInvoke(() => throw new Marker()); reentrant.Pump(); Check(aborted == 1, "Reentrant abort single notification.");
        var errors = new Dispatcher(); var observed = 0; var error = new Marker();
        errors.Hooks.OperationPosted += (_, _) => throw error; errors.Hooks.OperationAborted += (_, _) => observed++;
        Check(ReferenceEquals(Throws<Marker>(() => errors.InvokeAsync(() => { }, DispatcherPriority.Normal, canceled.Token)), error) && observed == 1, "Staged cancellation hook survives posted failure.");
        errors.Pump();
    }

    [Test]
    public void HookSubscriptionSnapshotAndMutatorErrors()
    {
        var d = new Dispatcher(); var log = new List<string>();
        DispatcherHookEventHandler? first = null; DispatcherHookEventHandler second = (_, _) => log.Add("second"); DispatcherHookEventHandler late = (_, _) => log.Add("late");
        first = (_, _) => { log.Add("first"); d.Hooks.OperationPosted -= first; d.Hooks.OperationPosted -= second; d.Hooks.OperationPosted += late; };
        d.Hooks.OperationPosted += first; d.Hooks.OperationPosted += second;
        d.BeginInvoke(() => { }); d.BeginInvoke(() => { });
        Check(log.SequenceEqual(new[] { "first", "second", "late" }), "Mutation affects later invocation only.");
        d.Hooks.OperationPosted -= late;
        var marker = new Marker(); var after = 0;
        DispatcherHookEventHandler throwing = (_, _) => throw marker; DispatcherHookEventHandler tail = (_, _) => after++;
        d.Hooks.OperationPosted += throwing; d.Hooks.OperationPosted += tail;
        Check(ReferenceEquals(Throws<Marker>(() => d.BeginInvoke(() => { })), marker) && after == 0, "Posted multicast stops and propagates.");
        d.Hooks.OperationPosted -= throwing; d.Hooks.OperationPosted -= tail;
        var op = d.BeginInvoke(() => { }); d.Hooks.OperationPriorityChanged += throwing;
        Check(ReferenceEquals(Throws<Marker>(() => op.Priority = DispatcherPriority.Send), marker) && op.Priority == DispatcherPriority.Send, "Priority mutation commits before handler error.");
        d.Hooks.OperationPriorityChanged -= throwing;
        d.Hooks.OperationAborted += throwing; Check(ReferenceEquals(Throws<Marker>(() => op.Abort()), marker) && op.Status == DispatcherOperationStatus.Aborted, "Abort commits before hook error.");
        d.Hooks.OperationAborted -= throwing; d.Pump();
        var inactive = 0; EventHandler handler = (_, _) => inactive++;
        d.Hooks.DispatcherInactive += handler; d.BeginInvoke(() => { }); d.Pump(); d.Hooks.DispatcherInactive -= handler;
        Check(inactive == 1, "Inactive add/remove.");
    }

    [Test]
    public void ForeignThreadsAndQueueGateReentry()
    {
        var d = new Dispatcher(); var hooks = d.Hooks; var owner = Environment.CurrentManagedThreadId; var postedThread = 0; var abortedThread = 0; var priorityThread = 0; var startedThread = 0;
        hooks.OperationPosted += (_, _) => { postedThread = Environment.CurrentManagedThreadId; var query = Task.Run(() => d.HasShutdownStarted); Check(query.Wait(Bound), "Posted runs outside queue gate."); };
        hooks.OperationPriorityChanged += (_, _) => { priorityThread = Environment.CurrentManagedThreadId; var query = Task.Run(() => d.HasShutdownStarted); Check(query.Wait(Bound), "Priority runs outside queue gate."); };
        hooks.OperationAborted += (_, _) => { abortedThread = Environment.CurrentManagedThreadId; var query = Task.Run(() => d.HasShutdownStarted); Check(query.Wait(Bound), "Aborted runs outside queue gate."); };
        hooks.OperationStarted += (_, _) => startedThread = Environment.CurrentManagedThreadId;
        DispatcherOperation? pending = null;
        var worker = new Thread(() => { pending = d.BeginInvoke(() => { }); pending.Priority = DispatcherPriority.Send; pending.Abort(); });
        worker.Start(); Check(worker.Join(Bound), "Foreign mutators finish without owner pump.");
        Check(postedThread != owner && postedThread == abortedThread && postedThread == priorityThread, "Mutator hooks run on initiating thread.");
        d.BeginInvoke(() => { }); d.Pump(); Check(startedThread == owner, "Started hook owner thread.");
        var nested = new Dispatcher(); var nestedCalls = 0; var guard = false;
        nested.Hooks.OperationPosted += (_, _) => { if (!guard) { guard = true; nested.BeginInvoke(() => nestedCalls++); nested.Pump(); } };
        nested.BeginInvoke(() => nestedCalls++); nested.Pump(); Check(nestedCalls == 2, "Posted handler may post and pump without deadlock.");
    }

    [Test]
    public void CancellationExecutionAndPriorityRaces()
    {
        for (var i = 0; i < 120; i++)
        {
            var d = new Dispatcher(); var aborted = 0; var completed = 0; var started = 0; var ran = 0;
            d.Hooks.OperationAborted += (_, _) => Interlocked.Increment(ref aborted);
            d.Hooks.OperationCompleted += (_, _) => Interlocked.Increment(ref completed);
            d.Hooks.OperationStarted += (_, _) => Interlocked.Increment(ref started);
            using var cts = new CancellationTokenSource(); var op = d.InvokeAsync(() => Interlocked.Increment(ref ran), DispatcherPriority.Normal, cts.Token);
            using var go = new ManualResetEventSlim();
            var worker = new Thread(() => { go.Wait(); op.Priority = DispatcherPriority.Send; cts.Cancel(); op.Abort(); });
            worker.Start(); go.Set(); d.Pump(); Check(worker.Join(Bound), "Race worker exits."); d.Pump();
            Check(aborted + completed == 1 && completed == started && ran == started, "Race gives exactly one consistent terminal hook.");
        }
        var executing = new Dispatcher(); using var entered = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
        var active = executing.InvokeAsync(() => { entered.Set(); Check(release.Wait(Bound), "Active callback released."); });
        var aborter = new Thread(() => { Check(entered.Wait(Bound), "Execution begins."); Check(!active.Abort(), "Cannot abort running callback."); active.Priority = DispatcherPriority.Send; release.Set(); });
        aborter.Start(); executing.Pump(); Check(aborter.Join(Bound) && active.Task.IsCompletedSuccessfully, "Execution wins race.");
    }

    [Test]
    public void TimerPostedReentryDelayedAndShutdown()
    {
        var clock = new Clock(); var d = new Dispatcher(clock); var timer = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromTicks(10) }; var ticks = 0; var posted = 0; var aborted = 0;
        timer.Tick += (_, _) => ticks++; timer.Start();
        d.Hooks.OperationPosted += (_, _) => { posted++; timer.Stop(); };
        d.Hooks.OperationAborted += (_, _) => aborted++;
        clock.Ticks = 10; d.Pump(); Check(posted == 1 && aborted == 1 && ticks == 0 && !timer.IsEnabled, "Posted hook stopping timer sees and aborts pending tick.");
        var d2 = new Dispatcher(clock); var t2 = new DispatcherTimer(DispatcherPriority.Normal, d2) { Interval = TimeSpan.FromTicks(10) }; var p2 = 0;
        t2.Tick += (_, _) => { ticks++; t2.Stop(); }; d2.Hooks.OperationPosted += (_, _) => p2++; t2.Start(); clock.Ticks = 20; d2.Pump(); Check(p2 == 1 && ticks == 1, "Timer normal lifecycle posted once.");
        var shutdown = new Dispatcher(clock); var allAborted = 0; var t3 = new DispatcherTimer(DispatcherPriority.Inactive, shutdown); t3.Start();
        shutdown.Hooks.OperationAborted += (_, _) => allAborted++;
        shutdown.BeginInvoke(() => { }); new DispatcherSequencer(shutdown).Schedule(new Work(() => { }), 2 * Stopwatch.Frequency);
        shutdown.Pump(); shutdown.BeginInvoke(() => { }); shutdown.InvokeShutdown();
        Check(allAborted == 3 && !t3.IsEnabled && shutdown.HasShutdownFinished, "Shutdown aborts delayed, pending timer and ready operations.");
        var d3 = new Dispatcher(); d3.InvokeShutdown(); Throws<InvalidOperationException>(() => d3.BeginInvoke(() => { })); Throws<InvalidOperationException>(() => d3.BeginInvoke((Delegate)(Action)(() => { }))); Throws<InvalidOperationException>(() => d3.BeginInvoke(DispatcherPriority.Normal, (Action)(() => { }))); Throws<InvalidOperationException>(() => d3.InvokeAsync(() => 1));
        Throws<TaskCanceledException>(() => d3.Invoke(() => { }, DispatcherPriority.Normal));
    }

    [Test]
    public void IdleTransitionsReentryWaitFramesRun()
    {
        var d = new Dispatcher(); var idle = 0; var callback = 0;
        d.Hooks.DispatcherInactive += (sender, e) => { Check(ReferenceEquals(sender, d.Hooks) && ReferenceEquals(e, EventArgs.Empty), "Inactive args."); idle++; if (idle == 1) d.BeginInvoke(() => callback++); };
        d.Pump(); Check(idle == 2 && callback == 1, "Pump drains work posted by idle callback and enters next idle transition.");
        d.Pump(); Check(idle == 2, "Repeated idle pump is silent.");
        var inactive = d.BeginInvoke(() => callback++, DispatcherPriority.Inactive); d.Pump(); Check(idle == 2, "Inactive-only posting preserves existing quiescence."); inactive.Priority = DispatcherPriority.Normal; d.Pump(); Check(idle == 3 && callback == 2, "Priority activation permits new idle transition.");
        var wait = d.BeginInvoke(() => callback++); wait.Wait(); d.Pump(); Check(idle == 4, "Wait shares queue/idle transitions.");
        var inactiveWait = d.BeginInvoke(() => { }, DispatcherPriority.Inactive); Check(inactiveWait.Wait(TimeSpan.FromMilliseconds(3)) == DispatcherOperationStatus.Pending && idle == 4, "Wait emits inactive when blocked by inactive work."); inactiveWait.Abort();
        Owner(() =>
        {
            var current = Dispatcher.CurrentDispatcher; var frame = new DispatcherFrame(); var frameIdle = 0;
            current.Hooks.DispatcherInactive += (_, _) => { frameIdle++; frame.Continue = false; };
            Dispatcher.PushFrame(frame); Check(frameIdle == 1, "Frame quiescence hook exits loop.");
        });
        Owner(() =>
        {
            var current = Dispatcher.CurrentDispatcher; var runIdle = 0;
            current.Hooks.DispatcherInactive += (_, _) => { runIdle++; current.BeginInvokeShutdown(DispatcherPriority.Send); };
            Dispatcher.Run(); Check(runIdle == 1 && current.HasShutdownFinished, "Run observes idle then posted shutdown.");
        });
        var throwing = new Dispatcher(); var marker = new Marker(); throwing.Hooks.DispatcherInactive += (_, _) => throw marker;
        Check(ReferenceEquals(Throws<Marker>(throwing.Pump), marker), "Idle error propagates and restores pump state."); throwing.BeginInvoke(() => { }); Check(ReferenceEquals(Throws<Marker>(throwing.Pump), marker), "Pump can run again after idle failure.");
    }

    [Test]
    public void WeakLifetimeAndUnsubscription()
    {
        var pair = AbortedPair(); Collect(pair);
        var d = new Dispatcher(); var detached = Detached(d); Collect(new[] { detached }); GC.KeepAlive(d);
        var retained = Retained(); Collect(retained); 
        var retainedHooks = HooksWithoutDispatcher(); Collect(new[] { retainedHooks.Dispatcher }); GC.KeepAlive(retainedHooks.Hooks);
        var callback = CallbackReleased(d); Collect(new[] { callback }); GC.KeepAlive(d);
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static (object Hooks, WeakReference Dispatcher) HooksWithoutDispatcher()
    {
        var dispatcher = new Dispatcher(); var hooks = dispatcher.Hooks; return (hooks, new WeakReference(dispatcher));
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static WeakReference CallbackReleased(Dispatcher dispatcher)
    {
        var target = new Listener(); var operation = dispatcher.BeginInvoke(target.Callback); dispatcher.Pump(); return new WeakReference(target);
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static WeakReference[] AbortedPair()
    {
        var d = new Dispatcher(); var target = new Listener(); d.Hooks.OperationCompleted += target.Handle;
        var op = d.BeginInvoke(target.Callback); op.Abort(); d.Pump();
        return new[] { new WeakReference(d), new WeakReference(d.Hooks), new WeakReference(target), new WeakReference(op) };
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static WeakReference Detached(Dispatcher d)
    {
        var target = new Listener(); d.Hooks.OperationPosted += target.Handle; d.BeginInvoke(() => { }); d.Hooks.OperationPosted -= target.Handle; d.Pump(); return new WeakReference(target);
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static WeakReference[] Retained()
    {
        var d = new Dispatcher(); var target = new Listener(); d.Hooks.OperationStarted += target.Handle; var op = d.BeginInvoke(target.Callback); d.Pump(); return new[] { new WeakReference(op), new WeakReference(target), new WeakReference(d) };
    }
    private static void Collect(WeakReference[] references) { for (var i = 0; i < 8 && references.Any(r => r.IsAlive); i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); } Check(references.All(r => !r.IsAlive), "Hook/operation graph does not independently root unreachable objects."); }
    private sealed class Listener { public void Handle(object sender, DispatcherHookEventArgs args) { } public void Callback() { } }
    private sealed class Clock : TimeProvider { public long Ticks { get; set; } public override long TimestampFrequency => TimeSpan.TicksPerSecond; public override long GetTimestamp() => Ticks; }
    private sealed class Work(Action callback) : IWorkItem { public void Execute() => callback(); }
    private sealed class Marker : Exception;
    private sealed class OtherMarker : Exception;
}
