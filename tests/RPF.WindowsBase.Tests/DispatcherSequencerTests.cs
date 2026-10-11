// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Verifies UI scheduling without wall-clock delays.</summary>
public sealed class DispatcherSequencerTests
{
    /// <summary>The test value 2.</summary>
    private const int Second = 2;

    /// <summary>The test value 3.</summary>
    private const int Third = 3;

    /// <summary>The test value 4.</summary>
    private const int Fourth = 4;

    /// <summary>The test value 5.</summary>
    private const int Fifth = 5;

    /// <summary>The test value 9.</summary>
    private const int DelayedState = 9;

    /// <summary>The test value 10.</summary>
    private const int LaterSeconds = 10;

    /// <summary>An undefined dispatcher priority.</summary>
    private const DispatcherPriority InvalidPriority = (DispatcherPriority)42;

    /// <summary>Queues worker work onto its owner and preserves reentrant FIFO order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScheduleWorkerAndReentrantWorkRunsOnOwner()
    {
        var dispatcher = new Dispatcher();
        var sequencer = dispatcher.ToSequencer();
        var values = new List<int>();
        var owner = Environment.CurrentManagedThreadId;
        var callbackThread = 0;
        var worker = new Thread(() =>
        {
            _ = sequencer.Schedule(1, value =>
            {
                callbackThread = Environment.CurrentManagedThreadId;
                values.Add(value);
                _ = sequencer.Schedule(Third, values.Add);
                dispatcher.Pump();
                values.Add(Fourth);
            });
            _ = sequencer.Schedule(Second, values.Add);
        });
        worker.Start();
        worker.Join();
        var countBeforePump = values.Count;
        dispatcher.Pump();
        await Assert.That(countBeforePump).IsEqualTo(0);
        await Assert.That(callbackThread).IsEqualTo(owner);
        await Assert.That(values).IsEquivalentTo([1, Fourth, Second, Third], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Uses monotonic deadlines even when wall time changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DelayedScheduleUsesMonotonicTimeAndCancellation()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var sequencer = dispatcher.GetSequencer(DispatcherPriority.Normal);
        var values = new List<int>();
        _ = sequencer.Schedule(1, TimeSpan.FromSeconds(Second), values.Add);
        using var cancelled = sequencer.Schedule(Second, TimeSpan.FromSeconds(1), values.Add);
        cancelled.Dispose();
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        var countBeforeDue = values.Count;
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        await Assert.That(countBeforeDue).IsEqualTo(0);
        await Assert.That(values).IsEquivalentTo([1], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(sequencer.Timestamp).IsEqualTo(Second * System.Diagnostics.Stopwatch.Frequency);
        await Assert.That(sequencer.Now).IsEqualTo(clock.GetUtcNow());
    }

    /// <summary>Disposes the callback's returned lifetime through the schedule handle.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScheduleHandleOwnsReturnedLifetime()
    {
        var dispatcher = new Dispatcher();
        var sequencer = dispatcher.ToSequencer();
        var executed = false;
        var disposed = new System.Runtime.CompilerServices.StrongBox<bool>();
        var handle = sequencer.Schedule(1, (_, _) =>
        {
            executed = true;
            return ReactiveUI.Primitives.Disposables.Scope.Create(disposed, static state => state.Value = true);
        });
        dispatcher.Pump();
        var disposedBeforeHandle = disposed.Value;
        handle.Dispose();
        handle.Dispose();
        await Assert.That(executed).IsTrue();
        await Assert.That(disposedBeforeHandle).IsFalse();
        await Assert.That(disposed.Value).IsTrue();
    }

    /// <summary>Resolves absolute wall deadlines once and queues them using monotonic time.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AbsoluteDeadlineRunsAfterMonotonicElapsedTime()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var sequencer = dispatcher.ToSequencer(DispatcherPriority.Background);
        var values = new List<int>();
        _ = sequencer.Schedule(1, sequencer.Now + TimeSpan.FromSeconds(1), (_, value) =>
        {
            values.Add(value);
            return ReactiveUI.Primitives.Disposables.EmptyDisposable.Instance;
        });
        dispatcher.Pump();
        var beforeDue = values.Count;
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        await Assert.That(beforeDue).IsEqualTo(0);
        await Assert.That(values).IsEquivalentTo([1], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Maintains priority ordering and cancellable operation completion.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OperationsHonorPriorityAbortCancellationAndFaults()
    {
        var dispatcher = new Dispatcher();
        var values = new List<int>();
        var background = dispatcher.BeginInvoke(() => values.Add(Third), DispatcherPriority.Background);
        var normal = dispatcher.BeginInvoke(() => values.Add(Second));
        var send = dispatcher.BeginInvoke(() => values.Add(1), DispatcherPriority.Send);
        var aborted = dispatcher.BeginInvoke(() => values.Add(Fourth));
        var wasAborted = aborted.Abort();
        var abortedTwice = aborted.Abort();
        var cancelled = dispatcher.InvokeAsync(() => values.Add(Fifth), cancellationToken: new(true));
        var faulted = dispatcher.BeginInvoke(static () => throw new InvalidOperationException("callback failed"));
        dispatcher.Pump();
        var completedAbort = normal.Abort();
        await Assert.That(values).IsEquivalentTo([1, Second, Third], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(wasAborted).IsTrue();
        await Assert.That(abortedTwice).IsFalse();
        await Assert.That(completedAbort).IsFalse();
        await Assert.That(send.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(background.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(aborted.Task.IsCanceled).IsTrue();
        await Assert.That(cancelled.Task.IsCanceled).IsTrue();
        await Assert.That(async () => await faulted.Task).Throws<InvalidOperationException>();
        await Assert.That(normal.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Cancels registered work before it is pumped.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancellationTokenAbortsPendingOperation()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        var operation = dispatcher.InvokeAsync(static () => { }, cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(operation.Task.IsCanceled).IsTrue();
    }

    /// <summary>Stops timers, aborts delayed work and rejects new work during shutdown.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShutdownCancelsPendingWorkAndTimers()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var sequencer = dispatcher.ToSequencer();
        var ticks = 0;
        var timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        timer.Start();
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        timer.Stop();
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        timer.Start();
        var queued = dispatcher.BeginInvoke(() => ticks++);
        _ = sequencer.Schedule(DelayedState, TimeSpan.FromDays(1), _ => ticks++);
        dispatcher.InvokeShutdown();
        dispatcher.InvokeShutdown();
        dispatcher.Pump();
        await Assert.That(ticks).IsEqualTo(1);
        await Assert.That(timer.IsEnabled).IsFalse();
        await Assert.That(queued.Task.IsCanceled).IsTrue();
        await Assert.That(dispatcher.HasShutdownStarted).IsTrue();
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
        await Assert.That(() => dispatcher.BeginInvoke(static () => { })).Throws<InvalidOperationException>();
    }

    /// <summary>Posts continuations and copies the dispatcher context.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SynchronizationContextPostsOnOwner()
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher);
        var values = new List<int>();
        context.Post(state => values.Add((int)state!), Second);
        context.Send(state => values.Add((int)state!), 1);
        context.CreateCopy().Post(state => values.Add((int)state!), Third);
        dispatcher.Pump();
        await Assert.That(values).IsEquivalentTo([1, Second, Third], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Allows timer callbacks to remove themselves safely.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TimerCanStopDuringTickAndRescheduleInterval()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var ticks = 0;
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        timer.Tick += (_, _) =>
        {
            ticks++;
            timer.Stop();
        };
        timer.Start();
        timer.Interval = TimeSpan.FromSeconds(Third);
        clock.Advance(TimeSpan.FromSeconds(Second));
        dispatcher.Pump();
        var beforeDue = ticks;
        clock.Advance(TimeSpan.FromSeconds(1));
        dispatcher.Pump();
        clock.Advance(TimeSpan.FromSeconds(LaterSeconds));
        dispatcher.Pump();
        await Assert.That(beforeDue).IsEqualTo(0);
        await Assert.That(ticks).IsEqualTo(1);
        await Assert.That(timer.IsEnabled).IsFalse();
    }

    /// <summary>Uses thread-local dispatcher defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultConstructorsShareCurrentDispatcher()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var sameDispatcher = Dispatcher.CurrentDispatcher;
        var context = new DispatcherSynchronizationContext();
        var timer = new DispatcherTimer();
        var priorityTimer = new DispatcherTimer(DispatcherPriority.Normal);
        var posted = false;
        context.Post(_ => posted = true, null);
        timer.Start();
        priorityTimer.Start();
        dispatcher.Pump();
        timer.Stop();
        priorityTimer.Stop();
        await Assert.That(sameDispatcher).IsSameReferenceAs(dispatcher);
        await Assert.That(posted).IsTrue();
        await Assert.That(timer.IsEnabled).IsFalse();
    }

    /// <summary>Rejects restarting timers after shutdown and aborts queued ticks.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TimerShutdownRejectsRestartAndCancelsQueuedTick()
    {
        var dispatcher = new Dispatcher();
        var timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher);
        var ticks = 0;
        timer.Tick += (_, _) => ticks++;
        timer.Start();
        _ = dispatcher.BeginInvoke(timer.Stop, DispatcherPriority.Send);
        dispatcher.Pump();
        dispatcher.InvokeShutdown();
        Exception? restartError = null;
        Exception? intervalError = null;
        try
        {
            timer.Start();
        }
        catch (InvalidOperationException exception)
        {
            restartError = exception;
        }

        try
        {
            timer.Interval = TimeSpan.FromTicks(-1);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            intervalError = exception;
        }

        await Assert.That(ticks).IsEqualTo(0);
        await Assert.That(restartError).IsTypeOf<InvalidOperationException>();
        await Assert.That(intervalError).IsTypeOf<ArgumentOutOfRangeException>();
    }

    /// <summary>Stops pumping after a callback shuts its dispatcher down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShutdownDuringCallbackAbortsRemainingOperations()
    {
        var dispatcher = new Dispatcher();
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        timer.Start();
        _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
        var remaining = dispatcher.BeginInvoke(static () => { });
        dispatcher.Pump();
        await Assert.That(remaining.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(timer.IsEnabled).IsFalse();
    }

    /// <summary>Rejects work from the wrong owner without running callbacks there.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VerifyAccessRejectsWorkerPumpAndSend()
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher);
        var checkAccess = true;
        Exception? pumpError = null;
        Exception? sendError = null;
        var worker = new Thread(() =>
        {
            checkAccess = dispatcher.CheckAccess();
            try
            {
                dispatcher.Pump();
            }
            catch (InvalidOperationException exception)
            {
                pumpError = exception;
            }

            try
            {
                context.Send(static _ => { }, null);
            }
            catch (InvalidOperationException exception)
            {
                sendError = exception;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(checkAccess).IsFalse();
        await Assert.That(pumpError).IsTypeOf<InvalidOperationException>();
        await Assert.That(sendError).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Completes awaitable operations and supports delegate invocation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DelegateAndInvokeOverloadsComplete()
    {
        var dispatcher = new Dispatcher();
        var values = new List<int>();
        var method = new Action<int>(values.Add);
        var invoked = dispatcher.BeginInvoke(method, 1);
        var normal = dispatcher.InvokeAsync(() => values.Add(Second));
        var background = dispatcher.InvokeAsync(() => values.Add(Third), DispatcherPriority.Background);
        var cancelled = dispatcher.InvokeAsync(static () => { }, new CancellationToken(true));
        dispatcher.Pump();
        await normal;
        await Assert.That(values).IsEquivalentTo([1, Second, Third], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(invoked.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(background.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(cancelled.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(dispatcher.Thread).IsNotNull();
    }

    /// <summary>Validates dispatcher, sequencer and context boundaries.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidArgumentsAreRejected()
    {
        var dispatcher = new Dispatcher();
        var sequencer = dispatcher.ToSequencer();
        var context = new DispatcherSynchronizationContext(dispatcher);
        await Assert.That(static () => new Dispatcher(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DispatcherSequencer(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new DispatcherSequencer(dispatcher, InvalidPriority)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => dispatcher.BeginInvoke(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => dispatcher.BeginInvoke((Delegate)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => dispatcher.BeginInvoke(static () => { }, InvalidPriority)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => sequencer.Schedule(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => sequencer.Schedule(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DispatcherTimer(DispatcherPriority.Normal, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new DispatcherTimer(InvalidPriority, dispatcher)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new DispatcherSynchronizationContext(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => context.Post(null!, null)).Throws<ArgumentNullException>();
        await Assert.That(() => context.Send(null!, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Provides an explicitly advanced monotonic clock.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores the elapsed ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch - TimeSpan.FromTicks(_ticks);

        /// <summary>Advances the monotonic clock.</summary>
        /// <param name="duration">The elapsed duration.</param>
        public void Advance(TimeSpan duration) => _ticks += duration.Ticks;
    }
}
