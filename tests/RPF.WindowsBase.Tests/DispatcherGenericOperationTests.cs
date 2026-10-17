// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks typed results against the real owner queue, cancellation, and synchronous pumping.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1313", Justification = "These scenarios deliberately exercise synchronous cancellation callback and publication semantics.")]
public sealed class DispatcherGenericOperationTests
{
    /// <summary>The value returned by the basic callback.</summary>
    private const int ExpectedValue = 42;

    /// <summary>The value returned by nested work.</summary>
    private const int NestedValue = 7;

    /// <summary>The result canceled before completion.</summary>
    private const int CancellationValue = 5;

    /// <summary>The bound on worker synchronization.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>The short finite timeout.</summary>
    private const int TimeoutMilliseconds = 10;

    /// <summary>The upper elapsed bound on a short wait.</summary>
    private const int TimeoutUpperBoundSeconds = 2;

    /// <summary>The result after a timed-out inactive wait.</summary>
    private const int SecondValue = 2;

    /// <summary>A negative duration that is not infinite.</summary>
    private const int InvalidTimeoutMilliseconds = -2;

    /// <summary>The value completed with a maximum timeout.</summary>
    private const int MaximumTimeoutValue = 3;

    /// <summary>The result observed by a foreign waiter.</summary>
    private const int ForeignValue = 9;

    /// <summary>The result discarded by shutdown.</summary>
    private const int ShutdownValue = 11;

    /// <summary>The result rejected after shutdown.</summary>
    private const int RejectedValue = 12;

    /// <summary>The continuation publication test result.</summary>
    private const int ContinuationValue = 23;

    /// <summary>The number of opportunities to expose publication races.</summary>
    private const int RaceIterations = 1000;

    /// <summary>The result preserved after execution wins cancellation.</summary>
    private const int ExecutingValue = 29;

    /// <summary>The value of a callback with a retained token source.</summary>
    private const int RegisteredValue = 31;

    /// <summary>Matches the literal values embedded into unchanged WPF callers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OperationStatusValuesMatchWpfMetadata()
    {
        var pending = (int)Enum.Parse<DispatcherOperationStatus>(nameof(DispatcherOperationStatus.Pending));
        var aborted = (int)Enum.Parse<DispatcherOperationStatus>(nameof(DispatcherOperationStatus.Aborted));
        var completed = (int)Enum.Parse<DispatcherOperationStatus>(nameof(DispatcherOperationStatus.Completed));
        var executing = (int)Enum.Parse<DispatcherOperationStatus>(nameof(DispatcherOperationStatus.Executing));
        await Assert.That(pending).IsEqualTo(0);
        await Assert.That(aborted).IsEqualTo(1);
        await Assert.That(completed).IsEqualTo(SecondValue);
        await Assert.That(executing).IsEqualTo(MaximumTimeoutValue);
    }

    /// <summary>Checks value results, one task through both API views, and pending owner result pumping.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PendingOwnerResultPumpsAndSharesTypedTask()
    {
        var dispatcher = new Dispatcher();
        var callbackThread = 0;
        var operation = dispatcher.InvokeAsync(() =>
        {
            callbackThread = Environment.CurrentManagedThreadId;
            return ExpectedValue;
        });
        DispatcherOperation untyped = operation;
        var result = operation.Result;
        await Assert.That(result).IsEqualTo(ExpectedValue);
        await Assert.That(operation.GetAwaiter().GetResult()).IsEqualTo(ExpectedValue);
        await Assert.That(ReferenceEquals(operation.Task, untyped.Task)).IsTrue();
        await Assert.That(ReferenceEquals(operation.Dispatcher, dispatcher)).IsTrue();
        await Assert.That(callbackThread).IsEqualTo(dispatcher.Thread.ManagedThreadId);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Preserves references and null without substituting a default result.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReferenceAndNullResultsArePreserved()
    {
        var dispatcher = new Dispatcher();
        var expected = new object();
        var reference = dispatcher.InvokeAsync(() => expected);
        var absent = dispatcher.InvokeAsync<object?>(static () => null);
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(reference.Result, expected)).IsTrue();
        await Assert.That(absent.Result).IsNull();
    }

    /// <summary>Nested synchronous result dispatch preserves outer pumping and priority/FIFO ordering.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedResultRestoresOuterPumpAndPriorityOrder()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<string>();
        _ = dispatcher.BeginInvoke(
            () =>
            {
                calls.Add("outer-enter");
                var inner = dispatcher.InvokeAsync(
                    () =>
                    {
                        calls.Add("inner");
                        return NestedValue;
                    },
                    DispatcherPriority.Background);
                _ = dispatcher.InvokeAsync(() => calls.Add("normal-first"));
                _ = dispatcher.BeginInvoke(() => calls.Add("normal-second"));
                if (inner.Result != NestedValue)
                {
                    throw new InvalidOperationException("The nested callback lost its result.");
                }

                calls.Add("outer-exit");
            },
            DispatcherPriority.Send);
        _ = dispatcher.BeginInvoke(() => calls.Add("tail"), DispatcherPriority.SystemIdle);
        dispatcher.Pump();
        await Assert.That(calls).IsEquivalentTo(["outer-enter", "normal-first", "normal-second", "inner", "outer-exit", "tail"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Faulted generic work reports completion and preserves the original exception without legacy dispatch.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FaultIsTaskOnlyAndWaitReturnsStatus()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("typed failure");
        var legacyCalls = 0;
        dispatcher.UnhandledException += (_, _) => legacyCalls++;
        var operation = dispatcher.InvokeAsync<int>(() => throw expected);
        var status = operation.Wait();
        Exception? observed = null;
        try
        {
            _ = operation.Result;
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(ReferenceEquals(expected, observed)).IsTrue();
        await Assert.That(operation.Task.IsFaulted).IsTrue();
        await Assert.That(legacyCalls).IsEqualTo(0);
    }

    /// <summary>An unrelated legacy failure escapes a nested wait without leaving the dispatcher stuck pumping.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WaitRestoresPumpWhenUnrelatedLegacyCallbackThrows()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => NestedValue, DispatcherPriority.Background);
        var expected = new InvalidOperationException("unrelated legacy failure");
        var legacy = dispatcher.BeginInvoke(() => throw expected, DispatcherPriority.Send);
        Exception? observed = null;
        try
        {
            _ = operation.Wait();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var statusAfterFailure = operation.Status;
        _ = legacy.Task.Exception;
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        await Assert.That(statusAfterFailure).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(operation.Result).IsEqualTo(NestedValue);
    }

    /// <summary>Already canceled tokens abort both overload families before publication to the runnable queue.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreCanceledTokensPreventActionAndFunctionExecution()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var calls = 0;
        var action = dispatcher.InvokeAsync((Action)(() => calls++), DispatcherPriority.Send, cancellation.Token);
        var function = dispatcher.InvokeAsync(() => ++calls, DispatcherPriority.Send, cancellation.Token);
        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(action.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(function.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(action.Task.IsCanceled).IsTrue();
        await Assert.That(function.Task.IsCanceled).IsTrue();
        await Assert.That(() => function.Result).Throws<TaskCanceledException>();
    }

    /// <summary>Both operation families preserve the token that canceled admission or pending work.</summary>
    /// <param name="preCanceled">Whether cancellation happens before admission.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationPreservesSuppliedToken(bool preCanceled)
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        if (preCanceled)
        {
            cancellation.Cancel();
        }

        var action = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Normal, cancellation.Token);
        var function = dispatcher.InvokeAsync(static () => CancellationValue, DispatcherPriority.Normal, cancellation.Token);
        cancellation.Cancel();
        dispatcher.Pump();
        var actionToken = GetCanceledToken(action.Task);
        var functionToken = GetCanceledToken(function.Task);
        await Assert.That(actionToken).IsEqualTo(cancellation.Token);
        await Assert.That(functionToken).IsEqualTo(cancellation.Token);
    }

    /// <summary>An executing operation rejects same-owner waiting rather than blocking itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExecutingOwnerCannotWaitForItself()
    {
        var dispatcher = new Dispatcher();
        DispatcherOperation<int>? operation = null;
        Exception? observed = null;
        operation = dispatcher.InvokeAsync(() =>
        {
            try
            {
                _ = operation!.Wait();
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            return 1;
        });
        dispatcher.Pump();
        await Assert.That(observed).IsTypeOf<InvalidOperationException>();
        await Assert.That(operation.Result).IsEqualTo(1);
    }

    /// <summary>Timeouts use actual elapsed time even when the timer clock never advances.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InactiveWaitUsesRealTimeoutAndRestoresPump()
    {
        var dispatcher = new Dispatcher(new FrozenClock());
        var inactive = dispatcher.InvokeAsync(static () => 1, DispatcherPriority.Inactive);
        var started = Stopwatch.GetTimestamp();
        var status = inactive.Wait(TimeSpan.FromMilliseconds(TimeoutMilliseconds));
        var elapsed = Stopwatch.GetElapsedTime(started);
        var runnable = dispatcher.InvokeAsync(static () => SecondValue);
        var zero = runnable.Wait(TimeSpan.Zero);
        dispatcher.Pump();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(zero).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(elapsed < TimeSpan.FromSeconds(TimeoutUpperBoundSeconds)).IsTrue();
        await Assert.That(runnable.Result).IsEqualTo(SecondValue);
        _ = inactive.Abort();
    }

    /// <summary>Timeout validation avoids overflow and rejects every negative duration except infinite.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WaitValidatesNegativeAndAcceptsMaximumTimeout()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => MaximumTimeoutValue);
        var status = operation.Wait(TimeSpan.MaxValue);
        await Assert.That(() => operation.Wait(TimeSpan.FromTicks(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => operation.Wait(TimeSpan.FromMilliseconds(InvalidTimeoutMilliseconds))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>A foreign waiter never executes owner callbacks and sees a terminal state once awakened.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForeignWaitDoesNotPumpOwnerAndObservesFinalStatus()
    {
        var dispatcher = new Dispatcher();
        var callbackThread = 0;
        var operation = dispatcher.InvokeAsync(() =>
        {
            callbackThread = Environment.CurrentManagedThreadId;
            return ForeignValue;
        });
        var status = DispatcherOperationStatus.Pending;
        using var entered = new ManualResetEventSlim();
        var worker = new Thread(() =>
        {
            entered.Set();
            status = operation.Wait(TimeSpan.MaxValue);
        }) { IsBackground = true };
        worker.Start();
        if (!entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The foreign waiter did not enter.");
        }

        var pendingBeforePump = operation.Status;
        dispatcher.Pump();
        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The foreign waiter was not released.");
        }

        await Assert.That(pendingBeforePump).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(callbackThread).IsEqualTo(dispatcher.Thread.ManagedThreadId);
    }

    /// <summary>Shutdown cancels typed pending callbacks without producing a successful default result.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShutdownCancelsTypedWork()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => ShutdownValue);
        dispatcher.InvokeShutdown();
        await Assert.That(operation.Wait()).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(operation.Task.IsCanceled).IsTrue();
        await Assert.That(() => operation.Result).Throws<TaskCanceledException>();
        var rejectedRan = false;

        // WPF Dispatcher.InvokeAsyncImpl returns an aborted operation when shutdown has finished.
        var rejectedAction = dispatcher.InvokeAsync((Action)(() => rejectedRan = true));
        var rejectedFunction = dispatcher.InvokeAsync(() =>
        {
            rejectedRan = true;
            return RejectedValue;
        });
        await Assert.That(rejectedAction.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(rejectedFunction.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(rejectedAction.Task.IsCanceled).IsTrue();
        await Assert.That(rejectedFunction.Task.IsCanceled).IsTrue();
        await Assert.That(() => rejectedFunction.Result).Throws<TaskCanceledException>();
        await Assert.That(rejectedRan).IsFalse();
    }

    /// <summary>Completion continuations always see the final state, including task-only callback failures.</summary>
    /// <param name="fault">Whether the callback faults.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TaskContinuationsObserveCompletedStatus(bool fault)
    {
        var dispatcher = new Dispatcher();
        var continuations = new Task<DispatcherOperationStatus>[RaceIterations];
        for (var index = 0; index < continuations.Length; index++)
        {
            var operation = dispatcher.InvokeAsync(() => fault ? throw new InvalidOperationException("continuation failure") : ContinuationValue);
            continuations[index] = operation.Task.ContinueWith(
                static (task, state) =>
                {
                    _ = task.Exception;
                    return ((DispatcherOperation)state!).Status;
                },
                operation,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        dispatcher.Pump();
        var states = await Task.WhenAll(continuations).WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(Array.TrueForAll(states, static state => state == DispatcherOperationStatus.Completed)).IsTrue();
    }

    /// <summary>A foreign waiter is awakened by abort without executing queued user callbacks.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForeignWaitWakesOnAbortWithoutRunningCallback()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        var operation = dispatcher.InvokeAsync(() => ++calls, DispatcherPriority.Inactive);
        var status = DispatcherOperationStatus.Pending;
        var worker = new Thread(() => status = operation.Wait(TimeSpan.FromSeconds(TimeoutSeconds))) { IsBackground = true };
        worker.Start();
        _ = operation.Abort();
        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Abort did not release the foreign waiter.");
        }

        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Concurrent owner pumping cannot execute operations submitted with already canceled tokens.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreCanceledAdmissionCannotRaceOwnerPump()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var calls = 0;
        var worker = new Thread(() =>
        {
            for (var index = 0; index < RaceIterations; index++)
            {
                _ = dispatcher.InvokeAsync(() => Interlocked.Increment(ref calls), DispatcherPriority.Normal, cancellation.Token);
                _ = dispatcher.InvokeAsync((Action)(() => Interlocked.Increment(ref calls)), DispatcherPriority.Normal, cancellation.Token);
            }
        }) { IsBackground = true };
        worker.Start();
        var started = Stopwatch.GetTimestamp();
        while (worker.IsAlive && Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(TimeoutSeconds))
        {
            dispatcher.Pump();
        }

        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The canceled-operation producer did not finish.");
        }

        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Cancellation cannot claim a generic callback after the owner enters it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationCannotClaimExecutingFunction()
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        using var entered = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        var operation = dispatcher.InvokeAsync(
            () =>
            {
                entered.Set();
                if (!released.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
                {
                    throw new TimeoutException("The cancellation worker did not release the callback.");
                }

                return ExecutingValue;
            },
            DispatcherPriority.Normal,
            cancellation.Token);
        var worker = new Thread(() =>
        {
            if (entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                cancellation.Cancel();
            }

            released.Set();
        }) { IsBackground = true };
        worker.Start();
        dispatcher.Pump();
        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The cancellation worker did not finish.");
        }

        await Assert.That(operation.Result).IsEqualTo(ExecutingValue);
        await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Completed and canceled typed operations release callback owners while the operation stays live.</summary>
    /// <param name="abort">Whether cancellation claims the callback.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypedOperationReleasesCallbackOwner(bool abort)
    {
        var dispatcher = new Dispatcher();
        var state = CreateRetainedOperation(dispatcher, abort);
        CollectOwners();
        var alive = state.Owner.TryGetTarget(out _);
        GC.KeepAlive(state.Operation);
        GC.KeepAlive(dispatcher);
        await Assert.That(alive).IsFalse();
    }

    /// <summary>A retained cancellation source does not keep terminal operations alive after dequeue.</summary>
    /// <param name="abort">Whether cancellation wins before execution.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TerminalOperationUnregistersFromRetainedSource(bool abort)
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        var operation = CreateRegisteredOperation(dispatcher, cancellation, abort);
        CollectOwners();
        var alive = operation.TryGetTarget(out _);
        GC.KeepAlive(cancellation);
        GC.KeepAlive(dispatcher);
        await Assert.That(alive).IsFalse();
    }

    /// <summary>A retained completed operation does not keep its unused cancellation source alive.</summary>
    /// <param name="generic">Whether the callback returns a typed result.</param>
    /// <param name="fault">Whether it completes with an ordinary callback failure.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RetainedTerminalOperationReleasesCancellationSource(bool generic, bool fault)
    {
        var dispatcher = new Dispatcher();
        var state = CreateOperationWithWeakSource(dispatcher, generic, fault);
        CollectOwners();
        var alive = state.Source.TryGetTarget(out _);
        GC.KeepAlive(state.Operation);
        GC.KeepAlive(dispatcher);
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Creates an undisposed cancellation source held only by the operation's registration.</summary>
    /// <param name="dispatcher">The live dispatcher.</param>
    /// <param name="generic">Whether to queue a typed callback.</param>
    /// <param name="fault">Whether the callback faults.</param>
    /// <returns>The retained terminal operation and weak cancellation source.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (DispatcherOperation Operation, WeakReference<CancellationTokenSource> Source) CreateOperationWithWeakSource(Dispatcher dispatcher, bool generic, bool fault)
    {
        var source = new CancellationTokenSource();
        DispatcherOperation operation;
        if (generic)
        {
            Func<int> callback = fault ? static () => throw new InvalidOperationException("retained source failure") : static () => RegisteredValue;
            operation = dispatcher.InvokeAsync(callback, DispatcherPriority.Normal, source.Token);
        }
        else
        {
            Action callback = fault ? static () => throw new InvalidOperationException("retained source failure") : static () => { };
            operation = dispatcher.InvokeAsync(callback, DispatcherPriority.Normal, source.Token);
        }

        dispatcher.Pump();
        _ = operation.Task.Exception;
        return (operation, new(source));
    }

    /// <summary>Completes a cancellable operation outside the collector's local lifetime.</summary>
    /// <param name="dispatcher">The live dispatcher.</param>
    /// <param name="cancellation">The retained token source.</param>
    /// <param name="abort">Whether to cancel before execution.</param>
    /// <returns>The weak operation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<DispatcherOperation<int>> CreateRegisteredOperation(Dispatcher dispatcher, CancellationTokenSource cancellation, bool abort)
    {
        var operation = dispatcher.InvokeAsync(static () => RegisteredValue, DispatcherPriority.Normal, cancellation.Token);
        if (abort)
        {
            cancellation.Cancel();
        }

        dispatcher.Pump();
        return new(operation);
    }

    /// <summary>Allocates the callback owner outside the collection test's local lifetime.</summary>
    /// <param name="dispatcher">The live dispatcher.</param>
    /// <param name="abort">Whether to cancel before execution.</param>
    /// <returns>The retained operation and weak owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (DispatcherOperation<int> Operation, WeakReference<ResultOwner> Owner) CreateRetainedOperation(Dispatcher dispatcher, bool abort)
    {
        var owner = new ResultOwner();
        var operation = dispatcher.InvokeAsync(owner.Invoke, abort ? DispatcherPriority.Inactive : DispatcherPriority.Normal);
        if (abort)
        {
            _ = operation.Abort();
        }
        else
        {
            dispatcher.Pump();
        }

        return (operation, new(owner));
    }

    /// <summary>Collects callback owners while their operations and dispatchers remain live.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies callback lifetime independently of retained operations.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Retrieves the actual canceled-task exception token.</summary>
    /// <param name="task">The terminal task.</param>
    /// <returns>The token from the cancellation exception.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "This helper examines an already-canceled task's exact exception contract.")]
    private static CancellationToken GetCanceledToken(Task task)
    {
        try
        {
            task.GetAwaiter().GetResult();
        }
        catch (TaskCanceledException exception)
        {
            return exception.CancellationToken;
        }

        throw new InvalidOperationException("The task should have been canceled.");
    }

    /// <summary>Provides an independently collectible callback target.</summary>
    private sealed class ResultOwner
    {
        /// <summary>The initial state of an independently collectible owner.</summary>
        private const int OwnerInitialValue = 17;

        /// <summary>Stores state to ensure the delegate has a real instance target.</summary>
        private int _calls = OwnerInitialValue;

        /// <summary>Returns a value without retaining the owner in the operation result.</summary>
        /// <returns>The value.</returns>
        internal int Invoke() => ++_calls;
    }

    /// <summary>Keeps dispatcher time fixed while waits must still time out.</summary>
    private sealed class FrozenClock : TimeProvider
    {
        /// <inheritdoc/>
        public override long GetTimestamp() => 0;
    }
}
