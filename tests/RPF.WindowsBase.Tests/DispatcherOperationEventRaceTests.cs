// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks actual terminal cutoffs with friend-access latches and bounded public overlap stress.</summary>
public sealed class DispatcherOperationEventRaceTests
{
    /// <summary>The maximum duration of a physical synchronization step.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>The number of independent first-subscription overlap trials.</summary>
    private const int RaceIterations = 64;

    /// <summary>The repeated identity checks performed during each carrier publication.</summary>
    private const int IdentityReads = 32;

    /// <summary>The typed result used by the internal terminal-phase integration control.</summary>
    private const int ExpectedResult = 42;

    /// <summary>The owner and first subscriber participating in each race.</summary>
    private const int BarrierParticipants = 2;

    /// <summary>Late subscription mutations cannot change an already eligible snapshot before TCS settlement.</summary>
    /// <param name="generic">Whether the real operation uses a typed completion source.</param>
    /// <param name="abort">Whether cancellation rather than execution owns the terminal transition.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task TerminalStatusBeforeTaskSettlementFreezesEligibleHandlers(bool generic, bool abort)
    {
        var observation = ObserveTerminalCutoff(generic, abort);
        await Assert.That(observation.EarlyCalls).IsEqualTo(1);
        await Assert.That(observation.LateCalls).IsEqualTo(0);
        await Assert.That(observation.TaskWasPendingAtCutoff).IsTrue();
        await Assert.That(observation.TaskIdentityStable).IsTrue();
        await Assert.That(observation.TaskSettledInsideHandler).IsTrue();
        await Assert.That(observation.CorrectTerminalStatus).IsTrue();
        await Assert.That(observation.WorkerSucceeded).IsTrue();
    }

    /// <summary>A first subscription overlapping actual completion never duplicates delivery or replaces a task.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FirstCarrierPublicationOverlapsCompletionWithoutDuplicateOrTaskReplacement()
    {
        var dispatcher = new Dispatcher();
        var valid = true;
        for (var iteration = 0; iteration < RaceIterations; iteration++)
        {
            valid &= ObservePublicOverlap(dispatcher);
        }

        await Assert.That(valid).IsTrue();
    }

    /// <summary>A subscription completed while the callback is still executing qualifies for exactly one event.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubscriptionBeforeCallbackReleaseAlwaysReceivesOneEvent()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        DispatcherOperation? operation = null;
        Exception? failure = null;
        var calls = 0;
        var worker = new Thread(() =>
        {
            try
            {
                var dispatcher = new Dispatcher();
                operation = dispatcher.InvokeAsync(() =>
                {
                    entered.Set();
                    RequireSignal(release);
                });
                dispatcher.Pump();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        RequireSignal(entered);
        operation!.Completed += (_, _) => Interlocked.Increment(ref calls);
        release.Set();
        var joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A first carrier created after completion keeps the original task and never replays an event.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FirstCarrierAfterTerminalCompletionDoesNotReplay()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => ExpectedResult);
        var original = operation.Task;
        dispatcher.Pump();
        var calls = 0;
        EventHandler handler = (_, _) => calls++;
        operation.Completed += handler;
        operation.Completed -= handler;
        operation.Completed += handler;
        operation.Completed += null;
        operation.Completed -= null;
        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(ReferenceEquals(original, operation.Task)).IsTrue();
        await Assert.That(operation.Result).IsEqualTo(ExpectedResult);
    }

    /// <summary>Runs one actual owner completion concurrently with its first public subscription.</summary>
    /// <param name="dispatcher">The actual owner dispatcher.</param>
    /// <returns>Whether the observed partial order and task identity are valid.</returns>
    private static bool ObservePublicOverlap(Dispatcher dispatcher)
    {
        using var barrier = new Barrier(BarrierParticipants);
        var operation = dispatcher.InvokeAsync(static () => { });
        var original = operation.Task;
        var calls = 0;
        var stable = true;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                if (!barrier.SignalAndWait(TimeSpan.FromSeconds(TimeoutSeconds)))
                {
                    throw new TimeoutException("First subscription barrier timed out.");
                }

                operation.Completed += (_, _) => Interlocked.Increment(ref calls);
                for (var read = 0; read < IdentityReads; read++)
                {
                    stable &= ReferenceEquals(original, operation.Task);
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        var synchronized = barrier.SignalAndWait(TimeSpan.FromSeconds(TimeoutSeconds));
        dispatcher.Pump();
        var joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        return synchronized && joined && failure is null && stable && calls is >= 0 and <= 1 && operation.Task.IsCompletedSuccessfully;
    }

    /// <summary>Latches real internal completion helpers after terminal status but before they settle the original TCS.</summary>
    /// <param name="generic">Whether to use the typed operation subclass.</param>
    /// <param name="abort">Whether cancellation owns the terminal transition.</param>
    /// <returns>The actual cutoff observations.</returns>
    private static CutoffObservation ObserveTerminalCutoff(bool generic, bool abort)
    {
        using var cutoff = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        DispatcherOperation? operation = null;
        Task? original = null;
        Exception? failure = null;
        var early = 0;
        var late = 0;
        var taskReadyInHandler = false;
        EventHandler handler = (_, _) =>
        {
            early++;
            taskReadyInHandler = operation!.Task.IsCompleted && ReferenceEquals(original, operation.Task);
        };
        var worker = new Thread(() =>
        {
            try
            {
                var dispatcher = new Dispatcher();
                operation = generic ? new PausingTypedOperation(dispatcher, cutoff, release) : new PausingOperation(dispatcher, cutoff, release);
                original = operation.Task;
                ChangeSubscription(operation, handler, abort, true);
                if (abort)
                {
                    _ = operation.Abort();
                }
                else
                {
                    _ = operation.Execute();
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        RequireSignal(cutoff);
        var expected = abort ? DispatcherOperationStatus.Aborted : DispatcherOperationStatus.Completed;
        var pending = !operation!.Task.IsCompleted;
        var status = operation.Status == expected;
        ChangeSubscription(operation, handler, abort, false);
        ChangeSubscription(operation, (_, _) => late++, abort, true);
        var sameTask = true;
        for (var read = 0; read < IdentityReads; read++)
        {
            sameTask &= ReferenceEquals(original, operation.Task);
        }

        release.Set();
        var joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        return new(early, late, pending, sameTask, taskReadyInHandler, status, joined && failure is null);
    }

    /// <summary>Mutates the selected public event from the actual observing thread.</summary>
    /// <param name="operation">The real operation.</param>
    /// <param name="handler">The subscriber.</param>
    /// <param name="abort">Whether to use Aborted.</param>
    /// <param name="add">Whether to add rather than remove.</param>
    private static void ChangeSubscription(DispatcherOperation operation, EventHandler handler, bool abort, bool add)
    {
        if (abort && add)
        {
            operation.Aborted += handler;
        }
        else if (abort)
        {
            operation.Aborted -= handler;
        }
        else if (add)
        {
            operation.Completed += handler;
        }
        else
        {
            operation.Completed -= handler;
        }
    }

    /// <summary>Bounds a real physical phase wait without a product test hook.</summary>
    /// <param name="signal">The phase signal.</param>
    private static void RequireSignal(ManualResetEventSlim signal)
    {
        if (signal.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Operation event phase timed out.");
    }

    /// <summary>Records actual status-before-task integration observations.</summary>
    /// <param name="EarlyCalls">The eligible subscriber's calls.</param>
    /// <param name="LateCalls">The late subscriber's calls.</param>
    /// <param name="TaskWasPendingAtCutoff">Whether the latch actually preceded TCS settlement.</param>
    /// <param name="TaskIdentityStable">Whether carrier publication preserved the task.</param>
    /// <param name="TaskSettledInsideHandler">Whether delivery saw the settled original task.</param>
    /// <param name="CorrectTerminalStatus">Whether the expected status was already published.</param>
    /// <param name="WorkerSucceeded">Whether the actual owner finished without error.</param>
    private readonly record struct CutoffObservation(
        int EarlyCalls,
        int LateCalls,
        bool TaskWasPendingAtCutoff,
        bool TaskIdentityStable,
        bool TaskSettledInsideHandler,
        bool CorrectTerminalStatus,
        bool WorkerSucceeded);

    /// <summary>Latches the actual non-generic completion path through existing friend access.</summary>
    /// <param name="dispatcher">The physical owner.</param>
    /// <param name="cutoff">The status-before-task signal.</param>
    /// <param name="release">The task-settlement release.</param>
    private sealed class PausingOperation(Dispatcher dispatcher, ManualResetEventSlim cutoff, ManualResetEventSlim release)
        : DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false)
    {
        /// <inheritdoc/>
        internal override void CompleteResult(object? result)
        {
            cutoff.Set();
            RequireSignal(release);
            base.CompleteResult(result);
        }

        /// <inheritdoc/>
        internal override void CompleteCanceled(CancellationToken cancellationToken)
        {
            cutoff.Set();
            RequireSignal(release);
            base.CompleteCanceled(cancellationToken);
        }
    }

    /// <summary>Latches the real typed completion source without replacing its TCS.</summary>
    /// <param name="dispatcher">The physical owner.</param>
    /// <param name="cutoff">The status-before-task signal.</param>
    /// <param name="release">The task-settlement release.</param>
    private sealed class PausingTypedOperation(Dispatcher dispatcher, ManualResetEventSlim cutoff, ManualResetEventSlim release)
        : DispatcherOperation<int>(dispatcher, static () => ExpectedResult, DispatcherPriority.Normal)
    {
        /// <inheritdoc/>
        internal override void CompleteResult(object? result)
        {
            cutoff.Set();
            RequireSignal(release);
            base.CompleteResult(result);
        }

        /// <inheritdoc/>
        internal override void CompleteCanceled(CancellationToken cancellationToken)
        {
            cutoff.Set();
            RequireSignal(release);
            base.CompleteCanceled(cancellationToken);
        }
    }
}
