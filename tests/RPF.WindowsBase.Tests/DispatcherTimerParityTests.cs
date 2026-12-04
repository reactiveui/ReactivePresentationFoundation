// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies that the timer follows the framework contract: any-thread use, priority rules and re-arming after each tick.</summary>
public sealed class DispatcherTimerParityTests
{
    /// <summary>Splits an interval in half.</summary>
    private const int HalfDivisor = 2;

    /// <summary>The tick count after two intervals.</summary>
    private const int TwoTicks = 2;

    /// <summary>The timer interval used by the tests.</summary>
    private static readonly TimeSpan Cadence = TimeSpan.FromMilliseconds(10);

    /// <summary>Bounds waits on helper threads.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Rejects the inactive priority with an argument exception from every constructor that takes a priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InactivePriorityIsRejectedByEveryConstructor()
    {
        var dispatcher = new Dispatcher(new ManualClock());
        var current = Dispatcher.CurrentDispatcher;
        var priorityOnly = Capture(static () => _ = new DispatcherTimer(DispatcherPriority.Inactive));
        var withDispatcher = Capture(() => _ = new DispatcherTimer(DispatcherPriority.Inactive, dispatcher));
        var withCallback = Capture(() => _ = new DispatcherTimer(Cadence, DispatcherPriority.Inactive, static (_, _) => { }, dispatcher));
        GC.KeepAlive(current);
        foreach (var exception in new[] { priorityOnly, withDispatcher, withCallback })
        {
            await Assert.That(exception).IsNotNull();
            await Assert.That(exception!.GetType()).IsEqualTo(typeof(ArgumentException));
            await Assert.That(exception.ParamName).IsEqualTo("priority");
        }
    }

    /// <summary>Rejects an undefined priority with an invalid enumeration exception from every constructor that takes a priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedPriorityIsRejectedByEveryConstructor()
    {
        const DispatcherPriority Undefined = (DispatcherPriority)42;
        var dispatcher = new Dispatcher(new ManualClock());
        var priorityOnly = Capture(static () => _ = new DispatcherTimer(Undefined));
        var withDispatcher = Capture(() => _ = new DispatcherTimer(DispatcherPriority.Invalid, dispatcher));
        var withCallback = Capture(() => _ = new DispatcherTimer(Cadence, Undefined, static (_, _) => { }, dispatcher));
        foreach (var exception in new[] { priorityOnly, withDispatcher, withCallback })
        {
            await Assert.That(exception).IsTypeOf<InvalidEnumArgumentException>();
        }
    }

    /// <summary>Start, interval changes and stop from a worker thread are accepted, and ticks still run on the dispatcher thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkerThreadsCanStartConfigureAndStop()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var owner = Environment.CurrentManagedThreadId;
        var tickThread = 0;
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            tickThread = Environment.CurrentManagedThreadId;
        };
        Exception? failure = null;
        RunOnWorker(
            () =>
            {
                timer.Interval = Cadence;
                timer.IsEnabled = true;
            },
            ref failure);
        var enabledAfterStart = timer.IsEnabled;
        clock.Advance(Cadence);
        dispatcher.Pump();
        var ticksAfterStart = ticks;
        RunOnWorker(timer.Stop, ref failure);
        var enabledAfterStop = timer.IsEnabled;
        clock.Advance(Cadence);
        dispatcher.Pump();
        RunOnWorker(timer.Start, ref failure);
        RunOnWorker(() => timer.IsEnabled = false, ref failure);
        await Assert.That(failure).IsNull();
        await Assert.That(enabledAfterStart).IsTrue();
        await Assert.That(ticksAfterStart).IsEqualTo(1);
        await Assert.That(tickThread).IsEqualTo(owner);
        await Assert.That(enabledAfterStop).IsFalse();
        await Assert.That(ticks).IsEqualTo(1);
        await Assert.That(timer.IsEnabled).IsFalse();
    }

    /// <summary>A timer constructed on a worker thread for the owner's dispatcher starts immediately and ticks on the owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackConstructorCanRunOnAWorkerThread()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var ticks = 0;
        DispatcherTimer? timer = null;
        Exception? failure = null;
        RunOnWorker(() => timer = new(Cadence, DispatcherPriority.Normal, (_, _) => ticks++, dispatcher), ref failure);
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer!.Stop();
        await Assert.That(failure).IsNull();
        await Assert.That(ticks).IsEqualTo(1);
    }

    /// <summary>The next interval is measured from the moment the Tick handler returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NextIntervalStartsAfterTickHandlerReturns()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var half = TimeSpan.FromTicks(Cadence.Ticks / HalfDivisor);
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            clock.Advance(half);
        };
        timer.Start();
        clock.Advance(Cadence);
        dispatcher.Pump();
        clock.Advance(Cadence - TimeSpan.FromTicks(1));
        dispatcher.Pump();
        var ticksJustBeforeDue = ticks;
        clock.Advance(TimeSpan.FromTicks(1));
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(ticksJustBeforeDue).IsEqualTo(1);
        await Assert.That(ticks).IsEqualTo(TwoTicks);
    }

    /// <summary>Stopping inside the Tick handler prevents the timer from being armed again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StopInsideTickHandlerPreventsRearm()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            timer.Stop();
        };
        timer.Start();
        clock.Advance(Cadence);
        dispatcher.Pump();
        var pendingAfterTick = GetPending(timer);
        clock.Advance(Cadence);
        dispatcher.Pump();
        await Assert.That(ticks).IsEqualTo(1);
        await Assert.That(pendingAfterTick).IsNull();
        await Assert.That(timer.IsEnabled).IsFalse();
    }

    /// <summary>Starting an already running timer from its own Tick handler keeps a single armed tick.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartInsideTickHandlerDoesNotDuplicateTheTick()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            timer.Start();
        };
        timer.Start();
        clock.Advance(Cadence);
        dispatcher.Pump();
        var queuedAfterTick = GetQueue(dispatcher).Count;
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(queuedAfterTick).IsEqualTo(1);
        await Assert.That(ticks).IsEqualTo(TwoTicks);
    }

    /// <summary>Changing the interval before the tick is due moves the due time and keeps the queued operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntervalChangeBeforeDueMovesTheDueTime()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        var before = GetPending(timer);
        clock.Advance(Cadence - TimeSpan.FromTicks(1));
        timer.Interval = Cadence + Cadence;
        var after = GetPending(timer);
        clock.Advance(Cadence);
        dispatcher.Pump();
        var ticksAtOldDue = ticks;
        clock.Advance(Cadence - TimeSpan.FromTicks(1));
        dispatcher.Pump();
        var ticksJustBeforeNewDue = ticks;
        clock.Advance(TimeSpan.FromTicks(1));
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(after).IsSameReferenceAs(before);
        await Assert.That(ticksAtOldDue).IsEqualTo(0);
        await Assert.That(ticksJustBeforeNewDue).IsEqualTo(0);
        await Assert.That(ticks).IsEqualTo(1);
    }

    /// <summary>Changing the interval after the tick has been promoted does not cancel the queued tick.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntervalChangeAfterPromotionKeepsTheQueuedTick()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        var queued = GetPending(timer);
        clock.Advance(Cadence);
        timer.Pump(clock.GetTimestamp());
        var priorityWhenDue = queued!.Priority;
        timer.Interval = Cadence + Cadence;
        var statusAfterChange = queued.Status;
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(priorityWhenDue).IsEqualTo(DispatcherPriority.Normal);
        await Assert.That(statusAfterChange).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(ticks).IsEqualTo(1);
    }

    /// <summary>The tick waits at inactive priority until it is due and then runs at the timer priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TickIsQueuedInactiveUntilDue()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Send, dispatcher) { Interval = Cadence };
        var order = new List<string>();
        timer.Tick += (_, _) => order.Add("tick");
        timer.Start();
        var queued = GetPending(timer);
        var priorityBeforeDue = queued!.Priority;
        _ = dispatcher.BeginInvoke(() => order.Add("normal"));
        dispatcher.Pump();
        clock.Advance(Cadence);
        _ = dispatcher.BeginInvoke(() => order.Add("normal-after"));
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(priorityBeforeDue).IsEqualTo(DispatcherPriority.Inactive);
        await Assert.That(order).IsEquivalentTo(["normal", "tick", "normal-after"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A zero interval timer ticks once per processing pass and is armed again after each tick.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroIntervalTicksOncePerPass()
    {
        const int Passes = 3;
        var dispatcher = new Dispatcher(new ManualClock());
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        for (var pass = 0; pass < Passes; pass++)
        {
            dispatcher.Pump();
        }

        timer.Stop();
        await Assert.That(ticks).IsEqualTo(Passes);
    }

    /// <summary>Stopping a timer removes its queued tick instead of leaving an aborted entry behind.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StopRemovesTheQueuedTick()
    {
        const int Cycles = 5;
        var dispatcher = new Dispatcher(new ManualClock());
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var anchor = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.FromHours(1) };
        anchor.Start();
        for (var cycle = 0; cycle < Cycles; cycle++)
        {
            timer.Start();
            timer.Stop();
        }

        var queued = GetQueue(dispatcher).Count;
        anchor.Stop();
        await Assert.That(queued).IsEqualTo(1);
    }

    /// <summary>An exception from the Tick handler is offered to the dispatcher and, as in the framework, does not re-arm the timer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingTickHandlerReachesDispatcherAndDoesNotRearm()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var routed = 0;
        dispatcher.UnhandledException += (_, args) =>
        {
            routed++;
            args.Handled = true;
        };
        timer.Tick += static (_, _) => throw new InvalidOperationException("tick");
        timer.Start();
        clock.Advance(Cadence);
        dispatcher.Pump();
        var pendingAfterFailure = GetPending(timer);
        clock.Advance(Cadence);
        dispatcher.Pump();
        await Assert.That(routed).IsEqualTo(1);
        await Assert.That(pendingAfterFailure).IsNull();
        await Assert.That(timer.IsEnabled).IsTrue();
    }

    /// <summary>Starting a timer on a dispatcher whose shutdown has finished does not throw and ticks never run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartAfterShutdownDoesNotThrow()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        dispatcher.InvokeShutdown();
        var failure = Capture(timer.Start);
        clock.Advance(Cadence);
        timer.Stop();
        await Assert.That(failure).IsNull();
        await Assert.That(ticks).IsEqualTo(0);
    }

    /// <summary>Runs an action and returns the argument exception it raised.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception, or null.</returns>
    private static ArgumentException? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (ArgumentException exception)
        {
            return exception;
        }
    }

    /// <summary>Runs an action on a separate thread and records its failure.</summary>
    /// <param name="action">The action to run.</param>
    /// <param name="failure">The first failure raised by any worker.</param>
    private static void RunOnWorker(Action action, ref Exception? failure)
    {
        Exception? raised = null;
        var worker = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                raised = exception;
            }
        })
        { IsBackground = true };
        worker.Start();
        _ = worker.Join(ThreadTimeout);
        failure ??= raised;
    }

    /// <summary>Reads the queued tick operation without introducing a production test API.</summary>
    /// <param name="timer">The timer to inspect.</param>
    /// <returns>The queued operation, if any.</returns>
    private static DispatcherOperation? GetPending(DispatcherTimer timer) =>
        (DispatcherOperation?)typeof(DispatcherTimer).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(timer);

    /// <summary>Reads the ready queue of a dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher to inspect.</param>
    /// <returns>The ready queue.</returns>
    private static PriorityQueue<DispatcherOperation, (int Priority, long Sequence)> GetQueue(Dispatcher dispatcher) =>
        (PriorityQueue<DispatcherOperation, (int Priority, long Sequence)>)typeof(Dispatcher).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dispatcher)!;

    /// <summary>Supplies an explicitly advanced monotonic clock.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed monotonic ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => Interlocked.Read(ref _ticks);

        /// <summary>Advances the dispatcher clock.</summary>
        /// <param name="elapsed">The elapsed virtual duration.</param>
        public void Advance(TimeSpan elapsed) => _ = Interlocked.Add(ref _ticks, elapsed.Ticks);
    }
}
