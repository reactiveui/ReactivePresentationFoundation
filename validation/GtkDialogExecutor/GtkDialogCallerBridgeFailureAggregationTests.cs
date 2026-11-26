// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Bridge = Microsoft.Win32.GtkDialogCallerBridge;
using DrainLoop = Microsoft.Win32.GtkDialogDrainLoop;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks independent failures while an ordinary dispatcher owns a callback.</summary>
public sealed class GtkDialogCallerBridgeFailureAggregationTests
{
    /// <summary>The failure count without a drain failure.</summary>
    private const int PairCount = 2;

    /// <summary>The failure count when draining also fails.</summary>
    private const int TripleCount = 3;

    /// <summary>The bounded deadline for each cross-thread exchange.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Wait, drain and callback failures survive until callback ownership is released.</summary>
    /// <param name="failDrain">Whether draining also reports a failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task WaitFailureRetainsConcurrentCallbackFailure(bool failDrain) => CheckFailures(false, failDrain);

    /// <summary>A publication observer failure retains a concurrently admitted callback failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task PublicationFailureRetainsAdmittedCallbackFailure() => CheckFailures(true, false);

    /// <summary>Exercises failure aggregation without a native GTK dependency.</summary>
    /// <param name="failPublication">Whether publication throws after callback admission.</param>
    /// <param name="failDrain">Whether the drain reports an additional failure.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckFailures(bool failPublication, bool failDrain)
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var exchangeFailure = new InvalidOperationException("exchange failed");
        var callbackFailure = new InvalidOperationException("callback failed");
        var drainFailure = new InvalidOperationException("drain failed");
        var counts = new Counters();
        DispatcherHookEventHandler publicationHook = (_, _) =>
        {
            if (!entered.Wait(Timeout))
            {
                throw new TimeoutException("The callback was not admitted before publication failed.");
            }

            throw exchangeFailure;
        };
        if (failPublication)
        {
            caller.Dispatcher.Hooks.OperationPosted += publicationHook;
        }

        Task<bool>? operation = null;
        try
        {
            operation = worker.InvokeAsync(() => RunBridge(
                caller.Dispatcher,
                (entered, release, draining),
                failDrain,
                (exchangeFailure, callbackFailure, drainFailure),
                counts));
            await draining.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            await Assert.That(counts.WorkerCleanup).IsEqualTo(0);
            release.Set();
            AggregateException? observed = null;
            try
            {
                _ = await operation.WaitAsync(Timeout);
            }
            catch (AggregateException exception)
            {
                observed = exception;
            }

            await ValidateFailures(observed, failDrain, (exchangeFailure, callbackFailure, drainFailure), counts);
        }
        finally
        {
            release.Set();
            caller.Dispatcher.Hooks.OperationPosted -= publicationHook;
            if (operation is not null)
            {
                // Observe completion before disposing synchronization owned by either thread.
                await ObserveCompletion(operation);
            }

            caller.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
            await caller.Stopped.WaitAsync(Timeout);
        }
    }

    /// <summary>Runs a failing callback while retaining worker cleanup ownership.</summary>
    /// <param name="caller">The application dispatcher.</param>
    /// <param name="signals">The admission, release and drain signals.</param>
    /// <param name="failDrain">Whether draining reports an additional failure.</param>
    /// <param name="injected">The independent exception objects.</param>
    /// <param name="counts">The observed callback and cleanup counters.</param>
    /// <returns>The bridge completion result.</returns>
    private static bool RunBridge(
        Dispatcher caller,
        (ManualResetEventSlim Entered, ManualResetEventSlim Release, TaskCompletionSource Draining) signals,
        bool failDrain,
        (Exception Exchange, Exception Callback, Exception Drain) injected,
        Counters counts)
    {
        var bridge = new Bridge(
            caller,
            static () => false,
            _ =>
            {
                if (!signals.Entered.Wait(Timeout))
                {
                    throw new TimeoutException("The callback was not admitted before waiting failed.");
                }

                throw injected.Exchange;
            },
            completed =>
            {
                _ = signals.Draining.TrySetResult();
                DrainLoop.Run(completed, static () => { });
                if (!failDrain)
                {
                    return;
                }

                throw injected.Drain;
            });
        try
        {
            return bridge.TryInvoke<int>(
                () =>
                {
                    counts.RecordCall();
                    signals.Entered.Set();
                    try
                    {
                        if (!signals.Release.Wait(Timeout))
                        {
                            throw new TimeoutException("The test did not release the admitted callback.");
                        }

                        throw injected.Callback;
                    }
                    finally
                    {
                        counts.RecordCallbackCleanup();
                    }
                },
                out _);
        }
        finally
        {
            counts.RecordWorkerCleanup();
        }
    }

    /// <summary>Checks identity-preserving failures and exactly-once cleanup.</summary>
    /// <param name="observed">The worker aggregate.</param>
    /// <param name="failDrain">Whether the drain failed.</param>
    /// <param name="injected">The independent injected failures.</param>
    /// <param name="counts">The completed callback counters.</param>
    /// <returns>The assertions.</returns>
    private static async Task ValidateFailures(
        AggregateException? observed,
        bool failDrain,
        (Exception Exchange, Exception Callback, Exception Drain) injected,
        Counters counts)
    {
        await Assert.That(observed).IsNotNull();
        var failures = observed!.Flatten().InnerExceptions;
        await Assert.That(failures.Count).IsEqualTo(failDrain ? TripleCount : PairCount);
        await Assert.That(CountReferences(failures, injected.Exchange)).IsEqualTo(1);
        await Assert.That(CountReferences(failures, injected.Callback)).IsEqualTo(1);
        if (failDrain)
        {
            await Assert.That(CountReferences(failures, injected.Drain)).IsEqualTo(1);
        }

        await Assert.That(counts.Calls).IsEqualTo(1);
        await Assert.That(counts.CallbackCleanup).IsEqualTo(1);
        await Assert.That(counts.WorkerCleanup).IsEqualTo(1);
        await Assert.That(counts.CallbackCleanedBeforeWorker).IsTrue();
    }

    /// <summary>Counts the exact injected exception objects without creating a query.</summary>
    /// <param name="failures">The flattened aggregate.</param>
    /// <param name="expected">The injected exception.</param>
    /// <returns>The number of identical references.</returns>
    private static int CountReferences(IReadOnlyList<Exception> failures, Exception expected)
    {
        var count = 0;
        foreach (var failure in failures)
        {
            if (ReferenceEquals(failure, expected))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Observes the already inspected outcome while canceling the wait timer on completion.</summary>
    /// <param name="operation">The worker operation.</param>
    /// <returns>The bounded completion observation.</returns>
    private static async Task ObserveCompletion(Task operation)
    {
        try
        {
            await operation.WaitAsync(Timeout);
        }
        catch (Exception) when (operation.IsCompleted)
        {
            // The test assertions already inspect this worker failure.
        }
    }

    /// <summary>Starts an independent caller dispatcher with an observable lifetime.</summary>
    /// <returns>The caller dispatcher and its shutdown task.</returns>
    private static Task<(Dispatcher Dispatcher, Task Stopped)> StartCaller()
    {
        var ready = new TaskCompletionSource<(Dispatcher, Task)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                _ = ready.TrySetResult((Dispatcher.CurrentDispatcher, stopped.Task));
                Dispatcher.Run();
                _ = stopped.TrySetResult();
            }
            catch (Exception exception)
            {
                _ = ready.TrySetException(exception);
                _ = stopped.TrySetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return ready.Task;
    }

    /// <summary>Publishes caller and worker cleanup observations across independent threads.</summary>
    private sealed class Counters
    {
        /// <summary>The callback admission count.</summary>
        private int _calls;

        /// <summary>The callback cleanup count.</summary>
        private int _callbackCleanup;

        /// <summary>The worker cleanup count.</summary>
        private int _workerCleanup;

        /// <summary>Whether callback cleanup had finished before worker cleanup.</summary>
        private bool _callbackCleanedBeforeWorker;

        /// <summary>Gets the callback admission count.</summary>
        internal int Calls => Volatile.Read(ref _calls);

        /// <summary>Gets the callback cleanup count.</summary>
        internal int CallbackCleanup => Volatile.Read(ref _callbackCleanup);

        /// <summary>Gets the worker cleanup count.</summary>
        internal int WorkerCleanup => Volatile.Read(ref _workerCleanup);

        /// <summary>Gets whether callback cleanup preceded worker cleanup.</summary>
        internal bool CallbackCleanedBeforeWorker => _callbackCleanedBeforeWorker;

        /// <summary>Records one caller callback.</summary>
        internal void RecordCall() => _ = Interlocked.Increment(ref _calls);

        /// <summary>Records one completed caller cleanup.</summary>
        internal void RecordCallbackCleanup() => _ = Interlocked.Increment(ref _callbackCleanup);

        /// <summary>Records the worker's independent cleanup boundary.</summary>
        internal void RecordWorkerCleanup()
        {
            _callbackCleanedBeforeWorker = CallbackCleanup == 1;
            _ = Interlocked.Increment(ref _workerCleanup);
        }
    }
}
