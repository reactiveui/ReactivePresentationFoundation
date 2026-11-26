// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks admission and failure boundaries of a native modal caller session.</summary>
public sealed partial class GtkDialogCallerMailboxTests
{
    /// <summary>Fallback callbacks install the caller dispatcher context and restore the enclosing context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinishedDispatcherFallbackRestoresSynchronizationContext()
    {
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var original = SynchronizationContext.Current;
            caller.InvokeShutdown();
            var callbackContext = false;
            _ = mailbox.Post(() => callbackContext = SynchronizationContext.Current is DispatcherSynchronizationContext);
            mailbox.Drain();
            return (callbackContext, Restored: ReferenceEquals(original, SynchronizationContext.Current));
        });
        await Assert.That(result.callbackContext).IsTrue();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>A pending live-dispatcher callback migrates before deferred shutdown can finish.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingCallbackMigratesBeforeOuterShutdownDeferralIsReleased()
    {
        await using var service = new GtkDispatcherService(static () => { }, static () => { });
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            DispatcherOperation? original = null;
            var hookEntered = 0;
            var callbacks = 0;
            var startedDuringCallback = false;
            var finishedDuringCallback = true;
            caller.Hooks.OperationPosted += (_, args) =>
            {
                if (args.Operation.Priority != DispatcherPriority.Normal || Interlocked.CompareExchange(ref hookEntered, 1, 0) != 0)
                {
                    return;
                }

                original = args.Operation;
                caller.BeginInvokeShutdown(DispatcherPriority.Send);
            };
            caller.DeferShutdownCompletion();
            try
            {
                _ = RunSession(service, mailbox, () => InvokeCallback(CreateBridge(caller, mailbox), () =>
                {
                    callbacks++;
                    startedDuringCallback = caller.HasShutdownStarted;
                    finishedDuringCallback = caller.HasShutdownFinished;
                    return true;
                }));
            }
            finally
            {
                caller.ReleaseShutdownCompletion();
            }

            return (callbacks, startedDuringCallback, finishedDuringCallback, original!.Status, caller.HasShutdownFinished);
        });
        await Assert.That(result.callbacks).IsEqualTo(1);
        await Assert.That(result.startedDuringCallback).IsTrue();
        await Assert.That(result.finishedDuringCallback).IsFalse();
        await Assert.That(result.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.HasShutdownFinished).IsTrue();
    }

    /// <summary>An initializer failure completes the worker task used by a reentrant shutdown join.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownJoinIncludesFailureBeforeWorkerCallbackEntry()
    {
        var expected = new InvalidOperationException("GTK initialization failed");
        using var release = new ManualResetEventSlim();
        await using var service = new GtkDispatcherService(
            () =>
            {
                if (!release.Wait(Deadline))
                {
                    throw new TimeoutException("Shutdown did not release GTK initialization.");
                }

                throw expected;
            },
            static () => { });
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var callbackEntered = false;
            Exception? failure = null;
            _ = caller.BeginInvoke(caller.InvokeShutdown);
            try
            {
                _ = service.InvokeSession(
                    () => callbackEntered = true,
                    mailbox,
                    worker =>
                    {
                        release.Set();
                        JoinWorker(worker, mailbox);
                    },
                    release.Set);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (failure, callbackEntered, caller.HasShutdownFinished);
        });
        await Assert.That(result.failure).IsSameReferenceAs(expected);
        await Assert.That(result.callbackEntered).IsFalse();
        await Assert.That(result.HasShutdownFinished).IsTrue();
    }

    /// <summary>A synchronous shutdown-started handler can still admit and pump its native dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SessionOpenedInsideShutdownStartedPumpsManagedAndCallerWork()
    {
        var pumps = 0;
        await using var service = new GtkDispatcherService(static () => { }, () => pumps++);
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            var ordinary = false;
            var callback = false;
            var startedInside = true;
            var finishedInside = true;
            caller.ShutdownStarted += (_, _) =>
            {
                using var mailbox = new GtkDialogCallerMailbox(caller);
                _ = caller.BeginInvoke(() => ordinary = true);
                _ = RunSession(service, mailbox, () => CreateBridge(caller, mailbox).TryInvoke(() => callback = true, out _));
                startedInside = caller.HasShutdownStarted;
                finishedInside = caller.HasShutdownFinished;
            };
            caller.InvokeShutdown();
            return (ordinary, callback, startedInside, finishedInside, caller.HasShutdownFinished);
        });
        await Assert.That(result.ordinary).IsTrue();
        await Assert.That(result.callback).IsTrue();
        await Assert.That(result.startedInside).IsFalse();
        await Assert.That(result.finishedInside).IsFalse();
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(pumps > 0).IsTrue();
    }

    /// <summary>Live callbacks retain dispatcher ordering, hooks and synchronization context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSessionPreservesDispatcherPublicationAndCallbackContext()
    {
        await using var service = new GtkDispatcherService(static () => { }, static () => { });
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var originalContext = SynchronizationContext.Current;
            var order = new List<string>();
            var posted = 0;
            var context = false;
            var ordinaryContext = false;
            var tracked = false;
            _ = caller.BeginInvoke(() =>
            {
                ordinaryContext = SynchronizationContext.Current is DispatcherSynchronizationContext;
                order.Add("ordinary");
            });
            caller.Hooks.OperationPosted += (_, _) => posted++;
            _ = RunSession(service, mailbox, () => InvokeCallback(CreateBridge(caller, mailbox), () =>
            {
                order.Add("callback");
                context = SynchronizationContext.Current is DispatcherSynchronizationContext;
                tracked = mailbox.IsInvoking;
                return true;
            }));
            caller.InvokeShutdown();
            return (Order: string.Join(",", order), posted, context, ordinaryContext, tracked, Restored: ReferenceEquals(originalContext, SynchronizationContext.Current));
        });
        await Assert.That(result.Order).IsEqualTo("ordinary,callback");
        await Assert.That(result.posted).IsEqualTo(1);
        await Assert.That(result.context).IsTrue();
        await Assert.That(result.ordinaryContext).IsTrue();
        await Assert.That(result.tracked).IsTrue();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>A cancelled pending bridge callback never runs when the dispatcher later resumes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledPendingBridgeReleasesApplicationState()
    {
        var result = await OnCaller(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            using var mailbox = new GtkDialogCallerMailbox(caller);
            var calls = 0;
            var completed = true;
            Exception? failure = null;
            var worker = new Thread(() =>
            {
                try
                {
                    var bridge = new GtkDialogCallerBridge(
                        caller,
                        static () => false,
                        static _ => false,
                        static _ => throw new InvalidOperationException("A pending callback must be aborted without draining."),
                        mailbox);
                    completed = bridge.TryInvoke(() => ++calls, out _);
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            }) { IsBackground = true };
            worker.Start();
            if (!worker.Join(Deadline))
            {
                throw new TimeoutException("Cancelled callback did not release its worker.");
            }

            caller.Pump();
            mailbox.Drain();
            caller.InvokeShutdown();
            return (calls, completed, failure);
        });
        await Assert.That(result.calls).IsEqualTo(0);
        await Assert.That(result.completed).IsFalse();
        await Assert.That(result.failure).IsNull();
    }

    /// <summary>Joins the actual worker task while admitting only native-session cleanup.</summary>
    /// <param name="worker">The submitted worker task, including initialization.</param>
    /// <param name="mailbox">The caller queue used to wait.</param>
    private static void JoinWorker(Task worker, GtkDialogCallerMailbox mailbox)
    {
        while (!worker.IsCompleted)
        {
            GtkDialogCallerMailbox.DrainActive();
            if (!worker.IsCompleted)
            {
                mailbox.WaitForWork();
            }
        }
    }
}
