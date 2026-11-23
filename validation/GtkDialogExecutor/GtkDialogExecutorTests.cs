// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Verifies the dispatcher used to serialize future GTK dialog operations.</summary>
public sealed class GtkDialogExecutorTests
{
    /// <summary>The number of concurrent calls in the thread ownership test.</summary>
    private const int ConcurrentCallCount = 8;

    /// <summary>A result used to verify recovery after a callback failure.</summary>
    private const int RecoveryResult = 42;

    /// <summary>The upper bound for a cross-thread test operation.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Initialization and work from several callers use one dedicated thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationAndConcurrentCallsShareOneWorker()
    {
        var caller = Thread.CurrentThread;
        Thread? initializer = null;
        await using var executor = Executor.Start(() => initializer = Thread.CurrentThread);
        var calls = new Task<Thread>[ConcurrentCallCount];
        for (var index = 0; index < calls.Length; index++)
        {
            calls[index] = Task.Run(() => executor.InvokeAsync(static () => Thread.CurrentThread));
        }

        var workers = await Task.WhenAll(calls).WaitAsync(Timeout);
        await Assert.That(initializer).IsNotNull();
        await Assert.That(initializer).IsNotSameReferenceAs(caller);
        foreach (var worker in workers)
        {
            await Assert.That(worker).IsSameReferenceAs(initializer);
        }
    }

    /// <summary>A nested dispatcher frame can service another queued operation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedFrameProcessesAnotherOperation()
    {
        await using var executor = Executor.Start(static () => { });
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var outer = executor.InvokeAsync(() =>
        {
            var frame = new DispatcherFrame(exitWhenRequested: false);
            entered.SetResult(frame);
            Dispatcher.PushFrame(frame);
            return Thread.CurrentThread;
        });
        var nestedFrame = await entered.Task.WaitAsync(Timeout);
        try
        {
            var inner = await executor.InvokeAsync(() =>
            {
                nestedFrame.Continue = false;
                return Thread.CurrentThread;
            }).WaitAsync(Timeout);
            var outerThread = await outer.WaitAsync(Timeout);
            await Assert.That(inner).IsSameReferenceAs(outerThread);
        }
        finally
        {
            nestedFrame.Continue = false;
        }
    }

    /// <summary>A callback exception reaches the caller without terminating the worker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackFailureDoesNotStopWorker()
    {
        await using var executor = Executor.Start(static () => { });
        var expected = new InvalidOperationException("callback failure");
        Exception? observed = null;
        try
        {
            _ = await executor.InvokeAsync<int>(() => throw expected).WaitAsync(Timeout);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var later = await executor.InvokeAsync(static () => RecoveryResult).WaitAsync(Timeout);
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(later).IsEqualTo(RecoveryResult);
    }

    /// <summary>An exit-frame request does not permanently terminate the executor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExitAllFramesDoesNotStopWorker()
    {
        await using var executor = Executor.Start(static () => { });
        var first = await executor.InvokeAsync(static () =>
        {
            Dispatcher.ExitAllFrames();
            return Thread.CurrentThread;
        }).WaitAsync(Timeout);
        var second = await executor.InvokeAsync(static () => Thread.CurrentThread).WaitAsync(Timeout);
        await Assert.That(second).IsSameReferenceAs(first);
    }

    /// <summary>Cancellation prevents a queued operation from running.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationRemovesQueuedOperation()
    {
        await using var executor = Executor.Start(static () => { });
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var blocking = executor.InvokeAsync(() =>
        {
            entered.SetResult();
            return release.Wait(Timeout);
        });
        var executed = false;
        try
        {
            await entered.Task.WaitAsync(Timeout);
            var pending = executor.InvokeAsync(
                () =>
                {
                    executed = true;
                    return true;
                },
                cancellation.Token);
            await cancellation.CancelAsync();
            var cancelled = false;
            try
            {
                _ = await pending.WaitAsync(Timeout);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }

            await Assert.That(cancelled).IsTrue();
        }
        finally
        {
            release.Set();
            var unblocked = await blocking.WaitAsync(Timeout);
            await Assert.That(unblocked).IsTrue();
        }

        _ = await executor.InvokeAsync(static () => true).WaitAsync(Timeout);
        await Assert.That(executed).IsFalse();
    }

    /// <summary>Shutdown completes queued callers without executing their callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownCancelsQueuedWork()
    {
        var executor = Executor.Start(static () => { });
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var blocking = executor.InvokeAsync(() =>
        {
            entered.SetResult();
            return release.Wait(Timeout);
        });
        await entered.Task.WaitAsync(Timeout);
        var executed = false;
        var pending = executor.InvokeAsync(() =>
        {
            executed = true;
            return true;
        });
        var shutdown = executor.DisposeAsync().AsTask();
        release.Set();
        var unblocked = await blocking.WaitAsync(Timeout);
        var cancelled = false;
        try
        {
            _ = await pending.WaitAsync(Timeout);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        await shutdown.WaitAsync(Timeout);
        await Assert.That(unblocked).IsTrue();
        await Assert.That(cancelled).IsTrue();
        await Assert.That(executed).IsFalse();
    }

    /// <summary>Waiting for initialization supports cancellation and shared shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationWaitCanBeCancelledDuringConcurrentShutdown()
    {
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var initialized = false;
        var executor = Executor.Start(() =>
        {
            entered.SetResult();
            initialized = release.Wait(Timeout);
        });
        await entered.Task.WaitAsync(Timeout);
        var waiting = executor.InvokeAsync(static () => true, cancellation.Token);
        await cancellation.CancelAsync();
        var cancelled = false;
        try
        {
            _ = await waiting.WaitAsync(Timeout);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        var firstShutdown = executor.DisposeAsync().AsTask();
        var secondShutdown = executor.DisposeAsync().AsTask();
        try
        {
            await Assert.That(cancelled).IsTrue();
            await Assert.That(firstShutdown.IsCompleted).IsFalse();
            await Assert.That(secondShutdown.IsCompleted).IsFalse();
        }
        finally
        {
            release.Set();
        }

        await Task.WhenAll(firstShutdown, secondShutdown).WaitAsync(Timeout);
        await Assert.That(initialized).IsTrue();
    }

    /// <summary>Shutdown closes admission while an existing operation finishes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownRejectsLaterWorkAndWaitsForRunningOperation()
    {
        var executor = Executor.Start(static () => { });
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var blocking = executor.InvokeAsync(() =>
        {
            entered.SetResult();
            return release.Wait(Timeout);
        });
        await entered.Task.WaitAsync(Timeout);
        var shutdown = executor.DisposeAsync().AsTask();
        var rejected = false;
        try
        {
            try
            {
                _ = await executor.InvokeAsync(static () => true).WaitAsync(Timeout);
            }
            catch (ObjectDisposedException)
            {
                rejected = true;
            }

            await Assert.That(shutdown.IsCompleted).IsFalse();
            await Assert.That(rejected).IsTrue();
        }
        finally
        {
            release.Set();
        }

        var completed = await blocking.WaitAsync(Timeout);
        await shutdown.WaitAsync(Timeout);
        await Assert.That(completed).IsTrue();
    }

    /// <summary>Shutdown ends a noncooperative modal frame that explicitly observes shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownEndsModalFrame()
    {
        var executor = Executor.Start(static () => { });
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = executor.InvokeAsync(() =>
        {
            var frame = (DispatcherFrame)Activator.CreateInstance(
                typeof(DispatcherFrame),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [false, true],
                null)!;
            entered.SetResult(frame);
            Dispatcher.PushFrame(frame);
            return true;
        });
        var nestedFrame = await entered.Task.WaitAsync(Timeout);
        try
        {
            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
            var result = await operation.WaitAsync(Timeout);
            await Assert.That(result).IsTrue();
        }
        finally
        {
            nestedFrame.Continue = false;
        }
    }

    /// <summary>Initialization failures are reported to both the caller and shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFailureReachesCallerAndShutdown()
    {
        var expected = new InvalidOperationException("initialization failure");
        var executor = Executor.Start(() => throw expected);
        Exception? observed = null;
        Exception? shutdown = null;
        try
        {
            _ = await executor.InvokeAsync(static () => true).WaitAsync(Timeout);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        try
        {
            await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
        }
        catch (InvalidOperationException exception)
        {
            shutdown = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(shutdown).IsSameReferenceAs(expected);
    }
}
