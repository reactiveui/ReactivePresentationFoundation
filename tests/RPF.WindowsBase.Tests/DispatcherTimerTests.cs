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

    /// <summary>Repeated due checks retain only one inactive queued tick until cancellation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DueChecksCoalesceWhileTickRemainsPending()
    {
        const int DueChecks = 8;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Inactive, dispatcher) { Interval = Cadence };
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        for (var i = 0; i < DueChecks; i++)
        {
            clock.Advance(Cadence);
            dispatcher.Pump();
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

    /// <summary>Each due interval queues the same callback delegate while allocating only the required dispatcher operation.</summary>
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
        await Assert.That(pendingAfterTicks).IsNull();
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

    /// <summary>An interval change cancels a queued tick and delivers one replacement exactly at the newly established deadline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledIntervalChangeCancelsPendingTickAndResetsDeadline()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var extended = Cadence + Cadence;
        var oneTick = TimeSpan.FromTicks(1);
        var ticks = new TickObservation(timer, clock);
        var changedAt = 0L;
        QueuedTick? canceled = null;
        DispatcherOperation? pendingAfterChange = null;
        QueuedTick? replacement = null;
        timer.Start();
        _ = dispatcher.BeginInvoke(
            () =>
            {
                canceled = CaptureQueuedTick(timer);
                clock.Advance(oneTick);
                changedAt = clock.GetTimestamp();
                timer.Interval = extended;
                pendingAfterChange = GetPending(timer);
            },
            DispatcherPriority.Send);
        clock.Advance(Cadence);
        dispatcher.Pump();
        var ticksAfterChange = ticks.Count;
        var registrationsAfterChange = GetRegisteredCount(dispatcher);
        var enabledAfterChange = timer.IsEnabled;
        clock.Advance(extended - oneTick);
        dispatcher.Pump();
        var ticksBeforeDeadline = ticks.Count;
        _ = dispatcher.BeginInvoke(() => replacement = CaptureQueuedTick(timer), DispatcherPriority.Send);
        clock.Advance(oneTick);
        dispatcher.Pump();
        var ticksAtDeadline = ticks.Count;
        var pendingAfterDelivery = GetPending(timer);
        dispatcher.Pump();
        var ticksAfterImmediatePump = ticks.Count;
        timer.Stop();
        var canceledTick = RequireCapturedTick(canceled);
        var replacementTick = RequireCapturedTick(replacement);
        await Assert.That(canceledTick.Operation.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(pendingAfterChange).IsNull();
        await Assert.That(registrationsAfterChange).IsEqualTo(1);
        await Assert.That(enabledAfterChange).IsTrue();
        await Assert.That(ticksAfterChange).IsEqualTo(0);
        await Assert.That(ticksBeforeDeadline).IsEqualTo(0);
        await Assert.That(ticksAtDeadline).IsEqualTo(1);
        await Assert.That(ticks.DeliveredAt).IsEqualTo(changedAt + extended.Ticks);
        await Assert.That(replacementTick.Operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(canceledTick.Callback).IsNotNull();
        await Assert.That(replacementTick.Callback).IsNotNull();
        await Assert.That(ReferenceEquals(canceledTick.Operation, replacementTick.Operation)).IsFalse();
        await Assert.That(ReferenceEquals(canceledTick.Callback, replacementTick.Callback)).IsTrue();
        await Assert.That(pendingAfterDelivery).IsNull();
        await Assert.That(ticksAfterImmediatePump).IsEqualTo(1);
        await Assert.That(ticks.Sender).IsSameReferenceAs(timer);
        await Assert.That(ticks.Arguments).IsSameReferenceAs(EventArgs.Empty);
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

    /// <summary>Typed Tick handlers run only during owner-thread pumping, and all timer mutations reject a worker thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TickRunsOnOwnerAndForeignThreadMutationsFail()
    {
        const int ExpectedFailures = 3;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var owner = Environment.CurrentManagedThreadId;
        var callbackThread = 0;
        object? eventSender = null;
        EventArgs? eventArgs = null;
        var failures = 0;
        timer.Tick += (sender, args) =>
        {
            callbackThread = Environment.CurrentManagedThreadId;
            eventSender = sender;
            eventArgs = args;
        };
        timer.Start();
        var worker = new Thread(() =>
        {
            foreach (var mutation in new Action[] { timer.Start, timer.Stop, () => timer.Interval = TimeSpan.Zero })
            {
                try
                {
                    mutation();
                }
                catch (InvalidOperationException)
                {
                    failures++;
                }
            }
        });
        worker.Start();
        worker.Join();
        var callbackBeforePump = callbackThread;
        clock.Advance(Cadence);
        dispatcher.Pump();
        timer.Stop();
        await Assert.That(failures).IsEqualTo(ExpectedFailures);
        await Assert.That(callbackBeforePump).IsEqualTo(0);
        await Assert.That(callbackThread).IsEqualTo(owner);
        await Assert.That(eventSender).IsSameReferenceAs(timer);
        await Assert.That(eventArgs).IsSameReferenceAs(EventArgs.Empty);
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
        await Assert.That(invalidPriority).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(undefinedPriority).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(registrations).IsEqualTo(0);
    }

    /// <summary>Enable toggles and the automatically starting callback constructor obey the portable dispatcher's established owner-thread mutation rule.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledSetterAndCallbackConstructorRejectForeignThreadMutation()
    {
        const int ExpectedFailures = 3;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = Cadence };
        var failures = 0;
        var worker = new Thread(() =>
        {
            foreach (var mutation in new Action[]
            {
                () => timer.IsEnabled = true,
                () => timer.IsEnabled = false,
                () => _ = new DispatcherTimer(Cadence, DispatcherPriority.Normal, static (_, _) => { }, dispatcher),
            })
            {
                try
                {
                    mutation();
                }
                catch (InvalidOperationException)
                {
                    failures++;
                }
            }
        });
        worker.Start();
        worker.Join();
        var enabledAfterWorker = timer.IsEnabled;
        var registeredAfterWorker = GetRegisteredCount(dispatcher);
        await Assert.That(failures).IsEqualTo(ExpectedFailures);
        await Assert.That(enabledAfterWorker).IsFalse();
        await Assert.That(registeredAfterWorker).IsEqualTo(0);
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

    /// <summary>Captures a queued operation and its callback before abort or completion releases the callback reference.</summary>
    /// <param name="timer">The timer with a queued tick.</param>
    /// <returns>The queued operation and live callback identity.</returns>
    private static QueuedTick CaptureQueuedTick(DispatcherTimer timer)
    {
        var operation = GetPending(timer) ?? throw new InvalidOperationException("A due timer must have a pending operation.");
        var callback = typeof(DispatcherOperation).GetField("_action", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(operation);
        return new(operation, callback);
    }

    /// <summary>Requires a completed Send-priority observation before inspecting the queued callback identity.</summary>
    /// <param name="tick">The callback capture.</param>
    /// <returns>The captured queued operation.</returns>
    private static QueuedTick RequireCapturedTick(QueuedTick? tick) => tick ?? throw new InvalidOperationException("The queued tick observation did not run.");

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

    /// <summary>Stores queued identity before the dispatcher releases the callback.</summary>
    /// <param name="Operation">The queued tick operation.</param>
    /// <param name="Callback">The callback captured while pending.</param>
    private readonly record struct QueuedTick(DispatcherOperation Operation, object? Callback);

    /// <summary>Records delivery metadata for deadline and sender-identity assertions.</summary>
    private sealed class TickObservation
    {
        /// <summary>Initializes a new instance of the <see cref="TickObservation"/> class.</summary>
        /// <param name="timer">The timer to observe.</param>
        /// <param name="clock">The delivery timestamp source.</param>
        internal TickObservation(DispatcherTimer timer, ManualClock clock)
        {
            timer.Tick += (sender, args) =>
            {
                Count++;
                DeliveredAt = clock.GetTimestamp();
                Sender = sender;
                Arguments = args;
            };
        }

        /// <summary>Gets the delivered tick count.</summary>
        internal int Count { get; private set; }

        /// <summary>Gets the latest delivery timestamp.</summary>
        internal long DeliveredAt { get; private set; }

        /// <summary>Gets the latest event sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the latest event arguments.</summary>
        internal EventArgs? Arguments { get; private set; }
    }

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
