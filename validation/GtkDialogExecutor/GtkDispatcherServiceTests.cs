// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using CallerWait = Microsoft.Win32.GtkDialogCallerWait;
using Service = Microsoft.Win32.GtkDispatcherService;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Exercises synchronous caller pumping and the shared worker lifecycle without native GTK.</summary>
public sealed class GtkDispatcherServiceTests
{
    /// <summary>The deadline for each dispatcher scenario.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A disabled caller dispatcher rejects the request before worker work is admitted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledCallerDoesNotQueueWorker()
    {
        await using var service = new Service(static () => { }, static () => { });
        var invoked = false;
        var error = await RunOnThread(() =>
        {
            using var disabled = Dispatcher.CurrentDispatcher.DisableProcessing();
            try
            {
                _ = service.Invoke(() =>
                {
                    invoked = true;
                    return true;
                });
                return null;
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        }).WaitAsync(Timeout);

        await Assert.That(error).IsNotNull();
        await Assert.That(await service.InvokeAsync(static () => true).WaitAsync(Timeout)).IsTrue();
        await Assert.That(invoked).IsFalse();
    }

    /// <summary>A failed caller pump cancels worker work and waits for its cleanup before rethrowing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PumpFailureCancelsAndDrainsWorker()
    {
        var expected = new InvalidOperationException("caller pump failed");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleaned = false;
        var cancelled = false;
        await using var service = new Service(static () => { }, () =>
        {
            if (!entered.Task.IsCompleted)
            {
                return;
            }

            throw expected;
        });
        var observed = await RunOnThread(() =>
        {
            try
            {
                _ = service.Invoke(token =>
                {
                    _ = entered.TrySetResult();
                    cancelled = token.WaitHandle.WaitOne(Timeout);
                    cleaned = true;
                    return token.IsCancellationRequested;
                });
                return null;
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        }).WaitAsync(Timeout);

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(cancelled).IsTrue();
        await Assert.That(cleaned).IsTrue();
    }

    /// <summary>Caller and worker failures are both reported after cancellation and cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PumpAndWorkerFailuresAreBothPreserved()
    {
        const int expectedFailureCount = 2;
        var callerFailure = new InvalidOperationException("caller pump failed");
        var workerFailure = new IOException("worker cleanup failed");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = false;
        await using var service = new Service(static () => { }, () =>
        {
            if (!entered.Task.IsCompleted)
            {
                return;
            }

            throw callerFailure;
        });
        var observed = await RunOnThread(() =>
        {
            try
            {
                _ = service.Invoke<bool>(token =>
                {
                    _ = entered.TrySetResult();
                    cancelled = token.WaitHandle.WaitOne(Timeout);
                    throw workerFailure;
                });
                return null;
            }
            catch (AggregateException exception)
            {
                return exception;
            }
        }).WaitAsync(Timeout);

        await Assert.That(observed).IsNotNull();
        await Assert.That(cancelled).IsTrue();
        await Assert.That(observed!.InnerExceptions.Count).IsEqualTo(expectedFailureCount);
        await Assert.That(observed.InnerExceptions[0]).IsSameReferenceAs(callerFailure);
        await Assert.That(observed.InnerExceptions[1]).IsSameReferenceAs(workerFailure);
    }

    /// <summary>A caller exception during shutdown must not prevent worker cleanup from reaching the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownFailureStillDrainsCallerCleanup()
    {
        var expected = new InvalidOperationException("caller shutdown failure");
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var failed = new ManualResetEventSlim();
        var cleaned = false;
        var shutdownFinished = false;
        DispatcherOperation? failedOperation = null;
        await using var service = new Service(static () => { }, static () => { });
        var result = RunOnThread(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            caller.ShutdownStarted += (_, _) => failedOperation = caller.BeginInvoke(
                () =>
                {
                    failed.Set();
                    throw expected;
                },
                DispatcherPriority.Send);
            _ = ready.TrySetResult(caller);
            try
            {
                _ = service.Invoke(token =>
                {
                    _ = entered.TrySetResult();
                    _ = token.WaitHandle.WaitOne(Timeout);
                    _ = failed.Wait(Timeout, CancellationToken.None);
                    var operation = caller.InvokeAsync(() => cleaned = true);
                    using var deadline = new CancellationTokenSource(Timeout);
                    return CallerWait.Wait(operation.Task, deadline.Token);
                });
                return null;
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
            finally
            {
                shutdownFinished = caller.HasShutdownFinished;
            }
        });
        var dispatcher = await ready.Task.WaitAsync(Timeout);
        await entered.Task.WaitAsync(Timeout);
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        var observed = await result.WaitAsync(Timeout);
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(failedOperation!.Task.Exception!.InnerException).IsSameReferenceAs(expected);
        await Assert.That(cleaned).IsTrue();
        await Assert.That(shutdownFinished).IsTrue();
    }

    /// <summary>Failed initialization can be retried without replacing the worker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFailureCanBeRetried()
    {
        var attempts = 0;
        Thread? first = null;
        var expected = new InvalidOperationException("initialization failed");
        await using var service = new Service(
            () =>
            {
                first ??= Thread.CurrentThread;
                attempts++;
                if (attempts != 1)
                {
                    return;
                }

                throw expected;
            },
            static () => { });
        Exception? observed = null;
        try
        {
            _ = await service.InvokeAsync(static () => true).WaitAsync(Timeout);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var worker = await service.InvokeAsync(static () => Thread.CurrentThread).WaitAsync(Timeout);
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(worker).IsSameReferenceAs(first);
    }

    /// <summary>A caller callback can synchronously reenter the shared worker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SynchronousCallerPumpsReentrantWork()
    {
        await using var service = new Service(static () => { }, static () => { });
        using var deadline = new CancellationTokenSource(Timeout);
        var result = await RunOnThread(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            Thread? callbackThread = null;
            Thread? nestedThread = null;
            var workerThread = service.Invoke(() =>
            {
                var worker = Thread.CurrentThread;
                var callback = caller.InvokeAsync(() =>
                {
                    callbackThread = Thread.CurrentThread;
                    nestedThread = service.Invoke(static () => Thread.CurrentThread);
                }).Task;
                if (!CallerWait.Wait(callback, deadline.Token))
                {
                    throw new TimeoutException("The caller callback did not complete.");
                }

                return worker;
            });
            return (caller.Thread, callbackThread, workerThread, nestedThread);
        }).WaitAsync(Timeout);
        await Assert.That(result.callbackThread).IsSameReferenceAs(result.Thread);
        await Assert.That(result.nestedThread).IsSameReferenceAs(result.workerThread);
        await Assert.That(result.workerThread).IsNotSameReferenceAs(result.Thread);
    }

    /// <summary>Caller shutdown cancels the worker and waits for native cleanup before returning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallerShutdownWaitsForWorkerCleanup()
    {
        await using var service = new Service(static () => { }, static () => { });
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleaned = false;
        var result = RunOnThread(() =>
        {
            _ = ready.TrySetResult(Dispatcher.CurrentDispatcher);
            return service.Invoke(token =>
            {
                var frame = new DispatcherFrame(exitWhenRequested: false);
                var timer = new DispatcherTimer { Interval = Timeout };
                timer.Tick += (_, _) => frame.Continue = false;
                using var registration = token.UnsafeRegister(static state => ((DispatcherFrame)state!).Continue = false, frame);
                _ = entered.TrySetResult();
                try
                {
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                }
                finally
                {
                    timer.Stop();
                }

                cleaned = true;
                return token.IsCancellationRequested;
            });
        });
        var caller = await ready.Task.WaitAsync(Timeout);
        await entered.Task.WaitAsync(Timeout);
        caller.BeginInvokeShutdown(DispatcherPriority.Send);
        var cancelled = await result.WaitAsync(Timeout);
        await Assert.That(cancelled).IsTrue();
        await Assert.That(cleaned).IsTrue();
    }

    /// <summary>Work admitted from a shutdown handler remains usable until that handler returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkStartedInsideShutdownHandlerIsNotPrematurelyCancelled()
    {
        using var pumped = new ManualResetEventSlim();
        await using var service = new Service(static () => { }, pumped.Set);
        using var deadline = new CancellationTokenSource(Timeout);
        var observation = await RunOnThread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var cancelled = true;
            var callbackOnCaller = false;
            dispatcher.ShutdownStarted += (_, _) =>
            {
                cancelled = service.Invoke(token =>
                {
                    var callback = dispatcher.InvokeAsync(() => callbackOnCaller = dispatcher.CheckAccess()).Task;
                    if (!CallerWait.Wait(callback, deadline.Token))
                    {
                        throw new TimeoutException("The shutdown handler did not process its callback.");
                    }

                    if (!pumped.Wait(Timeout, CancellationToken.None))
                    {
                        throw new TimeoutException("The shutdown handler did not pump its caller.");
                    }

                    return token.IsCancellationRequested;
                });
            };
            dispatcher.InvokeShutdown();
            return (cancelled, callbackOnCaller, dispatcher.HasShutdownFinished);
        }).WaitAsync(Timeout);

        await Assert.That(observation.cancelled).IsFalse();
        await Assert.That(observation.callbackOnCaller).IsTrue();
        await Assert.That(observation.HasShutdownFinished).IsTrue();
        await Assert.That(pumped.IsSet).IsTrue();
    }

    /// <summary>A cancelled operation cannot pump its caller windows from a later shutdown handler's nested frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelledOperationDoesNotPumpDuringLaterShutdownHandler()
    {
        var observing = false;
        var stalePumps = 0;
        var nestedTicks = 0;
        var cleaned = false;
        using var releaseCleanup = new ManualResetEventSlim();
        await using var service = new Service(static () => { }, () =>
        {
            if (!observing)
            {
                return;
            }

            stalePumps++;
        });
        var actual = await RunOnThread(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            var cancelled = service.Invoke(token =>
            {
                _ = caller.BeginInvoke(() =>
                {
                    caller.ShutdownStarted += (_, _) =>
                    {
                        PumpShutdownFrame(
                            () => observing = true,
                            () =>
                            {
                                observing = false;
                                releaseCleanup.Set();
                            },
                            () => nestedTicks++);
                    };
                    caller.InvokeShutdown();
                });
                var signalled = token.WaitHandle.WaitOne(Timeout);
                if (!releaseCleanup.Wait(Timeout, CancellationToken.None))
                {
                    throw new TimeoutException("The later shutdown handler did not finish.");
                }

                cleaned = true;
                return signalled && token.IsCancellationRequested;
            });
            return (cancelled, caller.HasShutdownFinished);
        }).WaitAsync(Timeout);
        await Assert.That(actual.cancelled).IsTrue();
        await Assert.That(actual.HasShutdownFinished).IsTrue();
        await Assert.That(nestedTicks).IsEqualTo(1);
        await Assert.That(cleaned).IsTrue();
        await Assert.That(stalePumps).IsEqualTo(0);
    }

    /// <summary>Pumps long enough to exercise the existing service timer inside a shutdown handler.</summary>
    /// <param name="entered">Starts observation.</param>
    /// <param name="finished">Ends observation and releases worker cleanup.</param>
    /// <param name="ticked">Records the nested timer firing.</param>
    private static void PumpShutdownFrame(Action entered, Action finished, Action ticked)
    {
        const int nestedPumpMilliseconds = 100;
        var frame = new DispatcherFrame(exitWhenRequested: false);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(nestedPumpMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticked();
            frame.Continue = false;
        };
        entered();
        try
        {
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
            finished();
        }
    }

    /// <summary>Runs a synchronous caller on an isolated dispatcher thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The caller operation.</param>
    /// <returns>The result or original exception.</returns>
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
