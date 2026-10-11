// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks context priority, synchronous dispatch and exception ownership.</summary>
public sealed class DispatcherSynchronizationContextTests
{
    /// <summary>The second callback in observed order.</summary>
    private const int Second = 2;

    /// <summary>The third callback in observed order.</summary>
    private const int Third = 3;

    /// <summary>A priority outside the canonical supported range.</summary>
    private const DispatcherPriority InvalidPriority = (DispatcherPriority)11;

    /// <summary>Bounds owner pumping and worker cleanup.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Retains configured priority through posts and copies.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PostsAndCopiesRetainPriority()
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background);
        var order = new List<int>();
        context.Post(_ => order.Add(Second), null);
        context.CreateCopy().Post(_ => order.Add(Third), null);
        _ = dispatcher.BeginInvoke(() => order.Add(1));
        dispatcher.Pump();
        await Assert.That(order).IsEquivalentTo([1, Second, Third], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Validates the canonical constructor using dispatcher validation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConstructorValidatesDispatcherAndPriority()
    {
        var dispatcher = new Dispatcher();
        await Assert.That(static () => new DispatcherSynchronizationContext(null!, DispatcherPriority.Normal)).Throws<ArgumentNullException>();
        await Assert.That(() => new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Invalid)).Throws<InvalidEnumArgumentException>();
        await Assert.That(() => new DispatcherSynchronizationContext(dispatcher, InvalidPriority)).Throws<InvalidEnumArgumentException>();
        _ = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Inactive);
    }

    /// <summary>Owner sends run inline and permit handled dispatcher failures.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OwnerSendRunsInlineAndRoutesHandledFailure()
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Inactive);
        var handled = false;
        dispatcher.UnhandledException += (_, args) =>
        {
            handled = true;
            args.Handled = true;
        };
        context.Send(static _ => throw new InvalidOperationException("handled"), null);
        await Assert.That(handled).IsTrue();
    }

    /// <summary>Foreign sends run on the owner and complete only after execution.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForeignSendRunsOnOwnerAtConfiguredPriority()
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background);
        var callbackThread = 0;
        var owner = Environment.CurrentManagedThreadId;
        var order = new List<int>();
        Exception? failure = null;
        using var started = new ManualResetEventSlim();
        using var completed = new ManualResetEventSlim();
        var worker = new Thread(() =>
        {
            started.Set();
            try
            {
                context.Send(
                    _ =>
                    {
                        callbackThread = Environment.CurrentManagedThreadId;
                        order.Add(Second);
                    },
                    null);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                completed.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        var startedInTime = started.Wait(ThreadTimeout);
        var wasBlocked = SpinWait.SpinUntil(
            () => (worker.ThreadState & System.Threading.ThreadState.WaitSleepJoin) != 0,
            ThreadTimeout);
        _ = dispatcher.BeginInvoke(() => order.Add(1));
        var joined = FinishWorker(dispatcher, completed, worker);
        await Assert.That(startedInTime && wasBlocked && joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(callbackThread).IsEqualTo(owner);
        await Assert.That(order).IsEquivalentTo([1, Second], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A foreign send goes through the legacy invoke as in WPF: a failure is routed to the dispatcher thread, not to the caller, and shutdown releases the caller without a failure.</summary>
    /// <param name="shutdown">Whether to shut down instead of executing the callback.</param>
    /// <param name="handleFailure">Whether the dispatcher handles a callback failure.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task ForeignSendFailureAndShutdownReleaseCaller(bool shutdown, bool handleFailure)
    {
        var dispatcher = new Dispatcher();
        var context = new DispatcherSynchronizationContext(dispatcher);
        var expected = new InvalidOperationException("callback");
        var exceptionThread = 0;
        var owner = Environment.CurrentManagedThreadId;
        dispatcher.UnhandledException += (_, args) =>
        {
            exceptionThread = Environment.CurrentManagedThreadId;
            args.Handled = handleFailure;
        };
        Exception? failure = null;
        using var completed = new ManualResetEventSlim();
        var worker = new Thread(() =>
        {
            try
            {
                context.Send(_ => throw expected, null);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                completed.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        var waiting = true;
        if (shutdown)
        {
            waiting = SpinWait.SpinUntil(
                () => (worker.ThreadState & System.Threading.ThreadState.WaitSleepJoin) != 0,
                ThreadTimeout);
            dispatcher.InvokeShutdown();
        }

        var joined = FinishWorker(dispatcher, completed, worker, out var ownerFailure);
        await Assert.That(joined).IsTrue();
        await Assert.That(waiting).IsTrue();
        await Assert.That(failure).IsNull();

        // Only an unhandled callback failure leaves the pump, and shutdown aborts the operation before the callback runs.
        var expectedOwnerFailure = shutdown || handleFailure ? null : expected;
        await Assert.That(ReferenceEquals(ownerFailure, expectedOwnerFailure)).IsTrue();
        await Assert.That(exceptionThread).IsEqualTo(shutdown ? 0 : owner);
    }

    /// <summary>Pumps the owner while the worker waits and captures a callback failure that leaves the pump on the dispatcher thread.</summary>
    /// <param name="dispatcher">The owner-thread dispatcher.</param>
    /// <param name="completed">The worker completion signal.</param>
    /// <param name="worker">The caller thread.</param>
    /// <param name="ownerFailure">The unhandled callback failure that left the pump, or null.</param>
    /// <returns>Whether the caller exited within the timeout.</returns>
    private static bool FinishWorker(Dispatcher dispatcher, ManualResetEventSlim completed, Thread worker, out Exception? ownerFailure)
    {
        ownerFailure = null;
        try
        {
            return FinishWorker(dispatcher, completed, worker);
        }
        catch (InvalidOperationException exception)
        {
            ownerFailure = exception;
            dispatcher.InvokeShutdown();
            return worker.Join(ThreadTimeout);
        }
    }

    /// <summary>Pumps the owner while the worker waits and always attempts bounded cleanup.</summary>
    /// <param name="dispatcher">The owner-thread dispatcher.</param>
    /// <param name="completed">The worker completion signal.</param>
    /// <param name="worker">The caller thread.</param>
    /// <returns>Whether the caller exited within the timeout.</returns>
    private static bool FinishWorker(Dispatcher dispatcher, ManualResetEventSlim completed, Thread worker)
    {
        var deadline = System.Diagnostics.Stopwatch.GetTimestamp();
        while (!completed.IsSet && System.Diagnostics.Stopwatch.GetElapsedTime(deadline) < ThreadTimeout)
        {
            dispatcher.Pump();
            _ = Thread.Yield();
        }

        dispatcher.InvokeShutdown();
        return worker.Join(ThreadTimeout);
    }
}
