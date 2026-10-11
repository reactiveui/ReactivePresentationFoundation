// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks base result snapshots independently of typed waiting and task outcomes.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1313", Justification = "Cancellation publication is exercised synchronously on its actual owner.")]
public sealed class DispatcherBaseResultTests
{
    /// <summary>The result returned by value callbacks.</summary>
    private const int ExpectedValue = 42;

    /// <summary>The maximum worker and continuation duration.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>The number of independently published results.</summary>
    private const int PublicationCount = 128;

    /// <summary>Pending base reads do not run the owner queue; typed Result retains its waiting behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PendingBaseReadDoesNotPumpAndTypedResultStillWaits()
    {
        var dispatcher = new Dispatcher();
        var ran = false;
        var callbackThread = 0;
        var typed = dispatcher.InvokeAsync(() =>
        {
            ran = true;
            callbackThread = Environment.CurrentManagedThreadId;
            return ExpectedValue;
        });
        DispatcherOperation operation = typed;
        var pendingResult = operation.Result;
        var pendingRan = ran;
        var pendingStatus = operation.Status;
        var typedResult = typed.Result;
        var completedResult = operation.Result;
        await Assert.That(pendingResult).IsNull();
        await Assert.That(pendingRan).IsFalse();
        await Assert.That(pendingStatus).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(typedResult).IsEqualTo(ExpectedValue);
        await Assert.That((int)completedResult).IsEqualTo(ExpectedValue);
        await Assert.That(callbackThread).IsEqualTo(dispatcher.Thread.ManagedThreadId);
        await Assert.That(ReferenceEquals(typed.Task, operation.Task)).IsTrue();
    }

    /// <summary>Executing and nested pending reads return snapshots without self-waiting or nested dispatch.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExecutingBaseReadDoesNotWaitForItselfOrNestedWork()
    {
        var dispatcher = new Dispatcher();
        DispatcherOperation<int>? typed = null;
        object? executingResult = new();
        object? nestedResult = new();
        var nestedRan = false;
        typed = dispatcher.InvokeAsync(() =>
        {
            executingResult = ((DispatcherOperation)typed!).Result;
            Action callback = () => nestedRan = true;
            DispatcherOperation nested = dispatcher.InvokeAsync(callback);
            nestedResult = nested.Result;
            return ExpectedValue;
        });
        var actual = typed.Result;
        var nestedRanBeforePump = nestedRan;
        dispatcher.Pump();
        await Assert.That(executingResult).IsNull();
        await Assert.That(nestedResult).IsNull();
        await Assert.That(nestedRanBeforePump).IsFalse();
        await Assert.That(nestedRan).IsTrue();
        await Assert.That(actual).IsEqualTo(ExpectedValue);
    }

    /// <summary>A foreign reader never dispatches pending owner work and can observe its later reference result.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForeignReadsAreNonblockingSnapshots()
    {
        var dispatcher = new Dispatcher();
        var payload = new object();
        var calls = 0;
        DispatcherOperation operation = dispatcher.InvokeAsync(() =>
        {
            calls++;
            return payload;
        });
        object? pending = payload;
        object? completed = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                pending = operation.Result;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        var pendingJoined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        var pendingCalls = calls;
        dispatcher.Pump();
        var reader = new Thread(() =>
        {
            try
            {
                completed = operation.Result;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        reader.Start();
        var completedJoined = reader.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(pendingJoined).IsTrue();
        await Assert.That(completedJoined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(pending).IsNull();
        await Assert.That(pendingCalls).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(completed, payload)).IsTrue();
    }

    /// <summary>One retained value box is stable across base reads and typed outcome access.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ValueBoxIsStableAcrossRepeatedBaseReads()
    {
        var dispatcher = new Dispatcher();
        var typed = dispatcher.InvokeAsync(static () => ExpectedValue);
        DispatcherOperation operation = typed;
        dispatcher.Pump();
        var first = operation.Result;
        var second = operation.Result;
        var typedValue = typed.Result;
        var third = operation.Result;
        await Assert.That((int)first).IsEqualTo(ExpectedValue);
        await Assert.That(typedValue).IsEqualTo(ExpectedValue);
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(ReferenceEquals(first, third)).IsTrue();
    }

    /// <summary>Reference, null, and delegate payloads remain actual results rather than callback instructions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReferencesNullAndDelegatePayloadsArePreserved()
    {
        var dispatcher = new Dispatcher();
        var payload = new object();
        var delegateCalls = 0;
        Action returnedDelegate = () => delegateCalls++;
        var reference = dispatcher.InvokeAsync(() => payload);
        var absent = dispatcher.InvokeAsync<object?>(static () => null);
        var callable = dispatcher.InvokeAsync(() => returnedDelegate);
        dispatcher.Pump();
        var referenceResult = ((DispatcherOperation)reference).Result;
        var nullResult = ((DispatcherOperation)absent).Result;
        var delegateResult = ((DispatcherOperation)callable).Result;
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(referenceResult, payload)).IsTrue();
        await Assert.That(nullResult).IsNull();
        await Assert.That(ReferenceEquals(delegateResult, returnedDelegate)).IsTrue();
        await Assert.That(ReferenceEquals(callable.Result, returnedDelegate)).IsTrue();
        await Assert.That(delegateCalls).IsEqualTo(0);
    }

    /// <summary>A successful Action has no payload before or after its one invocation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CompletedActionResultIsNull()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        Action callback = () => calls++;
        var operation = dispatcher.InvokeAsync(callback);
        var pending = operation.Result;
        dispatcher.Pump();
        var completed = operation.Result;
        await Assert.That(pending).IsNull();
        await Assert.That(completed).IsNull();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>RPF's no-result snapshot policy leaves callback failures on the existing task and typed APIs.</summary>
    /// <param name="generic">Whether the callback has a typed result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FaultedBaseReadDoesNotReplaceTaskFailure(bool generic)
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("base result callback failure");
        Func<int> function = () => throw expected;
        Action action = () => throw expected;
        DispatcherOperation operation = generic ? dispatcher.InvokeAsync(function) : dispatcher.InvokeAsync(action);
        dispatcher.Pump();
        var result = operation.Result;
        var actual = operation.Task.Exception!.InnerException;
        await Assert.That(result).IsNull();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        if (!generic)
        {
            return;
        }

        await Assert.That(() => ((DispatcherOperation<int>)operation).Result).Throws<InvalidOperationException>();
    }

    /// <summary>RPF's canceled base snapshot stays empty while the existing completion task remains canceled.</summary>
    /// <param name="generic">Whether the callback returns a value.</param>
    /// <param name="explicitAbort">Whether explicit abort replaces token cancellation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CanceledBaseReadPreservesCancellation(bool generic, bool explicitAbort)
    {
        var dispatcher = new Dispatcher();
        using var source = new CancellationTokenSource();
        DispatcherOperation operation = generic
            ? dispatcher.InvokeAsync(static () => ExpectedValue, DispatcherPriority.Normal, source.Token)
            : dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Normal, source.Token);
        var aborted = !explicitAbort || operation.Abort();
        if (!explicitAbort)
        {
            source.Cancel();
        }

        var beforePump = operation.Result;
        dispatcher.Pump();
        var afterPump = operation.Result;
        await Assert.That(aborted).IsTrue();
        await Assert.That(beforePump).IsNull();
        await Assert.That(afterPump).IsNull();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(operation.Task.IsCanceled).IsTrue();
        if (!generic)
        {
            return;
        }

        await Assert.That(() => ((DispatcherOperation<int>)operation).Result).Throws<TaskCanceledException>();
    }

    /// <summary>Task completion readers see the already-published retained payload.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TaskContinuationsSeePublishedBaseResult()
    {
        var dispatcher = new Dispatcher();
        var observations = new Task<object>[PublicationCount];
        for (var index = 0; index < observations.Length; index++)
        {
            var operation = dispatcher.InvokeAsync(static () => ExpectedValue);
            observations[index] = operation.Task.ContinueWith(
                static (_, state) => ((DispatcherOperation)state!).Result,
                operation,
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
        }

        dispatcher.Pump();
        var results = await Task.WhenAll(observations).WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(Array.TrueForAll(results, static result => result is int value && value == ExpectedValue)).IsTrue();
    }

    /// <summary>The existing legacy delegate entrypoint preserves real return values and normal-priority FIFO.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LegacyDelegateResultsPreserveValuesReferencesAndFifo()
    {
        var dispatcher = new Dispatcher();
        var order = new List<int>();
        var payload = new object();
        Func<int> first = () =>
        {
            order.Add(1);
            return ExpectedValue;
        };
        Func<object> last = () =>
        {
            order.Add(ExpectedValue);
            return payload;
        };
        var value = dispatcher.BeginInvoke((Delegate)first);
        var action = dispatcher.BeginInvoke(() => order.Add(0));
        var reference = dispatcher.BeginInvoke((Delegate)last);
        var pending = value.Result;
        dispatcher.Pump();
        var valueResult = value.Result;
        var referenceResult = reference.Result;
        await Assert.That(pending).IsNull();
        await Assert.That((int)valueResult).IsEqualTo(ExpectedValue);
        await Assert.That(ReferenceEquals(referenceResult, payload)).IsTrue();
        await Assert.That(action.Result).IsNull();
        await Assert.That(order.SequenceEqual([1, 0, ExpectedValue])).IsTrue();
        await Assert.That(value.Task.GetType()).IsEqualTo(typeof(Task));
        await Assert.That(reference.Task.GetType()).IsEqualTo(typeof(Task));
    }

    /// <summary>Legacy arguments and null results are preserved, and shutdown returns an aborted operation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LegacyArgumentsNullResultsAndShutdownAdmissionArePreserved()
    {
        var dispatcher = new Dispatcher();
        Func<object, object> identity = static argument => argument;
        var payload = new object();
        var reference = dispatcher.BeginInvoke(method: identity, args: [payload]);
        var noArguments = dispatcher.BeginInvoke(method: (Func<int>)(static () => ExpectedValue), args: null!);
        var absent = dispatcher.BeginInvoke((Delegate)(Func<object?>)(static () => null));
        dispatcher.Pump();
        var referenceResult = reference.Result;
        var valueResult = noArguments.Result;
        var absentResult = absent.Result;
        dispatcher.InvokeShutdown();
        var afterShutdown = dispatcher.BeginInvoke((Delegate)identity);
        var shutdownStatus = afterShutdown.Status;
        await Assert.That(ReferenceEquals(referenceResult, payload)).IsTrue();
        await Assert.That((int)valueResult).IsEqualTo(ExpectedValue);
        await Assert.That(absentResult).IsNull();
        await Assert.That(shutdownStatus).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(() => dispatcher.BeginInvoke(method: null!, args: [])).Throws<ArgumentNullException>();
    }

    /// <summary>A handled legacy Action failure publishes its original exception once and completes the operation successfully.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LegacyActionFailureKeepsDirectExceptionRoute()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("legacy result callback failure");
        var routedCount = 0;
        Exception? routed = null;
        dispatcher.UnhandledException += (_, arguments) =>
        {
            routedCount++;
            routed = arguments.Exception;
            arguments.Handled = true;
        };
        Action callback = () => throw expected;
        var operation = dispatcher.BeginInvoke((Delegate)callback);
        dispatcher.Pump();
        var result = operation.Result;
        await Assert.That(result).IsNull();
        await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(routed).IsSameReferenceAs(expected);
        await Assert.That(routedCount).IsEqualTo(1);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>A handled legacy function failure publishes its DynamicInvoke wrapper and completes the operation successfully.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LegacyFunctionFailureKeepsDynamicInvokeWrapper()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("legacy function failure");
        Exception? routed = null;
        dispatcher.UnhandledException += (_, arguments) =>
        {
            routed = arguments.Exception;
            arguments.Handled = true;
        };
        Func<object> callback = () => throw expected;
        var operation = dispatcher.BeginInvoke((Delegate)callback);
        dispatcher.Pump();
        var result = operation.Result;
        var wrapper = routed as TargetInvocationException;
        await Assert.That(result).IsNull();
        await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(wrapper).IsNotNull();
        await Assert.That(wrapper!.InnerException).IsSameReferenceAs(expected);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>A legacy result owns its returned object until the operation is released, including a self-returning target.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuccessfulLegacyResultRetainsPayloadUntilOperationRelease()
    {
        var state = ObserveSelfReturningLegacyOperation();
        CollectOwners();
        var collected = !state.Owner.IsAlive;
        GC.KeepAlive(state.Dispatcher);
        await Assert.That(state.Retained).IsTrue();
        await Assert.That(state.SameResult).IsTrue();
        await Assert.That(collected).IsTrue();
    }

    /// <summary>Aborting a legacy callback releases both its method target and invocation arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AbortedLegacyOperationReleasesTargetAndArguments()
    {
        var state = CreateAbortedLegacyOperation();
        CollectOwners();
        var ownerCollected = !state.Owner.IsAlive;
        var argumentCollected = !state.Argument.IsAlive;
        var result = state.Operation.Result;
        GC.KeepAlive(state.Operation);
        GC.KeepAlive(state.Dispatcher);
        await Assert.That(ownerCollected).IsTrue();
        await Assert.That(argumentCollected).IsTrue();
        await Assert.That(result).IsNull();
    }

    /// <summary>Creates a legacy payload without extending the target's local lifetime into collection.</summary>
    /// <returns>The retained operation, owner identity, and live dispatcher.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Dispatcher Dispatcher, DispatcherOperation? Operation, WeakReference Owner) CreateSelfReturningLegacyOperation()
    {
        var dispatcher = new Dispatcher();
        var owner = new ResultOwner();
        var operation = dispatcher.BeginInvoke((Delegate)(Func<object>)owner.ReturnSelf);
        dispatcher.Pump();
        return (dispatcher, operation, new(owner));
    }

    /// <summary>Observes ownership before returning only weak payload identity and the dispatcher.</summary>
    /// <returns>The live dispatcher, weak payload, and ownership observations.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Dispatcher Dispatcher, WeakReference Owner, bool Retained, bool SameResult) ObserveSelfReturningLegacyOperation()
    {
        var state = CreateSelfReturningLegacyOperation();
        CollectOwners();
        var retained = state.Owner.IsAlive;
        var sameResult = IsSameRetainedResult(state.Operation!, state.Owner);
        return (state.Dispatcher, state.Owner, retained, sameResult);
    }

    /// <summary>Checks retained identity outside the collection test's local roots.</summary>
    /// <param name="operation">The retained operation.</param>
    /// <param name="owner">The expected weak payload.</param>
    /// <returns>Whether the actual base result owns that payload.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsSameRetainedResult(DispatcherOperation operation, WeakReference owner) => ReferenceEquals(operation.Result, owner.Target);

    /// <summary>Aborts a legacy invocation outside the collection test's local roots.</summary>
    /// <returns>The retained operation and weak captured owners.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Dispatcher Dispatcher, DispatcherOperation Operation, WeakReference Owner, WeakReference Argument) CreateAbortedLegacyOperation()
    {
        var dispatcher = new Dispatcher();
        var owner = new ResultOwner();
        var argument = new object();
        var operation = dispatcher.BeginInvoke((Delegate)(Func<object, object>)owner.ReturnArgument, argument);
        _ = operation.Abort();
        dispatcher.Pump();
        return (dispatcher, operation, new(owner), new(argument));
    }

    /// <summary>Separates required result ownership from accidental callback and argument retention.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection distinguishes required returned-result ownership from callback retention.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Provides real instance delegates for independent ownership observations.</summary>
    private sealed class ResultOwner
    {
        /// <summary>Counts invocations so the argument-returning callback has a real instance target.</summary>
        private int _calls;

        /// <summary>Returns this target as the operation's required result payload.</summary>
        /// <returns>The target itself.</returns>
        public ResultOwner ReturnSelf() => this;

        /// <summary>Returns an invocation argument through a real instance delegate.</summary>
        /// <param name="argument">The invocation argument.</param>
        /// <returns>The unchanged argument.</returns>
        public object ReturnArgument(object argument)
        {
            _calls++;
            return argument;
        }
    }
}
