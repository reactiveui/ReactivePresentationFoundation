// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Verifies bounded explicit processing for native modal loops.</summary>
public sealed class DispatcherNativeModalTests
{
    /// <summary>Limits processing to a single queued operation.</summary>
    private const int SingleOperationBudget = 1;

    /// <summary>Permits a failure and its following callback, or two equal-priority callbacks.</summary>
    private const int TwoOperationBudget = 2;

    /// <summary>Bounds isolated dispatcher ownership setup.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(5);

    /// <summary>A native callback failure stops a modal slice before later queued work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeCheckpointFailureLeavesLaterWorkPending()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("native callback failure");
        var failed = false;
        var later = false;
        _ = dispatcher.BeginInvoke(() => failed = true);
        var pending = dispatcher.BeginInvoke(() => later = true);
        void Checkpoint()
        {
            if (!failed)
            {
                return;
            }

            throw expected;
        }

        Exception? observed = null;
        try
        {
            dispatcher.PumpNativeModalSlice(TwoOperationBudget, Checkpoint, default);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var status = pending.Status;
        var beforeResume = later;
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        dispatcher.InvokeShutdown();
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(beforeResume).IsFalse();
        await Assert.That(later).IsTrue();
    }

    /// <summary>Owner cancellation from a checkpoint is observed before the next dequeue.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeCheckpointMayCancelBeforeDequeue()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        var calls = 0;
        var pending = dispatcher.BeginInvoke(() => calls++);
        dispatcher.PumpNativeModalSlice(SingleOperationBudget, () => _ = cancellation.CancelAsync(), cancellation.Token);
        var status = pending.Status;
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        dispatcher.InvokeShutdown();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Frame depth reflects nested dispatcher entry and returns to its previous value afterward.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameDepthTracksNestedFrames()
    {
        var completion = new TaskCompletionSource<(int Before, int Inside, int After)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var before = dispatcher.FrameDepth;
                var inside = -1;
                var frame = new DispatcherFrame();
                _ = dispatcher.BeginInvoke(() =>
                {
                    inside = dispatcher.FrameDepth;
                    frame.Continue = false;
                });
                Dispatcher.PushFrame(frame);
                var after = dispatcher.FrameDepth;
                dispatcher.InvokeShutdown();
                completion.SetResult((before, inside, after));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();

        var result = await completion.Task.WaitAsync(OwnerTimeout);
        await Assert.That(result.Before).IsEqualTo(0);
        await Assert.That(result.Inside).IsEqualTo(1);
        await Assert.That(result.After).IsEqualTo(0);
    }

    /// <summary>Owner closure ends the current slice before another queued operation starts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationStopsNativeModalSliceBetweenOperations()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        var calls = 0;
        _ = dispatcher.BeginInvoke(() =>
        {
            calls++;
            _ = cancellation.CancelAsync();
        });
        var pending = dispatcher.BeginInvoke(() => calls++);

        dispatcher.PumpNativeModalSlice(TwoOperationBudget, cancellation.Token);
        var afterCancelledSlice = calls;
        var statusAfterSlice = pending.Status;
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        dispatcher.InvokeShutdown();

        await Assert.That(afterCancelledSlice).IsEqualTo(1);
        await Assert.That(statusAfterSlice).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(calls).IsEqualTo(TwoOperationBudget);
    }

    /// <summary>An already closed owner does not consume queued dispatcher work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationBeforeNativeModalSliceLeavesWorkPending()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        _ = cancellation.CancelAsync();
        var calls = 0;
        var pending = dispatcher.BeginInvoke(() => calls++);

        dispatcher.PumpNativeModalSlice(SingleOperationBudget, cancellation.Token);
        var statusAfterSlice = pending.Status;
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        dispatcher.InvokeShutdown();

        await Assert.That(statusAfterSlice).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Returns after the requested budget even when callbacks keep the queue nonempty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceSelfPostingCallbackStopsAtBudget()
    {
        const int Budget = 3;
        var dispatcher = new Dispatcher();
        var calls = 0;
        void Requeue()
        {
            calls++;
            _ = dispatcher.BeginInvoke(Requeue);
        }

        _ = dispatcher.BeginInvoke(Requeue);
        dispatcher.PumpNativeModalSlice(Budget);
        var callsAfterSlice = calls;
        dispatcher.InvokeShutdown();
        await Assert.That(callsAfterSlice).IsEqualTo(Budget);
    }

    /// <summary>Processes the highest priority eligible work while retaining FIFO order within a priority.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSlicePriorityQueueLeavesLowerPriorityWorkPending()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<string>();
        var background = dispatcher.BeginInvoke(() => calls.Add("background"), DispatcherPriority.Background);
        _ = dispatcher.BeginInvoke(() => calls.Add("normal-first"), DispatcherPriority.Normal);
        _ = dispatcher.BeginInvoke(() => calls.Add("normal-second"), DispatcherPriority.Normal);
        dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        var backgroundAfterSlice = background.Status;
        dispatcher.Pump();
        dispatcher.InvokeShutdown();
        await Assert.That(backgroundAfterSlice).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(calls).IsEquivalentTo(["normal-first", "normal-second", "background"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Enters explicitly from an active callback while preserving ordinary pump recursion prevention.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceNestedInsidePumpRestoresOuterPumpGuard()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<string>();
        _ = dispatcher.BeginInvoke(() =>
        {
            calls.Add("outer");
            _ = dispatcher.BeginInvoke(() => calls.Add("nested"));
            _ = dispatcher.BeginInvoke(() => calls.Add("remaining"));
            dispatcher.PumpNativeModalSlice(SingleOperationBudget);
            dispatcher.Pump();
            calls.Add("resumed");
        });
        dispatcher.Pump();
        _ = dispatcher.BeginInvoke(() => calls.Add("after"));
        dispatcher.Pump();
        dispatcher.InvokeShutdown();
        await Assert.That(calls).IsEquivalentTo(["outer", "nested", "resumed", "remaining", "after"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Restores ordinary pumping after a legacy callback escapes through the dispatcher exception route.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceUnhandledExceptionRestoresPumpState()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("modal callback");
        Exception? observed = null;
        var after = false;
        var failedOperation = dispatcher.BeginInvoke(() => throw expected);
        _ = dispatcher.BeginInvoke(() => after = true);
        try
        {
            dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var afterException = after;
        dispatcher.Pump();
        dispatcher.InvokeShutdown();
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(afterException).IsFalse();
        await Assert.That(after).IsTrue();
        await Assert.That(failedOperation.Task.Exception?.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>Continues within its budget when the dispatcher handles a legacy callback failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceHandledExceptionContinuesToNextOperation()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("handled modal callback");
        Exception? observed = null;
        var after = false;
        dispatcher.UnhandledException += (_, args) =>
        {
            observed = args.Exception;
            args.Handled = true;
        };
        var failedOperation = dispatcher.BeginInvoke(() => throw expected);
        _ = dispatcher.BeginInvoke(() => after = true);
        dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        dispatcher.InvokeShutdown();
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(after).IsTrue();
        await Assert.That(failedOperation.Task.Exception?.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>Promotes due delayed work and timer ticks before consuming the bounded priority queue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceDueOperationsAndTimerPromotesBeforeDispatch()
    {
        const long DeadlineTicks = 10;
        var clock = new ModalClock();
        var dispatcher = new Dispatcher(clock);
        var calls = new List<string>();
        var cadence = TimeSpan.FromTicks(DeadlineTicks);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = cadence };
        timer.Tick += (_, _) => calls.Add("timer");
        timer.Start();
        _ = dispatcher.Schedule(() => calls.Add("delayed"), DispatcherPriority.Send, cadence.Ticks);
        dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        var callsBeforeDue = calls.Count;
        clock.Advance(cadence);
        dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        timer.Stop();
        dispatcher.InvokeShutdown();
        await Assert.That(callsBeforeDue).IsEqualTo(0);
        await Assert.That(calls).IsEquivalentTo(["delayed", "timer"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Leaves inactive operations queued and returns when no eligible work exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceInactiveOperationDoesNotExecute()
    {
        var dispatcher = new Dispatcher();
        var called = false;
        var operation = dispatcher.BeginInvoke(() => called = true, DispatcherPriority.Inactive);
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        var status = operation.Status;
        dispatcher.InvokeShutdown();
        await Assert.That(called).IsFalse();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Pending);
    }

    /// <summary>Stops dispatch when a callback initiates shutdown and permits harmless subsequent slices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceShutdownStopsDispatchAndReturns()
    {
        var dispatcher = new Dispatcher();
        var called = false;
        _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
        var operation = dispatcher.BeginInvoke(() => called = true);
        dispatcher.PumpNativeModalSlice(TwoOperationBudget);
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        await Assert.That(called).IsFalse();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
    }

    /// <summary>Rejects disabled processing before invoking any queued work and restores processing after the scope.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceDisabledProcessingRejectsEntry()
    {
        var dispatcher = new Dispatcher();
        var called = false;
        Exception? observed = null;
        _ = dispatcher.BeginInvoke(() => called = true);
        using (dispatcher.DisableProcessing())
        {
            try
            {
                dispatcher.PumpNativeModalSlice(SingleOperationBudget);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }
        }

        var calledWhileDisabled = called;
        dispatcher.PumpNativeModalSlice(SingleOperationBudget);
        dispatcher.InvokeShutdown();
        await Assert.That(observed).IsNotNull();
        await Assert.That(calledWhileDisabled).IsFalse();
        await Assert.That(called).IsTrue();
    }

    /// <summary>Requires a positive work budget.</summary>
    /// <param name="maxOperations">The invalid maximum operation count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task PumpNativeModalSliceInvalidBudgetThrows(int maxOperations)
    {
        var dispatcher = new Dispatcher();
        await Assert.That(() =>
        {
            try
            {
                dispatcher.PumpNativeModalSlice(maxOperations);
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        }).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Requires the owner thread even when there is no queued work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpNativeModalSliceForeignThreadThrows()
    {
        Dispatcher? dispatcher = null;
        var owner = new Thread(() =>
        {
            dispatcher = new();
            dispatcher.InvokeShutdown();
        }) { IsBackground = true };
        owner.Start();
        var joined = owner.Join(OwnerTimeout);
        await Assert.That(joined).IsTrue();
        await Assert.That(() => dispatcher!.PumpNativeModalSlice(SingleOperationBudget)).Throws<InvalidOperationException>();
    }

    /// <summary>Advances due work deterministically without real-time waits.</summary>
    private sealed class ModalClock : TimeProvider
    {
        /// <summary>Stores elapsed ticks.</summary>
        private long _timestamp;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _timestamp;

        /// <summary>Advances the monotonic clock by the supplied interval.</summary>
        /// <param name="interval">The elapsed virtual interval.</param>
        internal void Advance(TimeSpan interval) => _timestamp += interval.Ticks;
    }
}
