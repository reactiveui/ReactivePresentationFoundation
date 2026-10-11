// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies cached timer callbacks, coalescing, cancellation, and dispatcher ownership with virtual time.</summary>
public sealed class DispatcherTimerTests
{
    /// <summary>The explicitly advanced timer interval.</summary>
    private static readonly TimeSpan Cadence = TimeSpan.FromMilliseconds(10);

    /// <summary>A presentation wait observes timer deadlines and wakes after a post.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationWaitTracksTimerDeadlineAndPostedWork()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var signalCount = 0;
        dispatcher.SetPresentationWake(() => signalCount++);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        timer.Start();

        var beforeDue = dispatcher.GetPresentationWaitTimeout();
        clock.Advance(Cadence);
        var whenDue = dispatcher.GetPresentationWaitTimeout();
        timer.Stop();
        var withoutWork = dispatcher.GetPresentationWaitTimeout();
        _ = dispatcher.BeginInvoke(static () => { });
        var queuedWork = dispatcher.GetPresentationWaitTimeout();
        dispatcher.SetPresentationWake(null);

        await Assert.That(beforeDue).IsEqualTo((int)Cadence.TotalMilliseconds);
        await Assert.That(whenDue).IsEqualTo(0);
        await Assert.That(withoutWork).IsEqualTo(Timeout.Infinite);
        await Assert.That(queuedWork).IsEqualTo(0);
        await Assert.That(signalCount).IsEqualTo(1);
    }

    /// <summary>Repeated due checks retain only one queued tick until cancellation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DueChecksCoalesceWhileTickRemainsPending()
    {
        const int DueChecks = 8;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        for (var i = 0; i < DueChecks; i++)
        {
            clock.Advance(Cadence);
            timer.Pump(clock.GetTimestamp());
        }

        var pending = GetPending(timer);
        var queued = GetQueue(dispatcher).Count;
        timer.Stop();
        var pendingAfterStop = GetPending(timer);
        var registeredAfterStop = GetRegisteredCount(dispatcher);
        dispatcher.InvokeShutdown();
        await Assert.That(queued).IsEqualTo(1);
        await Assert.That(ticks).IsEqualTo(0);
        await Assert.That(pending!.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(pendingAfterStop).IsNull();
        await Assert.That(registeredAfterStop).IsEqualTo(0);
    }

    /// <summary>Each interval re-arms the timer with the same callback delegate and a fresh inactive operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DueIntervalsReuseCallbackDelegateAndReleaseCompletedOperation()
    {
        const int TickCount = 3;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var actions = new List<object?>();
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        Action inspect = () => actions.Add(typeof(DispatcherOperation).GetField("_action", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(GetPending(timer)));
        timer.Start();
        for (var i = 0; i < TickCount; i++)
        {
            _ = dispatcher.BeginInvoke(inspect, DispatcherPriority.Send);
            clock.Advance(Cadence);
            dispatcher.Pump();
        }

        var pendingAfterTicks = GetPending(timer);
        timer.Stop();
        var sameCallback = true;
        foreach (var action in actions)
        {
            sameCallback &= ReferenceEquals(action, actions[0]);
        }

        await Assert.That(ticks).IsEqualTo(TickCount);
        await Assert.That(actions.Count).IsEqualTo(TickCount);
        await Assert.That(sameCallback).IsTrue();
        await Assert.That(pendingAfterTicks).IsNotNull();
        await Assert.That(pendingAfterTicks!.Priority).IsEqualTo(DispatcherPriority.Inactive);
    }

    /// <summary>Stopping a queued tick aborts its operation and restarting cannot deliver the canceled callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueuedTickCanBeCanceledAndRestartedWithoutDuplicateDelivery()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        DispatcherOperation? canceled = null;
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        _ = dispatcher.BeginInvoke(
            () =>
            {
                canceled = GetPending(timer);
                timer.Stop();
                timer.Start();
            },
            DispatcherPriority.Send);
        clock.Advance(Cadence);
        dispatcher.Pump();
        var ticksBeforeRestartedDue = ticks;
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(canceled!.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(ticksBeforeRestartedDue).IsEqualTo(0);
        await Assert.That(ticks).IsEqualTo(1);
    }

    /// <summary>A delayed dispatcher callback starts its next cadence from delivery instead of immediately catching up old deadlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedDeliveryStartsFreshCadenceWithoutBacklog()
    {
        const int ExpectedTicks = 2;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        _ = dispatcher.BeginInvoke(() => clock.Advance(Cadence + Cadence), DispatcherPriority.Send);
        clock.Advance(Cadence);
        dispatcher.Pump();
        var afterDelayedDelivery = ticks;
        dispatcher.Pump();
        var afterImmediatePump = ticks;
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(afterDelayedDelivery).IsEqualTo(1);
        await Assert.That(afterImmediatePump).IsEqualTo(1);
        await Assert.That(ticks).IsEqualTo(ExpectedTicks);
    }

    /// <summary>A callback may stop and restart its timer and attempt a nested pump without recursively delivering ticks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantRestartAndNestedPumpDeliverOneTickPerOuterPump()
    {
        const int ExpectedTicks = 2;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.Zero };
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            timer.Stop();
            timer.Start();
            dispatcher.Pump();
        };
        timer.Start();
        dispatcher.Pump();
        var afterFirstPump = ticks;
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(afterFirstPump).IsEqualTo(1);
        await Assert.That(ticks).IsEqualTo(ExpectedTicks);
    }

    /// <summary>Stopping removes the dispatcher's strong registration and lets the timer and its subscriber be collected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection observes weak-reference lifetime after registration removal.")]
    public async Task StoppedTimerDoesNotRetainSubscriberThroughDispatcherRegistration()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var references = CreateStoppedTimer(dispatcher);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var timerAlive = references.Timer.IsAlive;
        var subscriberAlive = references.Subscriber.IsAlive;
        var registrations = GetRegisteredCount(dispatcher);
        GC.KeepAlive(dispatcher);
        await Assert.That(timerAlive).IsFalse();
        await Assert.That(subscriberAlive).IsFalse();
        await Assert.That(registrations).IsEqualTo(0);
    }

    /// <summary>The default timer exposes its owner, zero interval, disabled state, null tag, and background priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsExposeDocumentedPropertiesAndInheritableType()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var timer = new DispatcherTimer();
        var owner = timer.Dispatcher;
        var interval = timer.Interval;
        var enabled = timer.IsEnabled;
        var tag = timer.Tag;
        var priority = (DispatcherPriority)typeof(DispatcherTimer).GetField("_priority", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(timer)!;
        var customData = new object();
        timer.Tag = customData;
        var assignedTag = timer.Tag;
        timer.Tag = null;
        var clearedTag = timer.Tag;
        await Assert.That(owner).IsSameReferenceAs(dispatcher);
        await Assert.That(interval).IsEqualTo(TimeSpan.Zero);
        await Assert.That(enabled).IsFalse();
        await Assert.That(tag).IsNull();
        await Assert.That(priority).IsEqualTo(DispatcherPriority.Background);
        await Assert.That(assignedTag).IsSameReferenceAs(customData);
        await Assert.That(clearedTag).IsNull();
        await Assert.That(typeof(DispatcherTimer).IsSealed).IsFalse();
    }

    /// <summary>The callback constructor starts automatically, respects its initial interval, and delivers its typed callback on the owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackConstructorStartsAndWaitsForDueInterval()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var ticks = 0;
        var callbackThread = 0;
        object? senderAtTick = null;
        EventArgs? argsAtTick = null;
        var timer = new DispatcherTimer(
            Cadence,
            DispatcherPriority.Normal,
            (sender, args) =>
            {
                ticks++;
                callbackThread = Environment.CurrentManagedThreadId;
                senderAtTick = sender;
                argsAtTick = args;
            },
            dispatcher);
        var enabledAtConstruction = timer.IsEnabled;
        var intervalAtConstruction = timer.Interval;
        var owner = timer.Dispatcher;
        clock.Advance(Cadence - TimeSpan.FromTicks(1));
        dispatcher.Pump();
        var ticksBeforeDue = ticks;
        clock.Advance(TimeSpan.FromTicks(1));
        dispatcher.Pump();
        var currentThread = Environment.CurrentManagedThreadId;
        timer.Stop();
        await Assert.That(enabledAtConstruction).IsTrue();
        await Assert.That(intervalAtConstruction).IsEqualTo(Cadence);
        await Assert.That(owner).IsSameReferenceAs(dispatcher);
        await Assert.That(ticksBeforeDue).IsEqualTo(0);
        await Assert.That(ticks).IsEqualTo(1);
        await Assert.That(callbackThread).IsEqualTo(currentThread);
        await Assert.That(senderAtTick).IsSameReferenceAs(timer);
        await Assert.That(argsAtTick).IsSameReferenceAs(EventArgs.Empty);
    }

    /// <summary>The public enabled setter delegates to start and stop without duplicate registrations or canceled-tick delivery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledSetterTogglesRegistrationAndCancelsQueuedTick()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var ticks = 0;
        DispatcherOperation? canceled = null;
        timer.Tick += (_, _) => ticks++;
        timer.IsEnabled = true;
        timer.IsEnabled = true;
        var registrationsWhileEnabled = GetRegisteredCount(dispatcher);
        _ = dispatcher.BeginInvoke(
            () =>
            {
                canceled = GetPending(timer);
                timer.IsEnabled = false;
                timer.IsEnabled = false;
            },
            DispatcherPriority.Send);
        clock.Advance(Cadence);
        dispatcher.Pump();
        var ticksAfterCancellation = ticks;
        var registrationsWhileDisabled = GetRegisteredCount(dispatcher);
        timer.IsEnabled = true;
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer.IsEnabled = false;
        await Assert.That(registrationsWhileEnabled).IsEqualTo(1);
        await Assert.That(registrationsWhileDisabled).IsEqualTo(0);
        await Assert.That(ticksAfterCancellation).IsEqualTo(0);
        await Assert.That(canceled!.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(ticks).IsEqualTo(1);
    }

    /// <summary>Interval assignment accepts both documented boundaries and rejects even one tick outside the supported range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntervalValidatesExactTickBoundaries()
    {
        var dispatcher = new Dispatcher(new ManualClock());
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var maximum = TimeSpan.FromTicks((long)int.MaxValue * TimeSpan.TicksPerMillisecond);
        timer.Interval = maximum;
        var acceptedMaximum = timer.Interval;
        timer.Interval = TimeSpan.Zero;
        var acceptedZero = timer.Interval;
        var negative = CaptureArgumentError(() => timer.Interval = TimeSpan.FromTicks(-1));
        var excessive = CaptureArgumentError(() => timer.Interval = maximum + TimeSpan.FromTicks(1));
        await Assert.That(acceptedMaximum).IsEqualTo(maximum);
        await Assert.That(acceptedZero).IsEqualTo(TimeSpan.Zero);
        await Assert.That(negative).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(excessive).IsTypeOf<ArgumentOutOfRangeException>();
    }

    /// <summary>The callback constructor validates callback, dispatcher, priority, and interval before registering a timer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackConstructorRejectsInvalidArgumentsWithoutRegistration()
    {
        const DispatcherPriority UndefinedPriority = (DispatcherPriority)42;
        var dispatcher = new Dispatcher(new ManualClock());
        var maximum = TimeSpan.FromTicks((long)int.MaxValue * TimeSpan.TicksPerMillisecond);
        EventHandler callback = static (_, _) => { };
        var missingCallback = CaptureArgumentError(() => _ = new DispatcherTimer(Cadence, DispatcherPriority.Normal, null!, dispatcher));
        var missingDispatcher = CaptureArgumentError(() => _ = new DispatcherTimer(Cadence, DispatcherPriority.Normal, callback, null!));
        var negative = CaptureArgumentError(() => _ = new DispatcherTimer(TimeSpan.FromTicks(-1), DispatcherPriority.Normal, callback, dispatcher));
        var excessive = CaptureArgumentError(() => _ = new DispatcherTimer(maximum + TimeSpan.FromTicks(1), DispatcherPriority.Normal, callback, dispatcher));
        var invalidPriority = CaptureArgumentError(() => _ = new DispatcherTimer(Cadence, DispatcherPriority.Invalid, callback, dispatcher));
        var undefinedPriority = CaptureArgumentError(() => _ = new DispatcherTimer(Cadence, UndefinedPriority, callback, dispatcher));
        var registrations = GetRegisteredCount(dispatcher);
        await Assert.That(missingCallback).IsTypeOf<ArgumentNullException>();
        await Assert.That(missingCallback!.ParamName).IsEqualTo("callback");
        await Assert.That(missingDispatcher).IsTypeOf<ArgumentNullException>();
        await Assert.That(missingDispatcher!.ParamName).IsEqualTo("dispatcher");
        await Assert.That(negative).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(negative!.ParamName).IsEqualTo("interval");
        await Assert.That(excessive).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(invalidPriority).IsTypeOf<System.ComponentModel.InvalidEnumArgumentException>();
        await Assert.That(undefinedPriority).IsTypeOf<System.ComponentModel.InvalidEnumArgumentException>();
        await Assert.That(registrations).IsEqualTo(0);
    }

    /// <summary>Captures argument validation synchronously before asynchronous assertions can change threads.</summary>
    /// <param name="action">The constructor or property mutation.</param>
    /// <returns>The validation exception, or null if no argument exception is raised.</returns>
    private static ArgumentException? CaptureArgumentError(Action action)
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

    /// <summary>Creates and stops a timer outside the collecting method's JIT lifetime.</summary>
    /// <param name="dispatcher">The live dispatcher that must not retain the timer.</param>
    /// <returns>Weak references to the stopped timer and its callback target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Timer, WeakReference Subscriber) CreateStoppedTimer(Dispatcher dispatcher)
    {
        var subscriber = new TickSubscriber();
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        timer.Tick += subscriber.OnTick;
        timer.Start();
        timer.Stop();
        return (new(timer), new(subscriber));
    }

    /// <summary>Reads the queued timer operation without introducing a production test API.</summary>
    /// <param name="timer">The timer to inspect.</param>
    /// <returns>The pending operation, if any.</returns>
    private static DispatcherOperation? GetPending(DispatcherTimer timer) =>
        (DispatcherOperation?)typeof(DispatcherTimer).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(timer);

    /// <summary>Reads the retained dispatcher queue for an inactive-timer coalescing assertion.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <returns>The dispatcher queue.</returns>
    private static PriorityQueue<DispatcherOperation, (int Priority, long Sequence)> GetQueue(Dispatcher dispatcher) =>
        (PriorityQueue<DispatcherOperation, (int Priority, long Sequence)>)typeof(Dispatcher).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dispatcher)!;

    /// <summary>Counts strong timer registrations retained by a live dispatcher.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <returns>The number of enabled timer registrations.</returns>
    private static int GetRegisteredCount(Dispatcher dispatcher) =>
        ((System.Collections.ICollection)typeof(Dispatcher).GetField("_timers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dispatcher)!).Count;

    /// <summary>Provides an observable instance callback target for the weak-lifetime regression.</summary>
    private sealed class TickSubscriber
    {
        /// <summary>Gets the observed tick count.</summary>
        public int Ticks { get; private set; }

        /// <summary>Observes a typed timer tick.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The tick arguments.</param>
        public void OnTick(object? sender, EventArgs args) => Ticks++;
    }

    /// <summary>Supplies an explicitly advanced monotonic clock.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed monotonic ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances the dispatcher clock.</summary>
        /// <param name="elapsed">The elapsed virtual duration.</param>
        public void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }
}
