// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies canceled and completed operations release callbacks without changing completion or execution races.</summary>
public sealed class DispatcherOperationLifetimeTests
{
    /// <summary>The bounded wait for coordinating a worker with an executing callback.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>The virtual interval used to queue an inactive timer tick.</summary>
    private const int CadenceMilliseconds = 10;

    /// <summary>The failure reported by the deliberately faulting callback.</summary>
    private const string CallbackFailureMessage = "The test callback failed.";

    /// <summary>A retained aborted operation releases its callback target before the dispatcher removes its inactive queue entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbortedInactiveOperationReleasesCallbackAndDrainsQueue()
    {
        var dispatcher = new Dispatcher();
        var state = CreateAbortedInactiveOperation(dispatcher);
        CollectCallbacks();
        var targetAlive = state.Target.TryGetTarget(out _);
        var queuedBeforePump = GetQueueCount(dispatcher);
        dispatcher.Pump();
        var queuedAfterPump = GetQueueCount(dispatcher);
        var canceled = state.Operation.Task.IsCanceled;
        var status = state.Operation.Status;
        var secondAbort = state.Operation.Abort();
        GC.KeepAlive(state.Operation);
        GC.KeepAlive(dispatcher);
        await Assert.That(state.Aborted).IsTrue();
        await Assert.That(targetAlive).IsFalse();
        await Assert.That(queuedBeforePump).IsEqualTo(1);
        await Assert.That(queuedAfterPump).IsEqualTo(0);
        await Assert.That(canceled).IsTrue();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(secondAbort).IsFalse();
    }

    /// <summary>Stopping a due inactive timer releases the timer and its Tick subscriber while the live dispatcher still retains the canceled operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoppedInactiveTimerReleasesQueuedTickSubscriber()
    {
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        var state = CreateStoppedInactiveTimer(dispatcher, clock);
        CollectCallbacks();
        var timerAlive = state.Timer.TryGetTarget(out _);
        var subscriberAlive = state.Subscriber.TryGetTarget(out _);
        var queuedBeforePump = GetQueueCount(dispatcher);
        dispatcher.Pump();
        var queuedAfterPump = GetQueueCount(dispatcher);
        GC.KeepAlive(dispatcher);
        await Assert.That(timerAlive).IsFalse();
        await Assert.That(subscriberAlive).IsFalse();
        await Assert.That(queuedBeforePump).IsEqualTo(1);
        await Assert.That(queuedAfterPump).IsEqualTo(0);
    }

    /// <summary>Retaining a completed or faulted operation preserves its task outcome without retaining its callback target.</summary>
    /// <param name="fault">Whether the callback deliberately throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletedOperationReleasesCallbackAndPreservesOutcome(bool fault)
    {
        var dispatcher = new Dispatcher();
        var state = CreateCompletedOperation(dispatcher, fault);
        CollectCallbacks();
        var targetAlive = state.Target.TryGetTarget(out _);
        var status = state.Operation.Status;
        var completedSuccessfully = state.Operation.Task.IsCompletedSuccessfully;
        var faulted = state.Operation.Task.IsFaulted;
        var failure = state.Operation.Task.Exception?.InnerException;
        var aborted = state.Operation.Abort();
        GC.KeepAlive(state.Operation);
        await Assert.That(targetAlive).IsFalse();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(state.Calls).IsEqualTo(1);
        await Assert.That(completedSuccessfully).IsEqualTo(!fault);
        await Assert.That(faulted).IsEqualTo(fault);
        await Assert.That(aborted).IsFalse();
        if (!fault)
        {
            return;
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(CallbackFailureMessage);
    }

    /// <summary>Aborting from a worker after execution begins cannot steal the callback or cancel its successful task.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkerAbortCannotClaimAnExecutingCallback()
    {
        bool aborted;
        int calls;
        Exception? failure;
        DispatcherOperation operation;
        using (var entered = new ManualResetEventSlim())
        using (var released = new ManualResetEventSlim())
        {
            var dispatcher = new Dispatcher();
            var observedAbort = true;
            var observedCalls = 0;
            Exception? observedFailure = null;
            operation = dispatcher.BeginInvoke(() =>
            {
                entered.Set();
                if (!released.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
                {
                    throw new TimeoutException("The worker did not release the executing callback.");
                }

                observedCalls++;
            });
            var worker = new Thread(() =>
            {
                try
                {
                    if (!entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
                    {
                        throw new TimeoutException("The dispatcher did not enter the callback.");
                    }

                    observedAbort = operation.Abort();
                }
                catch (Exception error)
                {
                    observedFailure = error;
                }
                finally
                {
                    released.Set();
                }
            }) { IsBackground = true };
            worker.Start();
            dispatcher.Pump();
            if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("The worker abort scenario did not complete.");
            }

            aborted = observedAbort;
            calls = observedCalls;
            failure = observedFailure;
        }

        await Assert.That(failure).IsNull();
        await Assert.That(aborted).IsFalse();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Cancellation winning before pumping releases the pending callback without running it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkerCancellationClaimsPendingCallbackExactlyOnce()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        using var cancellation = new CancellationTokenSource();
        var operation = dispatcher.InvokeAsync(() => calls++, DispatcherPriority.Normal, cancellation.Token);
        var worker = new Thread(cancellation.Cancel) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The worker cancellation scenario did not complete.");
        }

        dispatcher.Pump();
        var repeatedAbort = operation.Abort();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(repeatedAbort).IsFalse();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(operation.Task.IsCanceled).IsTrue();
    }

    /// <summary>Collects callback targets after their allocation method has returned.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies callback lifetime while operations and dispatcher queues remain live.")]
    internal static void CollectCallbacks()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Creates and cancels an inactive operation outside the collecting method's local lifetimes.</summary>
    /// <param name="dispatcher">The live dispatcher retaining the operation entry.</param>
    /// <returns>The retained operation and a weak callback target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (DispatcherOperation Operation, WeakReference<CallbackTarget> Target, bool Aborted) CreateAbortedInactiveOperation(Dispatcher dispatcher)
    {
        var target = new CallbackTarget(false);
        var operation = dispatcher.BeginInvoke(target.Invoke, DispatcherPriority.Inactive);
        var aborted = operation.Abort();
        return (operation, new(target), aborted);
    }

    /// <summary>Queues an inactive tick and stops its timer outside the collecting method's local lifetimes.</summary>
    /// <param name="dispatcher">The live dispatcher retaining the canceled tick entry.</param>
    /// <param name="clock">The manually advanced monotonic clock.</param>
    /// <returns>The timer and Tick target observed weakly.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<DispatcherTimer> Timer, WeakReference<CallbackTarget> Subscriber) CreateStoppedInactiveTimer(Dispatcher dispatcher, ManualClock clock)
    {
        var subscriber = new CallbackTarget(false);
        var timer = new DispatcherTimer(DispatcherPriority.Inactive, dispatcher) { Interval = TimeSpan.FromMilliseconds(CadenceMilliseconds) };
        timer.Tick += subscriber.OnTick;
        timer.Start();
        clock.Advance(CadenceMilliseconds);
        dispatcher.Pump();
        timer.Stop();
        return (new(timer), new(subscriber));
    }

    /// <summary>Executes a callback outside the collecting method's local lifetimes.</summary>
    /// <param name="dispatcher">The callback dispatcher.</param>
    /// <param name="fault">Whether the callback throws.</param>
    /// <returns>The retained completed operation and weak callback target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (DispatcherOperation Operation, WeakReference<CallbackTarget> Target, int Calls) CreateCompletedOperation(Dispatcher dispatcher, bool fault)
    {
        var target = new CallbackTarget(fault);
        var operation = dispatcher.InvokeAsync(target.Invoke);
        dispatcher.Pump();
        return (operation, new(target), target.Calls);
    }

    /// <summary>Reads queue occupancy to distinguish callback release from operation dequeue.</summary>
    /// <param name="dispatcher">The dispatcher retaining pending entries.</param>
    /// <returns>The number of queued operations.</returns>
    private static int GetQueueCount(Dispatcher dispatcher) =>
        ((PriorityQueue<DispatcherOperation, (int Priority, long Sequence)>)typeof(Dispatcher).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dispatcher)!).Count;

    /// <summary>Provides a callback owner whose lifetime must end independently of a retained operation.</summary>
    /// <param name="fault">Whether invocation deliberately throws.</param>
    private sealed class CallbackTarget(bool fault)
    {
        /// <summary>Stores how often the callback ran.</summary>
        private int _calls;

        /// <summary>Gets how often the callback ran before its owner was released.</summary>
        internal int Calls => _calls;

        /// <summary>Records invocation and optionally reports the expected task failure.</summary>
        internal void Invoke()
        {
            _calls++;
            if (!fault)
            {
                return;
            }

            throw new InvalidOperationException(CallbackFailureMessage);
        }

        /// <summary>Receives a queued inactive timer tick.</summary>
        /// <param name="sender">The timer source.</param>
        /// <param name="args">The tick notification.</param>
        internal void OnTick(object? sender, EventArgs args) => Invoke();
    }

    /// <summary>Provides monotonic timestamps for queuing an inactive timer tick.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed virtual ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances the virtual monotonic clock.</summary>
        /// <param name="milliseconds">The virtual elapsed interval.</param>
        internal void Advance(int milliseconds) => _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }
}
