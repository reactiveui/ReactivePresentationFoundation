// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks terminal event policies independently of task outcomes and callback routes.</summary>
public sealed class DispatcherOperationEventTests
{
    /// <summary>The typed callback's distinct retained result.</summary>
    private const int ExpectedValue = 42;

    /// <summary>The maximum duration of a physical worker or owner wait.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>Success publishes the stable original task and result before one owner notification.</summary>
    /// <param name="generic">Whether the callback produces a typed result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletedSeesOriginalSettledTaskAndResult(bool generic)
    {
        var dispatcher = new Dispatcher();
        DispatcherOperation operation = generic
            ? dispatcher.InvokeAsync(static () => ExpectedValue)
            : dispatcher.InvokeAsync(static () => { });
        var original = operation.Task;
        var completed = 0;
        var aborted = 0;
        var consistent = false;
        var ownerThread = Environment.CurrentManagedThreadId;
        operation.Completed += (sender, args) =>
        {
            completed++;
            consistent = ReferenceEquals(sender, operation) && args == EventArgs.Empty &&
                operation.Status == DispatcherOperationStatus.Completed && operation.Task.IsCompletedSuccessfully &&
                ReferenceEquals(original, operation.Task) && Environment.CurrentManagedThreadId == ownerThread &&
                operation.Wait(TimeSpan.Zero) == DispatcherOperationStatus.Completed;
        };
        operation.Aborted += (_, _) => aborted++;
        var sameTaskAfterSubscription = ReferenceEquals(original, operation.Task);
        dispatcher.Pump();
        var correctResult = generic ? operation.Result is ExpectedValue : operation.Result is null;
        await Assert.That(completed).IsEqualTo(1);
        await Assert.That(aborted).IsEqualTo(0);
        await Assert.That(consistent).IsTrue();
        await Assert.That(sameTaskAfterSubscription).IsTrue();
        await Assert.That(correctResult).IsTrue();
    }

    /// <summary>A typed handler may synchronously read Result without changing the original typed/base task.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypedResultAndAwaiterAreReadyInsideCompleted()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => ExpectedValue);
        DispatcherOperation untyped = operation;
        var original = operation.Task;
        var ready = false;
        operation.Completed += (_, _) => ready = operation.Result == ExpectedValue &&
            operation.GetAwaiter().GetResult() == ExpectedValue && ReferenceEquals(original, untyped.Task);
        dispatcher.Pump();
        await Assert.That(ready).IsTrue();
        await Assert.That(ReferenceEquals(original, operation.Task)).IsTrue();
    }

    /// <summary>A task-only callback failure reaches Completed while retaining its exact task exception.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FaultedTaskStillRaisesCompletedWithOriginalFailure()
    {
        var dispatcher = new Dispatcher();
        var failure = new InvalidOperationException("callback failure");
        var operation = dispatcher.InvokeAsync(() => throw failure);
        var completed = 0;
        var aborted = 0;
        var faultReady = false;
        operation.Completed += (_, _) =>
        {
            completed++;
            faultReady = operation.Task.IsFaulted && ReferenceEquals(failure, operation.Task.Exception?.InnerException);
        };
        operation.Aborted += (_, _) => aborted++;
        dispatcher.Pump();
        await Assert.That(completed).IsEqualTo(1);
        await Assert.That(aborted).IsEqualTo(0);
        await Assert.That(faultReady).IsTrue();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Event failures stop the snapshot and use the existing dispatcher route without replacing task outcomes.</summary>
    /// <param name="callbackFails">Whether a legacy callback failure must remain first.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletedErrorUsesLegacyRouteAndPreservesCallbackAuthority(bool callbackFails)
    {
        var dispatcher = new Dispatcher();
        var callbackError = new InvalidOperationException("legacy callback");
        var eventError = new InvalidOperationException("completed handler");
        var operation = callbackFails
            ? dispatcher.BeginInvoke(() => throw callbackError)
            : dispatcher.BeginInvoke(static () => { });
        Exception? routed = null;
        dispatcher.UnhandledException += (_, args) =>
        {
            routed = args.Exception;
            args.Handled = true;
        };
        var later = 0;
        operation.Completed += (_, _) => throw eventError;
        operation.Completed += (_, _) => later++;
        dispatcher.Pump();
        var expected = callbackFails ? callbackError : eventError;
        var correctTask = callbackFails
            ? ReferenceEquals(callbackError, operation.Task.Exception?.InnerException)
            : operation.Task.IsCompletedSuccessfully;
        await Assert.That(ReferenceEquals(expected, routed)).IsTrue();
        await Assert.That(correctTask).IsTrue();
        await Assert.That(later).IsEqualTo(0);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>A task-only callback fault remains in its task while the independent event failure is routed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TaskOnlyFaultAndCompletedFailureRemainSeparate()
    {
        var dispatcher = new Dispatcher();
        var callbackError = new InvalidOperationException("task callback");
        var eventError = new InvalidOperationException("terminal observer");
        var operation = dispatcher.InvokeAsync(() => throw callbackError);
        Exception? routed = null;
        dispatcher.UnhandledException += (_, args) =>
        {
            routed = args.Exception;
            args.Handled = true;
        };
        operation.Completed += (_, _) => throw eventError;
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(eventError, routed)).IsTrue();
        await Assert.That(ReferenceEquals(callbackError, operation.Task.Exception?.InnerException)).IsTrue();
    }

    /// <summary>An owner or physical foreign abort delivers exactly once on its winning thread after task cancellation.</summary>
    /// <param name="foreign">Whether a foreign thread wins cancellation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AbortedRunsOnTerminalWinnerWithCanceledTask(bool foreign)
    {
        var dispatcher = new Dispatcher();
        var ran = false;
        var operation = dispatcher.InvokeAsync(() => ran = true);
        var original = operation.Task;
        var calls = 0;
        var expectedThread = 0;
        var observedThread = 0;
        var canceledBeforeDelivery = false;
        var won = false;
        operation.Aborted += (sender, _) =>
        {
            calls++;
            observedThread = Environment.CurrentManagedThreadId;
            canceledBeforeDelivery = ReferenceEquals(sender, operation) && operation.Task.IsCanceled &&
                operation.Status == DispatcherOperationStatus.Aborted && ReferenceEquals(original, operation.Task);
        };
        if (foreign)
        {
            var worker = new Thread(() =>
            {
                expectedThread = Environment.CurrentManagedThreadId;
                won = operation.Abort();
            }) { IsBackground = true };
            worker.Start();
            if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("Foreign abort did not return.");
            }
        }
        else
        {
            expectedThread = Environment.CurrentManagedThreadId;
            won = operation.Abort();
        }

        var wonAgain = operation.Abort();
        dispatcher.Pump();
        await Assert.That(won).IsTrue();
        await Assert.That(wonAgain).IsFalse();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(observedThread).IsEqualTo(expectedThread);
        await Assert.That(canceledBeforeDelivery).IsTrue();
        await Assert.That(ran).IsFalse();
    }

    /// <summary>An abort observer failure propagates directly after cancellation, stopping later handlers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AbortFailureDoesNotUndoCancellationOrRunLaterHandler()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => { });
        var failure = new InvalidOperationException("aborted handler");
        var later = 0;
        operation.Aborted += (_, _) => throw failure;
        operation.Aborted += (_, _) => later++;
        Exception? observed = null;
        try
        {
            _ = operation.Abort();
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        var again = operation.Abort();
        await Assert.That(ReferenceEquals(failure, observed)).IsTrue();
        await Assert.That(operation.Task.IsCanceled).IsTrue();
        await Assert.That(later).IsEqualTo(0);
        await Assert.That(again).IsFalse();
    }

    /// <summary>Cancellation and pre-cancellation keep their original token and never replay a late subscription.</summary>
    /// <param name="preCanceled">Whether cancellation completes before subscription.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TokenCancellationPreservesTokenAndNoLateReplay(bool preCanceled)
    {
        var (operationTask, token, calls) = RunTokenCancellationScenario(preCanceled);
        CancellationToken observed = default;
        try
        {
            await operationTask;
        }
        catch (OperationCanceledException exception)
        {
            observed = exception.CancellationToken;
        }

        await Assert.That(calls).IsEqualTo(preCanceled ? 0 : 1);
        await Assert.That(observed).IsEqualTo(token);
    }

    /// <summary>Multicast ordering, duplicate removal and reentrant mutation apply to a fixed eligible snapshot.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReentrantSubscriptionChangesDoNotRewriteCurrentSnapshot()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => { });
        var order = new List<string>();
        var lateCalls = 0;
        var nestedRan = false;
        EventHandler second = (_, _) => order.Add("second");
        EventHandler late = (_, _) => lateCalls++;
        EventHandler first = (_, _) =>
        {
            order.Add("first");
            operation.Completed -= second;
            operation.Completed += late;
            var nested = dispatcher.InvokeAsync(() => nestedRan = true);
            _ = nested.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
        };
        operation.Completed += first;
        operation.Completed += second;
        operation.Completed += first;
        operation.Completed -= first;
        dispatcher.Pump();
        operation.Completed += late;
        dispatcher.Pump();
        var actual = string.Join(",", order);
        await Assert.That(actual).IsEqualTo("first,second");
        await Assert.That(lateCalls).IsEqualTo(0);
        await Assert.That(nestedRan).IsTrue();
    }

    /// <summary>Runs token cancellation and dispatcher delivery synchronously on the calling thread.</summary>
    /// <param name="preCanceled">Whether cancellation completes before subscription.</param>
    /// <returns>The canceled operation task, original token value, and final abort-handler call count.</returns>
    private static (Task Operation, CancellationToken Token, int Calls) RunTokenCancellationScenario(bool preCanceled)
    {
        var dispatcher = new Dispatcher();
        using var cancellation = new CancellationTokenSource();
        if (preCanceled)
        {
            cancellation.Cancel();
        }

        var operation = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Normal, cancellation.Token);
        var calls = 0;
        operation.Aborted += (_, _) => calls++;
        cancellation.Cancel();
        dispatcher.Pump();
        return (operation.Task, cancellation.Token, calls);
    }
}
