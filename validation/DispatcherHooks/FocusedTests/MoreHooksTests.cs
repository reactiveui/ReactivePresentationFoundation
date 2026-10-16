using System.Diagnostics.CodeAnalysis;
using System.Diagnostics;
using System.Windows.Threading;
using ReactiveUI.Primitives.Concurrency;
using RPF.Threading;

namespace RPF.Validation.DispatcherHooks;

[SuppressMessage("Maintainability", "CA1508", Justification = "The analyzer cannot observe mutation of captured counters through dispatcher callbacks; these assertions verify those callbacks.")]
public sealed class MoreHooksTests
{
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T e) { return e; } throw new InvalidOperationException("Expected " + typeof(T).Name); }

    [Test]
    public void UnobservedDispatcherAndLateSubscribers()
    {
        var d = new Dispatcher();
        var ordinary = d.BeginInvoke(() => { }); ordinary.Priority = DispatcherPriority.Send; d.Pump();
        var abort = d.BeginInvoke(() => { }); abort.Abort(); d.Pump();
        using var source = new CancellationTokenSource(); source.Cancel(); d.InvokeAsync(() => { }, DispatcherPriority.Normal, source.Token); d.Pump();
        d.Invoke(() => { }, DispatcherPriority.Normal);
        var seen = 0; d.Hooks.OperationCompleted += (_, _) => seen++; d.BeginInvoke(() => { }); d.Pump(); Check(seen == 1, "Late subscription observes future completions.");
        var args = new DispatcherHookEventArgs(null!); Check(args.Operation is null, "Oblivious constructor stores supplied operation."); Throws<NullReferenceException>(() => _ = args.Dispatcher);
    }

    [Test]
    public void PrepublicationAbortErrorsAndCallbackErrorPrecedence()
    {
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        foreach (var postedThrows in new[] { false, true })
        {
            var d = new Dispatcher(); var postedError = new InvalidOperationException("posted"); var abortedError = new ArgumentException("aborted"); var events = new List<string>();
            d.Hooks.OperationPosted += (_, _) => { events.Add("P"); if (postedThrows) throw postedError; };
            d.Hooks.OperationAborted += (_, _) => { events.Add("A"); throw abortedError; };
            var error = Throws<Exception>(() => d.InvokeAsync(() => { }, DispatcherPriority.Normal, canceled.Token));
            Check(ReferenceEquals(error, postedThrows ? postedError : abortedError) && events.SequenceEqual(new[] { "P", "A" }), "Staged abort failure preserves earlier posted failure.");
            d.Pump();
        }
        var legacy = new Dispatcher(); var bodyError = new ArgumentException("body"); var terminalError = new InvalidOperationException("completed"); var seen = false;
        legacy.Hooks.OperationCompleted += (_, _) => throw terminalError;
        legacy.UnhandledException += (_, e) => { Check(ReferenceEquals(e.Exception, bodyError), "Callback failure wins terminal hook error."); seen = true; e.Handled = true; };
        legacy.BeginInvoke(() => throw bodyError); legacy.Pump(); Check(seen, "Legacy error routed.");
        var started = new Dispatcher(); started.Hooks.OperationStarted += (_, _) => throw bodyError;
        var routed = false; started.UnhandledException += (_, e) => { routed = ReferenceEquals(e.Exception, bodyError); e.Handled = true; };
        var op = started.BeginInvoke(() => throw new InvalidOperationException("must not run")); started.Pump(); Check(routed && op.Task.IsFaulted, "Legacy started handler error routed and faults task.");
    }

    [Test]
    public void TimerIntervalMutationAndPostedFailure()
    {
        var clock = new Clock(); var d = new Dispatcher(clock); var timer = new DispatcherTimer(DispatcherPriority.Normal, d) { Interval = TimeSpan.FromTicks(10) }; var ticks = 0; var posted = 0;
        timer.Tick += (_, _) => { ticks++; timer.Stop(); };
        d.Hooks.OperationPosted += (_, _) => { posted++; if (posted == 1) timer.Interval = TimeSpan.FromTicks(20); };
        timer.Start(); clock.Ticks = 10; d.Pump(); Check(ticks == 0 && timer.IsEnabled, "Interval change in Posted aborts old pending tick.");
        clock.Ticks = 30; d.Pump(); Check(ticks == 1 && posted == 2, "Next tick honors changed interval.");
        var failure = new Dispatcher(clock); var timer2 = new DispatcherTimer(DispatcherPriority.Normal, failure); var marker = new ArgumentException("Posted"); var t2 = 0;
        timer2.Tick += (_, _) => { t2++; timer2.Stop(); }; DispatcherHookEventHandler handler = (_, _) => throw marker; failure.Hooks.OperationPosted += handler; timer2.Start();
        Check(ReferenceEquals(Throws<ArgumentException>(failure.Pump), marker), "Timer posted error is surfaced."); failure.Hooks.OperationPosted -= handler; failure.Pump(); Check(t2 == 1, "Posted error leaves accepted timer tick valid.");
        var reenter = new Dispatcher(clock); var timer3 = new DispatcherTimer(DispatcherPriority.Normal, reenter) { Interval = TimeSpan.FromTicks(5) }; var aborted = 0;
        reenter.Hooks.OperationPosted += (_, _) => timer3.Interval = TimeSpan.FromTicks(7);
        reenter.Hooks.OperationAborted += (_, _) => { aborted++; timer3.Stop(); };
        timer3.Start(); clock.Ticks = 35; reenter.Pump(); Check(aborted == 1 && !timer3.IsEnabled, "Abort hook reentry sees settled timer interval state.");
    }

    [Test]
    public void DelayedClockAndTimerCallbacksOutsideQueueGate()
    {
        var clock = new Clock(); var d = new Dispatcher(clock); clock.OnRead = () => { var task = Task.Run(() => d.HasShutdownStarted); Check(task.Wait(TimeSpan.FromSeconds(10)), "Clock callback outside queue gate."); };
        new DispatcherSequencer(d).Schedule(new Work(() => { }), Stopwatch.Frequency); d.Pump(); clock.Ticks = TimeSpan.TicksPerSecond; d.Pump();
        var timer = new DispatcherTimer(DispatcherPriority.Normal, d); timer.Tick += (_, _) => timer.Stop(); timer.Start(); d.Hooks.OperationPosted += (_, _) => { var task = Task.Run(() => d.HasShutdownStarted); Check(task.Wait(TimeSpan.FromSeconds(10)), "Timer Posted callback outside queue gate."); }; d.Pump();
    }

    [Test]
    public void IdleCallbackCanDisableProcessingBeforePosting()
    {
        var dispatcher = new Dispatcher();
        var disabled = default(DispatcherProcessingDisabled);
        var calls = 0;
        EventHandler handler = (_, _) => { disabled = dispatcher.DisableProcessing(); dispatcher.BeginInvoke(() => calls++); };
        dispatcher.Hooks.DispatcherInactive += handler;
        Throws<InvalidOperationException>(dispatcher.Pump);
        Check(calls == 0, "Idle callback processing-disable scope prevents queued execution.");
        dispatcher.Hooks.DispatcherInactive -= handler;
        disabled.Dispose(); dispatcher.Pump();
        Check(calls == 1, "Disposing idle-created scope restores processing.");
    }

    [Test]
    public void IdlePostingOnlyInactiveAndFutureWorkRemainsQuiescent()
    {
        var clock = new Clock(); var dispatcher = new Dispatcher(clock); var idle = 0; var executed = 0;
        dispatcher.Hooks.DispatcherInactive += (_, _) =>
        {
            idle++;
            if (idle > 3) return;
            dispatcher.BeginInvoke(() => executed++, DispatcherPriority.Inactive);
            new DispatcherSequencer(dispatcher).Schedule(new Work(() => executed++), Stopwatch.Frequency);
        };
        dispatcher.Pump();
        Check(idle == 1 && executed == 0, "Inactive/future posts do not create a second quiescence transition.");
    }

    [Test]
    public void ReadyAndDelayedPriorityAbortContentionPreservesSingleTerminalWinner()
    {
        var clock = new Clock(); var dispatcher = new Dispatcher(clock); var operations = new List<DispatcherOperation>(); var aborted = 0; var started = 0;
        dispatcher.Hooks.OperationPosted += (_, e) => operations.Add(e.Operation);
        dispatcher.Hooks.OperationAborted += (_, _) => Interlocked.Increment(ref aborted);
        dispatcher.Hooks.OperationStarted += (_, _) => Interlocked.Increment(ref started);
        for (var index = 0; index < 512; index++) dispatcher.BeginInvoke(() => throw new InvalidOperationException("Canceled ready work ran."), DispatcherPriority.Background);
        var sequencer = new DispatcherSequencer(dispatcher, DispatcherPriority.Background);
        for (var index = 0; index < 512; index++) sequencer.Schedule(new Work(() => throw new InvalidOperationException("Canceled delayed work ran.")), Stopwatch.Frequency);
        using var barrier = new Barrier(2); Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                foreach (var operation in operations)
                {
                    Check(barrier.SignalAndWait(TimeSpan.FromSeconds(10)), "Mutators start together.");
                    Check(operation.Abort(), "Abort wins pending work despite a priority reservation.");
                    Check(barrier.SignalAndWait(TimeSpan.FromSeconds(10)), "Mutators finish together.");
                }
            }
            catch (Exception error) { failure = error; }
        });
        worker.Start();
        foreach (var operation in operations)
        {
            Check(barrier.SignalAndWait(TimeSpan.FromSeconds(10)), "Priority race starts.");
            operation.Priority = DispatcherPriority.Send;
            Check(barrier.SignalAndWait(TimeSpan.FromSeconds(10)), "Priority race completes.");
        }
        Check(worker.Join(TimeSpan.FromSeconds(10)), "Contention worker exits.");
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        dispatcher.Pump(); clock.Ticks = TimeSpan.TicksPerSecond; dispatcher.Pump();
        Check(aborted == operations.Count && started == 0 && operations.All(operation => operation.Task.IsCanceled), "Every raced identity has exactly one aborted outcome.");
    }

    [Test]
    public void TimerRecoversAfterPostedAbortAndStartedHookFailure()
    {
        foreach (var failStarted in new[] { false, true })
        {
            var clock = new Clock(); var dispatcher = new Dispatcher(clock); var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.FromTicks(10) }; var ticks = 0; var terminal = 0;
            timer.Tick += (_, _) => { ticks++; timer.Stop(); };
            DispatcherHookEventHandler handler = (_, e) => { if (failStarted) throw new ArgumentException("Started hook"); e.Operation.Abort(); };
            if (failStarted) dispatcher.Hooks.OperationStarted += handler; else dispatcher.Hooks.OperationPosted += handler;
            dispatcher.UnhandledException += (_, e) => { Check(failStarted && e.Exception is ArgumentException, "Only deliberate started failure reaches owner route."); e.Handled = true; };
            dispatcher.Hooks.OperationCompleted += (_, _) => terminal++;
            dispatcher.Hooks.OperationAborted += (_, _) => terminal++;
            timer.Start(); clock.Ticks = 10; dispatcher.Pump();
            Check(ticks == 0 && terminal == 1 && timer.IsEnabled, "First hook-owned tick terminates without disabling timer.");
            if (failStarted) dispatcher.Hooks.OperationStarted -= handler; else dispatcher.Hooks.OperationPosted -= handler;
            clock.Ticks = 20; dispatcher.Pump();
            Check(ticks == 1 && terminal == 2 && !timer.IsEnabled, "Next due tick recovers after terminal pending tick.");
        }
    }

    [Test]
    public void ForeignSynchronousPostingFamiliesAndPreCanceledInvoke()
    {
        var dispatcher = new Dispatcher(); var owner = Environment.CurrentManagedThreadId; var posts = new System.Collections.Concurrent.ConcurrentQueue<int>(); var starts = new System.Collections.Concurrent.ConcurrentQueue<int>();
        dispatcher.Hooks.OperationPosted += (_, _) => posts.Enqueue(Environment.CurrentManagedThreadId);
        dispatcher.Hooks.OperationStarted += (_, _) => starts.Enqueue(Environment.CurrentManagedThreadId);
        using var done = new ManualResetEventSlim(); Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                dispatcher.Invoke(() => { }, DispatcherPriority.Normal);
                Check(dispatcher.Invoke(() => 42, DispatcherPriority.Normal) == 42, "Foreign generic Invoke returns result.");
                Check((int)dispatcher.Invoke((Delegate)(Func<int>)(() => 43), DispatcherPriority.Normal) == 43, "Foreign legacy Invoke returns result.");
                new DispatcherSynchronizationContext(dispatcher).Send(_ => { }, null);
            }
            catch (Exception error) { failure = error; }
            finally { done.Set(); }
        });
        worker.Start(); var elapsed = Stopwatch.StartNew();
        while (!done.IsSet && elapsed.Elapsed < TimeSpan.FromSeconds(10)) { dispatcher.Pump(); Thread.Yield(); }
        Check(worker.Join(TimeSpan.FromSeconds(10)), "Foreign synchronous worker exits.");
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        Check(posts.Count == 4 && posts.All(thread => thread != owner) && starts.Count == 4 && starts.All(thread => thread == owner), "All foreign synchronous families post on caller and start on owner.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        Throws<TaskCanceledException>(() => dispatcher.Invoke(() => { }, DispatcherPriority.Normal, canceled.Token));
        Throws<TaskCanceledException>(() => dispatcher.Invoke(() => 44, DispatcherPriority.Normal, canceled.Token));
        var generic = dispatcher.InvokeAsync(() => 45, DispatcherPriority.Normal, canceled.Token); Check(generic.Task.IsCanceled, "Generic pre-canceled operation is canceled at publication.");
        dispatcher.Pump();
    }

    [Test]
    public void TimerSnapshotAllowsPostedHandlerToStopOtherDueTimer()
    {
        var clock = new Clock(); var dispatcher = new Dispatcher(clock); var first = new DispatcherTimer(DispatcherPriority.Normal, dispatcher); var second = new DispatcherTimer(DispatcherPriority.Normal, dispatcher); var firstTicks = 0; var secondTicks = 0;
        first.Tick += (_, _) => { firstTicks++; first.Stop(); }; second.Tick += (_, _) => secondTicks++;
        dispatcher.Hooks.OperationPosted += (_, _) => second.Stop(); first.Start(); second.Start(); dispatcher.Pump();
        Check(firstTicks == 1 && secondTicks == 0 && !second.IsEnabled, "Timer snapshot tolerates removal of another due timer inside Posted.");
    }

    [Test]
    public void ShutdownDequeuesWithoutIdleAndEnabledTimerIntervalWithoutPendingTick()
    {
        var dispatcher = new Dispatcher(); var idle = 0; dispatcher.Hooks.DispatcherInactive += (_, _) => idle++;
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal); dispatcher.Pump();
        Check(dispatcher.HasShutdownFinished && idle == 0, "Queued shutdown returns from dequeue without an idle hook.");
        var clock = new Clock(); var timerDispatcher = new Dispatcher(clock); var timer = new DispatcherTimer(DispatcherPriority.Normal, timerDispatcher) { Interval = TimeSpan.FromTicks(10) }; var ticks = 0;
        timer.Tick += (_, _) => { ticks++; timer.Stop(); }; timer.Start(); timer.Interval = TimeSpan.FromTicks(20);
        clock.Ticks = 10; timerDispatcher.Pump(); Check(ticks == 0, "Changing enabled interval without pending tick replaces next deadline.");
        clock.Ticks = 20; timerDispatcher.Pump(); Check(ticks == 1, "New interval deadline eventually delivers one tick.");
    }

    [Test]
    public void AllSixSubscriptionsSupportNullAndConcurrentWriters()
    {
        var dispatcher = new Dispatcher(); var hooks = dispatcher.Hooks; var counts = new int[6];
        hooks.OperationPosted += null!; hooks.OperationPosted -= null!;
        hooks.OperationStarted += null!; hooks.OperationStarted -= null!;
        hooks.OperationCompleted += null!; hooks.OperationCompleted -= null!;
        hooks.OperationAborted += null!; hooks.OperationAborted -= null!;
        hooks.OperationPriorityChanged += null!; hooks.OperationPriorityChanged -= null!;
        hooks.DispatcherInactive += null!; hooks.DispatcherInactive -= null!;
        var subscriptions = Enumerable.Range(0, 64).Select(_ => new Subscription(hooks, counts)).ToArray();
        Parallel.ForEach(subscriptions, subscription => subscription.Add());
        void Exercise()
        {
            var completed = dispatcher.BeginInvoke(() => { }); completed.Priority = DispatcherPriority.Send;
            var aborted = dispatcher.BeginInvoke(() => { }); aborted.Abort(); dispatcher.Pump();
        }
        Exercise();
        Check(counts.SequenceEqual(new[] { 128, 64, 64, 64, 64, 64 }), "Concurrent additions preserve every handler on all six events.");
        Parallel.ForEach(subscriptions, subscription => subscription.Remove());
        Exercise();
        Check(counts.SequenceEqual(new[] { 128, 64, 64, 64, 64, 64 }), "Concurrent removals leave no residual handlers.");
        DispatcherHookEventHandler handler = (_, _) =>
        {
            var mutation = Task.Run(() => { hooks.OperationStarted += null!; hooks.OperationStarted -= null!; });
            Check(mutation.Wait(TimeSpan.FromSeconds(10)), "Hook delivery runs outside subscription writer lock.");
        };
        hooks.OperationPosted += handler; dispatcher.BeginInvoke(() => { }); hooks.OperationPosted -= handler; dispatcher.Pump();
    }

    private sealed class Subscription
    {
        private readonly System.Windows.Threading.DispatcherHooks _hooks;
        private readonly DispatcherHookEventHandler[] _handlers;
        private readonly EventHandler _inactive;
        public Subscription(System.Windows.Threading.DispatcherHooks hooks, int[] counts)
        {
            _hooks = hooks;
            _handlers = Enumerable.Range(0, 5).Select(index => new DispatcherHookEventHandler((_, _) => Interlocked.Increment(ref counts[index]))).ToArray();
            _inactive = (_, _) => Interlocked.Increment(ref counts[5]);
        }
        public void Add() { _hooks.OperationPosted += _handlers[0]; _hooks.OperationStarted += _handlers[1]; _hooks.OperationCompleted += _handlers[2]; _hooks.OperationAborted += _handlers[3]; _hooks.OperationPriorityChanged += _handlers[4]; _hooks.DispatcherInactive += _inactive; }
        public void Remove() { _hooks.OperationPosted -= _handlers[0]; _hooks.OperationStarted -= _handlers[1]; _hooks.OperationCompleted -= _handlers[2]; _hooks.OperationAborted -= _handlers[3]; _hooks.OperationPriorityChanged -= _handlers[4]; _hooks.DispatcherInactive -= _inactive; }
    }

    private sealed class Clock : TimeProvider { public long Ticks { get; set; } public Action? OnRead { get; set; } public override long TimestampFrequency => TimeSpan.TicksPerSecond; public override long GetTimestamp() { OnRead?.Invoke(); return Ticks; } }
    private sealed class Work(Action action) : IWorkItem { public void Execute() => action(); }
}
