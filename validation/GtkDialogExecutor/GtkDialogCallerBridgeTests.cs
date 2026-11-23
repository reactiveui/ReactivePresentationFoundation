// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Threading;
using Bridge = Microsoft.Win32.GtkDialogCallerBridge;
using CallerWait = Microsoft.Win32.GtkDialogCallerWait;
using DrainLoop = Microsoft.Win32.GtkDialogDrainLoop;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks the caller exchange with independent dispatcher threads.</summary>
public sealed class GtkDialogCallerBridgeTests
{
    /// <summary>A recognizable callback result.</summary>
    private const int CallbackResult = 42;

    /// <summary>The expected count when both wait and drain fail.</summary>
    private const int ExpectedFailureCount = 2;

    /// <summary>The deadline for one dispatcher exchange.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The deadline for nested waits inside the test exchange.</summary>
    private static readonly TimeSpan NestedTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The interval used by the simulated native event pump.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(10);

    /// <summary>Caller-owned work runs directly when the caller already owns the dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallerAccessRunsInline()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        try
        {
            var operation = caller.Dispatcher.InvokeAsync(() =>
            {
                var bridge = CreateBridge(caller.Dispatcher, CancellationToken.None);
                var completed = bridge.TryInvoke(static () => Thread.CurrentThread, out var thread);
                return (completed, thread);
            });
            var result = await operation.Task.WaitAsync(Timeout);
            await Assert.That(result.completed).IsTrue();
            await Assert.That(result.thread).IsSameReferenceAs(caller.Dispatcher.Thread);
        }
        finally
        {
            await StopCaller(caller);
        }
    }

    /// <summary>A cancelled dialog never starts a new caller callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationBeforePostingSkipsCallback()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        var called = false;
        try
        {
            var result = await worker.InvokeAsync(() =>
                CreateBridge(caller.Dispatcher, new(canceled: true)).TryInvoke(() => called = true, out _)).WaitAsync(Timeout);
            await Assert.That(result).IsFalse();
            await Assert.That(called).IsFalse();
        }
        finally
        {
            await StopCaller(caller);
        }
    }

    /// <summary>A caller callback can synchronously request more worker work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackCanReenterWorkerDispatcher()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        using var deadline = new CancellationTokenSource(NestedTimeout);
        try
        {
            Thread? callbackThread = null;
            Thread? nestedThread = null;
            Task? nested = null;
            var result = await worker.InvokeAsync(() =>
            {
                var workerThread = Thread.CurrentThread;
                var bridge = CreateBridge(caller.Dispatcher, CancellationToken.None);
                var completed = bridge.TryInvoke(
                    () =>
                    {
                        callbackThread = Thread.CurrentThread;
                        nested = worker.InvokeAsync(() => nestedThread = Thread.CurrentThread);
                        if (!CallerWait.Wait(nested, deadline.Token))
                        {
                            throw new InvalidOperationException("The nested worker wait ended early.");
                        }

                        return CallbackResult;
                    },
                    out var value);
                return (completed, value, workerThread);
            }).WaitAsync(Timeout);
            await nested!.WaitAsync(Timeout);
            await Assert.That(result.completed).IsTrue();
            await Assert.That(result.value).IsEqualTo(CallbackResult);
            await Assert.That(callbackThread).IsSameReferenceAs(caller.Dispatcher.Thread);
            await Assert.That(nestedThread).IsSameReferenceAs(result.workerThread);
        }
        finally
        {
            await StopCaller(caller);
        }
    }

    /// <summary>Cancellation waits for a callback that already started before releasing its state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDrainsAnActiveCallback()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DispatcherFrame? callbackFrame = null;
        try
        {
            var operation = worker.InvokeAsync(() =>
            {
                var bridge = CreateBridge(caller.Dispatcher, cancellation.Token, () => draining.TrySetResult());
                return bridge.TryInvoke(
                    () =>
                    {
                        var frame = new DispatcherFrame(exitWhenRequested: false);
                        var timer = new DispatcherTimer { Interval = Timeout };
                        timer.Tick += (_, _) => frame.Continue = false;
                        _ = entered.TrySetResult(frame);
                        try
                        {
                            timer.Start();
                            Dispatcher.PushFrame(frame);
                        }
                        finally
                        {
                            timer.Stop();
                        }

                        return CallbackResult;
                    },
                    out _);
            });
            callbackFrame = await entered.Task.WaitAsync(Timeout);
            await cancellation.CancelAsync();
            await draining.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            callbackFrame.Continue = false;
            var completed = await operation.WaitAsync(Timeout);
            await Assert.That(completed).IsFalse();
        }
        finally
        {
            if (callbackFrame is not null)
            {
                callbackFrame.Continue = false;
            }

            await StopCaller(caller);
        }
    }

    /// <summary>Callback exceptions retain their identity across the dispatcher exchange.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackFailureReachesWorker()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        var expected = new InvalidOperationException("caller callback failed");
        Exception? observed = null;
        try
        {
            try
            {
                _ = await worker.InvokeAsync(() =>
                    CreateBridge(caller.Dispatcher, CancellationToken.None).TryInvoke<int>(() => throw expected, out _)).WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        finally
        {
            await StopCaller(caller);
        }
    }

    /// <summary>A dispatcher started-hook failure is not mistaken for cancellation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OperationStartFailureReachesWorker()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        var expected = new InvalidOperationException("operation start failed");
        DispatcherHookEventHandler handler = (_, _) => throw expected;
        caller.Dispatcher.Hooks.OperationStarted += handler;
        Exception? observed = null;
        try
        {
            try
            {
                _ = await worker.InvokeAsync(() =>
                    CreateBridge(caller.Dispatcher, CancellationToken.None).TryInvoke(static () => CallbackResult, out _)).WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        finally
        {
            caller.Dispatcher.Hooks.OperationStarted -= handler;
            await StopCaller(caller);
        }
    }

    /// <summary>A posting hook that throws after callback admission cannot release its active state early.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PostedHookFailureDrainsActiveCallback()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var expected = new InvalidOperationException("operation post failed");
        using var deadline = new CancellationTokenSource(NestedTimeout);
        DispatcherHookEventHandler handler = (_, _) =>
        {
            if (!CallerWait.Wait(entered.Task, deadline.Token))
            {
                throw new InvalidOperationException("The callback did not enter.");
            }

            throw expected;
        };
        caller.Dispatcher.Hooks.OperationPosted += handler;
        DispatcherFrame? callbackFrame = null;
        try
        {
            var operation = worker.InvokeAsync(() =>
                CreateBridge(caller.Dispatcher, CancellationToken.None, () => draining.TrySetResult()).TryInvoke(
                    () => HoldCaller(entered),
                    out _));
            callbackFrame = await entered.Task.WaitAsync(Timeout);
            await draining.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            callbackFrame.Continue = false;
            Exception? observed = null;
            try
            {
                _ = await operation.WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        finally
        {
            caller.Dispatcher.Hooks.OperationPosted -= handler;
            if (callbackFrame is not null)
            {
                callbackFrame.Continue = false;
            }

            await StopCaller(caller);
        }
    }

    /// <summary>Worker shutdown drains an already admitted caller callback without losing the shutdown request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDrainsActiveCallback()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        var worker = Executor.Start(static () => { });
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DispatcherFrame? callbackFrame = null;
        try
        {
            var operation = worker.InvokeAsync(() =>
                CreateBridge(caller.Dispatcher, CancellationToken.None, () => draining.TrySetResult()).TryInvoke(
                    () => HoldCaller(entered),
                    out _));
            callbackFrame = await entered.Task.WaitAsync(Timeout);
            var shutdown = worker.DisposeAsync().AsTask();
            await draining.Task.WaitAsync(Timeout);
            await Assert.That(shutdown.IsCompleted).IsFalse();
            callbackFrame.Continue = false;
            var completed = await operation.WaitAsync(Timeout);
            await shutdown.WaitAsync(Timeout);
            await Assert.That(completed).IsFalse();
        }
        finally
        {
            if (callbackFrame is not null)
            {
                callbackFrame.Continue = false;
            }

            try
            {
                await worker.DisposeAsync().AsTask().WaitAsync(Timeout);
            }
            finally
            {
                await StopCaller(caller);
            }
        }
    }

    /// <summary>A native-pump failure is reported only after the active callback has completed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrainDefersPumpFailureUntilCompletion()
    {
        await using var worker = Executor.Start(static () => { });
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pumped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var expected = new InvalidOperationException("native pump failed");
        var operation = worker.InvokeAsync(() =>
        {
            DrainLoop.Run(() => finished.Task.IsCompleted, () =>
            {
                _ = pumped.TrySetResult();
                throw expected;
            });
            return true;
        });
        try
        {
            await pumped.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            _ = finished.TrySetResult();
            Exception? observed = null;
            try
            {
                _ = await operation.WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        finally
        {
            _ = finished.TrySetResult();
        }
    }

    /// <summary>A dispatcher hook failure cannot release an active callback before it finishes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrainDefersDispatcherFailureUntilCompletion()
    {
        await using var worker = Executor.Start(static () => { });
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var faulted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var expected = new InvalidOperationException("worker hook failed");
        var operation = worker.InvokeAsync(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            DispatcherHookEventHandler? handler = null;
            handler = (_, _) =>
            {
                dispatcher.Hooks.OperationPosted -= handler;
                _ = faulted.TrySetResult();
                throw expected;
            };
            dispatcher.Hooks.OperationPosted += handler;
            try
            {
                DrainLoop.Run(() => finished.Task.IsCompleted, static () => { });
                return true;
            }
            finally
            {
                dispatcher.Hooks.OperationPosted -= handler;
            }
        });
        try
        {
            await faulted.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            _ = finished.TrySetResult();
            Exception? observed = null;
            try
            {
                _ = await operation.WaitAsync(Timeout);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        finally
        {
            _ = finished.TrySetResult();
        }
    }

    /// <summary>Wait and drain failures are both retained after the active caller returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaitAndDrainFailuresAreBothReported()
    {
        var caller = await StartCaller().WaitAsync(Timeout);
        await using var worker = Executor.Start(static () => { });
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var waitFailure = new InvalidOperationException("wait failed");
        var drainFailure = new InvalidOperationException("drain failed");
        DispatcherFrame? callbackFrame = null;
        try
        {
            var operation = worker.InvokeAsync(() =>
            {
                var bridge = new Bridge(
                    caller.Dispatcher,
                    static () => false,
                    completed =>
                    {
                        _ = Pump(() => entered.Task.IsCompleted || completed(), CancellationToken.None);
                        throw waitFailure;
                    },
                    completed =>
                    {
                        _ = draining.TrySetResult();
                        DrainLoop.Run(completed, static () => { });
                        throw drainFailure;
                    });
                return bridge.TryInvoke(() => HoldCaller(entered), out _);
            });
            callbackFrame = await entered.Task.WaitAsync(Timeout);
            await draining.Task.WaitAsync(Timeout);
            await Assert.That(operation.IsCompleted).IsFalse();
            callbackFrame.Continue = false;
            AggregateException? observed = null;
            try
            {
                _ = await operation.WaitAsync(Timeout);
            }
            catch (AggregateException exception)
            {
                observed = exception;
            }

            await Assert.That(observed).IsNotNull();
            await Assert.That(observed!.InnerExceptions.Count).IsEqualTo(ExpectedFailureCount);
            await Assert.That(observed.InnerExceptions[0]).IsSameReferenceAs(waitFailure);
            await Assert.That(observed.InnerExceptions[1]).IsSameReferenceAs(drainFailure);
        }
        finally
        {
            if (callbackFrame is not null)
            {
                callbackFrame.Continue = false;
            }

            await StopCaller(caller);
        }
    }

    /// <summary>Holds the caller in a bounded nested frame for lifecycle tests.</summary>
    /// <param name="entered">Receives the active callback frame.</param>
    /// <returns>The callback result.</returns>
    private static int HoldCaller(TaskCompletionSource<DispatcherFrame> entered)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false);
        var timer = new DispatcherTimer { Interval = Timeout };
        timer.Tick += (_, _) => frame.Continue = false;
        _ = entered.TrySetResult(frame);
        try
        {
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }

        return CallbackResult;
    }

    /// <summary>Creates a bridge using a managed dispatcher frame in place of the GTK pump.</summary>
    /// <param name="caller">The caller dispatcher.</param>
    /// <param name="token">The dialog cancellation token.</param>
    /// <param name="onDrain">Signals the start of an uncancelled drain.</param>
    /// <returns>The test bridge.</returns>
    private static Bridge CreateBridge(Dispatcher caller, CancellationToken token, Action? onDrain = null) =>
        new(caller, () => token.IsCancellationRequested, completed => Pump(completed, token), completed =>
        {
            onDrain?.Invoke();
            DrainLoop.Run(completed, static () => { });
        });

    /// <summary>Pumps the worker dispatcher until completion, cancellation or a bounded test deadline.</summary>
    /// <param name="completed">The completion predicate.</param>
    /// <param name="token">The cancellation signal.</param>
    /// <returns>Whether the predicate became true.</returns>
    private static bool Pump(Func<bool> completed, CancellationToken token)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var started = Stopwatch.GetTimestamp();
        var timer = new DispatcherTimer { Interval = Interval };
        timer.Tick += (_, _) =>
        {
            if (!completed() && !token.IsCancellationRequested && !dispatcher.HasShutdownStarted && Stopwatch.GetElapsedTime(started) < Timeout)
            {
                return;
            }

            frame.Continue = false;
        };
        try
        {
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }

        if (!completed() && !token.IsCancellationRequested && !dispatcher.HasShutdownStarted)
        {
            throw new TimeoutException("The test dispatcher did not complete its exchange.");
        }

        return completed();
    }

    /// <summary>Starts a separate application caller dispatcher.</summary>
    /// <returns>The running dispatcher and its termination task.</returns>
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

    /// <summary>Stops a caller dispatcher after the worker exchange ends.</summary>
    /// <param name="caller">The caller and its termination task.</param>
    /// <returns>The asynchronous shutdown.</returns>
    private static async Task StopCaller((Dispatcher Dispatcher, Task Stopped) caller)
    {
        caller.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        await caller.Stopped.WaitAsync(Timeout);
    }
}
