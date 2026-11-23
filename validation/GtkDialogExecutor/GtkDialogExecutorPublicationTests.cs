// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Verifies callback ownership when dispatcher publication hooks fail.</summary>
public sealed class GtkDialogExecutorPublicationTests
{
    /// <summary>The error text shared by publication failure cases.</summary>
    private const string PublicationFailureMessage = "publication failed";

    /// <summary>The number of independent failures retained by an aggregate.</summary>
    private const int ExpectedFailureCount = 2;

    /// <summary>The upper bound for each cross-thread rendezvous.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A failed publication abandons its callback before the worker can enter it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicationFailureAbandonsQueuedCallback()
    {
        var executor = Executor.Start(static () => { });
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher? dispatcher = null;
        DispatcherHookEventHandler? handler = null;
        Task<bool>? blocking = null;
        var expected = new InvalidOperationException(PublicationFailureMessage);
        var executed = false;
        try
        {
            dispatcher = await executor.InvokeAsync(static () => Dispatcher.CurrentDispatcher).WaitAsync(Timeout);
            blocking = executor.InvokeAsync(() =>
            {
                entered.SetResult();
                return release.Wait(Timeout);
            });
            await entered.Task.WaitAsync(Timeout);
            handler = (_, _) =>
            {
                dispatcher.Hooks.OperationPosted -= handler;
                throw expected;
            };
            dispatcher.Hooks.OperationPosted += handler;
            Exception? observed = null;
            try
            {
                _ = await executor.InvokeAsync(() =>
                {
                    executed = true;
                    return true;
                }).WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
            release.Set();
            await Assert.That(await blocking.WaitAsync(Timeout)).IsTrue();
            _ = await executor.InvokeAsync(static () => true).WaitAsync(Timeout);
            await Assert.That(executed).IsFalse();
        }
        finally
        {
            if (dispatcher is not null)
            {
                dispatcher.Hooks.OperationPosted -= handler;
            }

            release.Set();
            if (blocking is not null)
            {
                _ = await blocking.WaitAsync(Timeout);
            }

            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
        }
    }

    /// <summary>A publication error waits until an already admitted callback completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicationFailureDrainsAdmittedCallback()
    {
        var expected = new InvalidOperationException(PublicationFailureMessage);
        var observed = await RunAdmittedPublicationFailureAsync(expected, null);
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Both original failures survive when an admitted callback also fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicationAndCallbackFailuresPreserveBothInstances()
    {
        var publicationFailure = new InvalidOperationException(PublicationFailureMessage);
        var callbackFailure = new InvalidOperationException("callback failed");
        var observed = await RunAdmittedPublicationFailureAsync(publicationFailure, callbackFailure);
        await Assert.That(observed).IsTypeOf<AggregateException>();
        var aggregate = (AggregateException)observed!;
        await Assert.That(aggregate.InnerExceptions.Count).IsEqualTo(ExpectedFailureCount);
        await Assert.That(aggregate.InnerExceptions[0]).IsSameReferenceAs(publicationFailure);
        await Assert.That(aggregate.InnerExceptions[1]).IsSameReferenceAs(callbackFailure);
    }

    /// <summary>A posting hook can wait for a callback that reenters executor admission.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PostingHookDoesNotHoldExecutorAdmissionGate()
    {
        var executor = Executor.Start(static () => { });
        using var reentered = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;
        DispatcherHookEventHandler? handler = null;
        Task<Task<bool>>? caller = null;
        try
        {
            dispatcher = await executor.InvokeAsync(static () => Dispatcher.CurrentDispatcher).WaitAsync(Timeout);
            handler = (_, _) =>
            {
                if (executor.CheckAccess())
                {
                    return;
                }

                dispatcher.Hooks.OperationPosted -= handler;
                if (reentered.Wait(Timeout))
                {
                    return;
                }

                throw new TimeoutException("Callback admission could not reenter while the posting hook waited.");
            };
            dispatcher.Hooks.OperationPosted += handler;
            caller = Task.Run(() => executor.InvokeAsync(() =>
            {
                var nested = executor.InvokeAsync(static () => true);
                reentered.Set();
                return nested;
            }));
            var outer = await caller.WaitAsync(Timeout);
            await Assert.That(await outer.WaitAsync(Timeout)).IsTrue();
        }
        finally
        {
            if (dispatcher is not null)
            {
                dispatcher.Hooks.OperationPosted -= handler;
            }

            if (caller is not null)
            {
                _ = await ObserveFailureAsync(caller);
                if (caller.IsCompletedSuccessfully)
                {
                    _ = await ObserveFailureAsync(await caller);
                }
            }

            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
        }
    }

    /// <summary>A shutdown posting hook observes the already published shared shutdown task.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownPostingHookReentersSharedDisposal()
    {
        var executor = Executor.Start(static () => { });
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var published = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher? dispatcher = null;
        DispatcherHookEventHandler? handler = null;
        Task<bool>? blocking = null;
        Task? reentrantShutdown = null;
        var hookCalls = 0;
        try
        {
            dispatcher = await executor.InvokeAsync(static () => Dispatcher.CurrentDispatcher).WaitAsync(Timeout);
            blocking = executor.InvokeAsync(() =>
            {
                entered.SetResult();
                return release.Wait(Timeout);
            });
            await entered.Task.WaitAsync(Timeout);
            handler = (_, _) =>
            {
                if (Interlocked.Increment(ref hookCalls) != 1)
                {
                    return;
                }

                reentrantShutdown = executor.DisposeAsync().AsTask();
            };
            dispatcher.Hooks.OperationPosted += handler;
            var publisher = Task.Run(() => published.SetResult(executor.DisposeAsync().AsTask()));
            var shutdown = await published.Task.WaitAsync(Timeout);
            await publisher.WaitAsync(Timeout);
            var repeatedShutdown = executor.DisposeAsync().AsTask();
            await Assert.That(hookCalls).IsEqualTo(1);
            await Assert.That(reentrantShutdown!).IsSameReferenceAs(shutdown);
            await Assert.That(repeatedShutdown).IsSameReferenceAs(shutdown);
            await Assert.That(shutdown.IsCompleted).IsFalse();
            dispatcher.Hooks.OperationPosted -= handler;
            release.Set();
            await Assert.That(await blocking.WaitAsync(Timeout)).IsTrue();
            await shutdown.WaitAsync(Timeout);
        }
        finally
        {
            if (dispatcher is not null)
            {
                dispatcher.Hooks.OperationPosted -= handler;
            }

            release.Set();
            if (blocking is not null)
            {
                _ = await blocking.WaitAsync(Timeout);
            }

            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
        }
    }

    /// <summary>Forces callback admission before the posting thread reports its publication failure.</summary>
    /// <param name="publicationFailure">The exception thrown by the publication hook.</param>
    /// <param name="callbackFailure">The optional exception thrown when the callback is released.</param>
    /// <returns>The failure observed after the callback finishes.</returns>
    private static async Task<Exception?> RunAdmittedPublicationFailureAsync(Exception publicationFailure, Exception? callbackFailure)
    {
        var executor = Executor.Start(static () => { });
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var published = new TaskCompletionSource<Task<bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher? dispatcher = null;
        DispatcherHookEventHandler? handler = null;
        Task<bool>? caller = null;
        try
        {
            dispatcher = await executor.InvokeAsync(static () => Dispatcher.CurrentDispatcher).WaitAsync(Timeout);
            handler = (_, _) =>
            {
                dispatcher.Hooks.OperationPosted -= handler;
                if (!entered.Wait(Timeout))
                {
                    throw new TimeoutException("The queued callback did not enter before publication failed.");
                }

                throw publicationFailure;
            };
            dispatcher.Hooks.OperationPosted += handler;
            caller = Task.Run(() =>
            {
                var operation = executor.InvokeAsync(() => RunAdmittedCallback(entered, release, callbackFailure));
                published.SetResult(operation);
                return operation;
            });
            var pending = await published.Task.WaitAsync(Timeout);
            await Assert.That(entered.IsSet).IsTrue();
            await Assert.That(pending.IsCompleted).IsFalse();
            release.Set();
            return await ObserveFailureAsync(caller);
        }
        finally
        {
            if (dispatcher is not null)
            {
                dispatcher.Hooks.OperationPosted -= handler;
            }

            release.Set();
            if (caller is not null)
            {
                _ = await ObserveFailureAsync(caller);
            }

            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
        }
    }

    /// <summary>Runs a callback with explicit admission and release rendezvous.</summary>
    /// <param name="entered">The signal that callback ownership was accepted.</param>
    /// <param name="release">The signal that the callback may finish.</param>
    /// <param name="failure">The optional callback failure.</param>
    /// <returns>Whether the callback completed successfully.</returns>
    private static bool RunAdmittedCallback(ManualResetEventSlim entered, ManualResetEventSlim release, Exception? failure)
    {
        entered.Set();
        if (!release.Wait(Timeout))
        {
            throw new TimeoutException("The admitted callback was not released.");
        }

        if (failure is null)
        {
            return true;
        }

        throw failure;
    }

    /// <summary>Observes an operation failure within the cross-thread deadline.</summary>
    /// <param name="operation">The operation to observe.</param>
    /// <returns>The operation failure, or null after successful completion.</returns>
    private static async Task<Exception?> ObserveFailureAsync(Task operation)
    {
        try
        {
            await operation.WaitAsync(Timeout);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
