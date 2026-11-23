// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks ownership when the caller cannot start its drain timer.</summary>
public sealed class GtkDialogDrainSetupFailureTests
{
    /// <summary>The maximum wait for each worker cleanup stage.</summary>
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The deadline for the complete caller scenario.</summary>
    private static readonly TimeSpan ScenarioTimeout = TimeSpan.FromSeconds(10);

    /// <summary>A failed timer start cancels worker work and retains caller cleanup until it completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TimerStartFailureDrainsWorkerAndCallerCleanup()
    {
        var expected = new InvalidOperationException("drain timer clock failed");
        var completed = new TaskCompletionSource<(Exception? Error, bool Cleaned)>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var service = new GtkDispatcherService(static () => { }, static () => { });
        var thread = new Thread(() =>
        {
            var current = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
            var previous = current.GetValue(null);
            var dispatcher = new Dispatcher(new FailingOnceClock(expected));
            current.SetValue(null, dispatcher);
            var cleaned = false;
            Exception? observed = null;
            try
            {
                _ = service.Invoke(token =>
                {
                    if (!token.WaitHandle.WaitOne(WorkerTimeout))
                    {
                        throw new TimeoutException("The timer setup failure did not cancel worker work.");
                    }

                    using var deadline = new CancellationTokenSource(WorkerTimeout);
                    if (GtkDialogCallerWait.Wait(dispatcher.InvokeAsync(() => cleaned = true).Task, deadline.Token))
                    {
                        return true;
                    }

                    throw new TimeoutException("The caller did not drain worker cleanup.");
                });
            }
            catch (Exception exception)
            {
                observed = exception;
            }
            finally
            {
                dispatcher.InvokeShutdown();
                current.SetValue(null, previous);
                _ = completed.TrySetResult((observed, cleaned));
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completed.Task.WaitAsync(ScenarioTimeout);
        await Assert.That(result.Error).IsSameReferenceAs(expected);
        await Assert.That(result.Cleaned).IsTrue();
    }

    /// <summary>Fails timer startup once and then supplies the normal monotonic clock.</summary>
    /// <param name="failure">The timer startup failure.</param>
    private sealed class FailingOnceClock(Exception failure) : TimeProvider
    {
        /// <summary>The remaining injected failure.</summary>
        private Exception? _failure = failure;

        /// <inheritdoc />
        public override long TimestampFrequency => TimeProvider.System.TimestampFrequency;

        /// <inheritdoc />
        public override long GetTimestamp()
        {
            if (Interlocked.Exchange(ref _failure, null) is { } exception)
            {
                throw exception;
            }

            return TimeProvider.System.GetTimestamp();
        }
    }
}
