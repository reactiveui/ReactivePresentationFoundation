// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks session-local callback ownership independently of native GTK.</summary>
public sealed partial class GtkDialogCallerMailboxTests
{
    /// <summary>The recognizable value returned by nested worker work.</summary>
    private const int NestedResult = 42;

    /// <summary>The expected number of application callbacks around shutdown.</summary>
    private const int ShutdownCallbackCount = 2;

    /// <summary>The deadline for independent caller and worker scenarios.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>A cancelled queued operation cannot later touch released application state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledCallbackNeverRunsDuringLaterDrain()
    {
        var result = await OnCaller(() =>
        {
            using var mailbox = new GtkDialogCallerMailbox(Dispatcher.CurrentDispatcher);
            var calls = 0;
            var operation = mailbox.Post(() => calls++);
            operation.Cancel();
            operation.Cancel();
            mailbox.Drain();
            mailbox.Drain();
            return (calls, operation.Task.IsCanceled);
        });
        await Assert.That(result.calls).IsEqualTo(0);
        await Assert.That(result.IsCanceled).IsTrue();
    }

    /// <summary>Only admitted session work runs after shutdown; ordinary queued work remains aborted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinishedDispatcherStillAllowsOnlySessionCallbacks()
    {
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var ordinaryCalls = 0;
            var ordinary = caller.BeginInvoke(() => ordinaryCalls++);
            caller.InvokeShutdown();
            var sessionCalls = 0;
            var operation = mailbox.Post(() => sessionCalls++);
            mailbox.Drain();
            mailbox.Drain();
            return (caller.HasShutdownFinished, ordinary.Status, ordinaryCalls, sessionCalls, operation.Task.IsCompletedSuccessfully);
        });
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(result.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.ordinaryCalls).IsEqualTo(0);
        await Assert.That(result.sessionCalls).IsEqualTo(1);
        await Assert.That(result.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Reentrant session draining neither repeats callbacks nor loses their exceptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDrainRunsEachCallbackOnceAndRetainsFailure()
    {
        var expected = new InvalidOperationException("mailbox callback failure");
        var result = await OnCaller(() =>
        {
            using var mailbox = new GtkDialogCallerMailbox(Dispatcher.CurrentDispatcher);
            var calls = new List<string>();
            GtkDialogCallerMailbox.Operation? nested = null;
            var outer = mailbox.Post(() =>
            {
                calls.Add("outer-enter");
                nested = mailbox.Post(() =>
                {
                    calls.Add("inner");
                    throw expected;
                });
                mailbox.Drain();
                calls.Add("outer-exit");
            });
            mailbox.Drain();
            mailbox.Drain();
            return (Order: string.Join(",", calls), Failure: nested!.Task.Exception!.InnerException, outer.Task.IsCompletedSuccessfully, mailbox.IsInvoking);
        });
        await Assert.That(result.Order).IsEqualTo("outer-enter,inner,outer-exit");
        await Assert.That(result.Failure).IsSameReferenceAs(expected);
        await Assert.That(result.IsCompletedSuccessfully).IsTrue();
        await Assert.That(result.IsInvoking).IsFalse();
    }

    /// <summary>Caller callbacks and nested GTK operations remain live after caller shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeSessionRetainsCallerAffinityAndWorkerReentryAfterShutdown()
    {
        await using var service = new GtkDispatcherService(static () => { }, static () => { });
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var originalThread = Thread.CurrentThread;
            var callbacks = 0;
            var cleanup = 0;
            var affinity = true;
            var nestedContextRestored = false;
            var finishedInCallback = false;
            var value = RunSession(service, mailbox, () =>
            {
                var bridge = CreateBridge(caller, mailbox);
                try
                {
                    _ = InvokeCallback(bridge, () =>
                    {
                        callbacks++;
                        affinity &= ReferenceEquals(originalThread, Thread.CurrentThread);
                        caller.InvokeShutdown();
                        finishedInCallback = caller.HasShutdownFinished;
                        return true;
                    });
                    return InvokeCallback(bridge, () =>
                    {
                        callbacks++;
                        affinity &= ReferenceEquals(originalThread, Thread.CurrentThread);
                        var enclosingContext = SynchronizationContext.Current;
                        var nested = service.InvokeSession(static () => NestedResult, mailbox, null, static () => { });
                        nestedContextRestored = ReferenceEquals(enclosingContext, SynchronizationContext.Current);
                        return nested;
                    });
                }
                finally
                {
                    _ = InvokeCallback(bridge, () =>
                    {
                        cleanup++;
                        affinity &= ReferenceEquals(originalThread, Thread.CurrentThread);
                        return true;
                    });
                }
            });
            return (value, callbacks, cleanup, affinity, nestedContextRestored, finishedInCallback);
        });
        await Assert.That(result.value).IsEqualTo(NestedResult);
        await Assert.That(result.callbacks).IsEqualTo(ShutdownCallbackCount);
        await Assert.That(result.cleanup).IsEqualTo(1);
        await Assert.That(result.affinity).IsTrue();
        await Assert.That(result.nestedContextRestored).IsTrue();
        await Assert.That(result.finishedInCallback).IsTrue();
    }

    /// <summary>Callback failure crosses the worker boundary after cleanup with its original identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeSessionRetainsCallbackFailureAndRunsCleanupOnce()
    {
        var expected = new InvalidOperationException("session callback failure");
        await using var service = new GtkDispatcherService(static () => { }, static () => { });
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var originalContext = SynchronizationContext.Current;
            var cleanup = 0;
            Exception? failure = null;
            try
            {
                _ = RunSession(service, mailbox, () =>
                {
                    var bridge = CreateBridge(caller, mailbox);
                    try
                    {
                        return bridge.TryInvoke<bool>(() => throw expected, out _);
                    }
                    finally
                    {
                        _ = bridge.TryInvoke(() => ++cleanup, out _);
                    }
                });
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (failure, cleanup, ContextRestored: ReferenceEquals(originalContext, SynchronizationContext.Current));
        });
        await Assert.That(result.failure).IsSameReferenceAs(expected);
        await Assert.That(result.cleanup).IsEqualTo(1);
        await Assert.That(result.ContextRestored).IsTrue();
    }

    /// <summary>Creates an exchange with real worker dispatcher reentry and a session-local caller queue.</summary>
    /// <param name="caller">The application dispatcher.</param>
    /// <param name="mailbox">The session queue.</param>
    /// <returns>The exchange.</returns>
    private static GtkDialogCallerBridge CreateBridge(Dispatcher caller, GtkDialogCallerMailbox mailbox) =>
        new(
            caller,
            static () => false,
            static completed =>
            {
                Microsoft.Win32.GtkDialogDrainLoop.Run(completed, static () => { });
                return true;
            },
            static completed => Microsoft.Win32.GtkDialogDrainLoop.Run(completed, static () => { }),
            mailbox);

    /// <summary>Invokes an expected-to-complete application callback through its bridge.</summary>
    /// <typeparam name="T">The callback value.</typeparam>
    /// <param name="bridge">The caller exchange.</param>
    /// <param name="callback">The application-owned operation.</param>
    /// <returns>The completed callback value.</returns>
    private static T InvokeCallback<T>(GtkDialogCallerBridge bridge, Func<T> callback)
    {
        if (!bridge.TryInvoke(callback, out var result))
        {
            throw new InvalidOperationException("The application callback did not complete.");
        }

        return result!;
    }

    /// <summary>Runs a session without an ownership-based shutdown action.</summary>
    /// <typeparam name="T">The worker value.</typeparam>
    /// <param name="service">The GTK worker.</param>
    /// <param name="mailbox">The caller queue.</param>
    /// <param name="callback">The native operation.</param>
    /// <returns>The native result after cleanup.</returns>
    private static T RunSession<T>(GtkDispatcherService service, GtkDialogCallerMailbox mailbox, Func<T> callback) =>
        service.InvokeSession(callback, mailbox, null, static () => { });

    /// <summary>Runs one test with an independent dispatcher and bounded completion.</summary>
    /// <typeparam name="T">The observation result.</typeparam>
    /// <param name="callback">The caller-owned scenario.</param>
    /// <returns>The completed observation.</returns>
    private static async Task<T> OnCaller<T>(Func<T> callback)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(callback());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return await completion.Task.WaitAsync(Deadline);
    }
}
