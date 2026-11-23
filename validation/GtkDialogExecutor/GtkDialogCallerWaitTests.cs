// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using CallerWait = Microsoft.Win32.GtkDialogCallerWait;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Verifies the caller-side modal wait independently of native GTK.</summary>
public sealed class GtkDialogCallerWaitTests
{
    /// <summary>The upper bound for a dispatcher test.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The deadline for a nested dispatcher exchange.</summary>
    private static readonly TimeSpan ExchangeTimeout = TimeSpan.FromSeconds(5);

    /// <summary>A completed task does not need an active dispatcher frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedOperationReturnsImmediately()
    {
        var result = await RunOnThread(static () => CallerWait.Wait(Task.CompletedTask)).WaitAsync(Timeout);
        await Assert.That(result).IsTrue();
    }

    /// <summary>Faulted work completes the wait without replacing its original exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FaultedOperationRetainsItsException()
    {
        var expected = new InvalidOperationException("worker failed");
        var task = Task.FromException(expected);
        var result = await RunOnThread(() => CallerWait.Wait(task)).WaitAsync(Timeout);
        await Assert.That(result).IsTrue();
        await Assert.That(task.Exception!.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>Queued caller work can complete the operation while the caller is waiting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaitPumpsCallerDispatcher()
    {
        var result = await RunOnThread(() =>
        {
            var caller = Thread.CurrentThread;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var callback = Task.Run(() => dispatcher.InvokeAsync(static () => Thread.CurrentThread).Task);
            var completed = CallerWait.Wait(callback);
            return (completed, caller, callback);
        }).WaitAsync(Timeout);
        await Assert.That(result.completed).IsTrue();
        await Assert.That(await result.callback).IsSameReferenceAs(result.caller);
    }

    /// <summary>A caller callback can reenter the worker while its outer operation waits for that callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallerCallbackCanReenterWorker()
    {
        using var deadline = new CancellationTokenSource(ExchangeTimeout);
        await using var executor = Executor.Start(static () => { });
        Thread? callbackThread = null;
        Thread? innerThread = null;
        Task? innerTask = null;
        Task? callbackTask = null;
        var result = await RunOnThread(() =>
        {
            var caller = Thread.CurrentThread;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var outer = executor.InvokeAsync(() =>
            {
                var worker = Thread.CurrentThread;
                callbackTask = dispatcher.InvokeAsync(() =>
                {
                    callbackThread = Thread.CurrentThread;
                    innerTask = executor.InvokeAsync(() => innerThread = Thread.CurrentThread);
                    WaitOrThrow(innerTask, deadline.Token);
                }).Task;
                WaitOrThrow(callbackTask, deadline.Token);
                return worker;
            });
            WaitOrThrow(outer, deadline.Token);
            return (caller, outer);
        }).WaitAsync(Timeout);
        var worker = await result.outer;
        await callbackTask!;
        await innerTask!;
        await Assert.That(callbackThread).IsSameReferenceAs(result.caller);
        await Assert.That(innerThread).IsSameReferenceAs(worker);
        await Assert.That(worker).IsNotSameReferenceAs(result.caller);
    }

    /// <summary>Shutdown exits the wait without claiming that worker cleanup has completed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownReturnsWhileOperationRemainsPending()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var result = await RunOnThread(() =>
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                _ = dispatcher.InvokeAsync(dispatcher.InvokeShutdown);
                return CallerWait.Wait(completion.Task);
            }).WaitAsync(Timeout);
            await Assert.That(result).IsFalse();
            await Assert.That(completion.Task.IsCompleted).IsFalse();
        }
        finally
        {
            _ = completion.TrySetResult();
        }
    }

    /// <summary>A wait entered from a shutdown handler must not miss an already admitted shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaitEnteredDuringShutdownDoesNotPump()
    {
        using var deadline = new CancellationTokenSource(ExchangeTimeout);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var result = await RunOnThread(() =>
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var completed = true;
                dispatcher.ShutdownStarted += (_, _) => completed = CallerWait.Wait(completion.Task, deadline.Token);
                dispatcher.InvokeShutdown();
                return completed;
            }).WaitAsync(Timeout);
            await Assert.That(result).IsFalse();
            await Assert.That(deadline.IsCancellationRequested).IsFalse();
        }
        finally
        {
            _ = completion.TrySetResult();
        }
    }

    /// <summary>Cancellation ends only the wait, leaving the operation for its owner to join.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDoesNotClaimOperationCompletion()
    {
        using var cancellation = new CancellationTokenSource();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await cancellation.CancelAsync();
            var result = await RunOnThread(() => CallerWait.Wait(completion.Task, cancellation.Token)).WaitAsync(Timeout);
            await Assert.That(result).IsFalse();
            await Assert.That(completion.Task.IsCompleted).IsFalse();
        }
        finally
        {
            _ = completion.TrySetResult();
        }
    }

    /// <summary>Cancellation from another thread wakes an already active caller frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationWakesActiveWait()
    {
        using var cancellation = new CancellationTokenSource();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var waiting = RunOnThread(() =>
            {
                _ = Dispatcher.CurrentDispatcher.InvokeAsync(() => entered.TrySetResult());
                return CallerWait.Wait(completion.Task, cancellation.Token);
            });
            await entered.Task.WaitAsync(Timeout);
            await cancellation.CancelAsync();
            var result = await waiting.WaitAsync(Timeout);
            await Assert.That(result).IsFalse();
            await Assert.That(completion.Task.IsCompleted).IsFalse();
        }
        finally
        {
            _ = completion.TrySetResult();
        }
    }

    /// <summary>ExitAllFrames cannot prematurely return a modal wait with work still pending.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExitAllFramesDoesNotAbandonPendingOperation()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var result = await RunOnThread(() =>
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                _ = dispatcher.InvokeAsync(() =>
                {
                    Dispatcher.ExitAllFrames();
                    _ = dispatcher.InvokeAsync(() => completion.TrySetResult());
                });
                return CallerWait.Wait(completion.Task);
            }).WaitAsync(Timeout);
            await Assert.That(result).IsTrue();
            await Assert.That(completion.Task.IsCompletedSuccessfully).IsTrue();
        }
        finally
        {
            _ = completion.TrySetResult();
        }
    }

    /// <summary>Bounds each nested wait so test cleanup can unwind on failure.</summary>
    /// <param name="operation">The operation to await.</param>
    /// <param name="token">The test deadline.</param>
    private static void WaitOrThrow(Task operation, CancellationToken token)
    {
        if (CallerWait.Wait(operation, token))
        {
            return;
        }

        throw new TimeoutException("The nested dispatcher operation did not finish.");
    }

    /// <summary>Runs a synchronous dispatcher scenario on an isolated thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The test scenario.</param>
    /// <returns>The result or original failure.</returns>
    private static Task<T> RunOnThread<T>(Func<T> callback)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                _ = result.TrySetResult(callback());
            }
            catch (Exception exception)
            {
                _ = result.TrySetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return result.Task;
    }
}
