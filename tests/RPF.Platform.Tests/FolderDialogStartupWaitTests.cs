// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks responsive startup waiting without native platform windows.</summary>
public sealed class FolderDialogStartupWaitTests
{
    /// <summary>Bounds isolated dispatcher scenarios.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Already completed work needs no platform pumping.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReadyWorkSkipsPump()
    {
        var result = RunOnOwner(static () =>
        {
            var calls = 0;
            var ready = FolderDialogStartupWait.Run(static () => true, () => calls++, default);
            return (ready, calls);
        });
        await Assert.That(result.ready).IsTrue();
        await Assert.That(result.calls).IsEqualTo(0);
    }

    /// <summary>Closed owners and stopped dispatchers skip both callbacks.</summary>
    /// <param name="shutdown">Whether dispatcher shutdown causes the stop.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnavailableOwnerSkipsWork(bool shutdown)
    {
        var result = RunOnOwner(() =>
        {
            if (shutdown)
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }

            var calls = 0;
            var ready = FolderDialogStartupWait.Run(
                () =>
                {
                    calls++;
                    return true;
                },
                () => calls++,
                new(!shutdown));
            return (ready, calls);
        });
        await Assert.That(result.ready).IsFalse();
        await Assert.That(result.calls).IsEqualTo(0);
    }

    /// <summary>Pending startup pumps multiple responsive ticks and ignores frame exit requests.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PendingWorkSurvivesExitRequests()
    {
        const int ExpectedPumps = 3;
        var result = RunOnOwner(static () =>
        {
            var calls = 0;
            var ready = FolderDialogStartupWait.Run(
                () => calls == ExpectedPumps,
                () =>
                {
                    calls++;
                    Dispatcher.ExitAllFrames();
                },
                default);
            return (ready, calls);
        });
        await Assert.That(result.ready).IsTrue();
        await Assert.That(result.calls).IsEqualTo(ExpectedPumps);
    }

    /// <summary>Owner closure during a pump skips readiness and stops further ticks.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationDuringPumpStopsWaiting()
    {
        var result = RunOnOwner(static () =>
        {
            using var owner = new CancellationTokenSource();
            var checks = 0;
            var calls = 0;
            var ready = FolderDialogStartupWait.Run(
                () =>
                {
                    checks++;
                    return false;
                },
                () =>
                {
                    calls++;
                    owner.Cancel();
                },
                owner.Token);
            return (ready, calls, checks);
        });
        await Assert.That(result.ready).IsFalse();
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.checks).IsEqualTo(1);
    }

    /// <summary>An owner can close while accepted history is blocked in filesystem I/O.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BlockedHistoryWriteDoesNotPreventOwnerClosure()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var exited = new ManualResetEventSlim();
        var store = new DialogClientStateStore(null, "history-pump-test", static _ => null, (client, path) =>
        {
            _ = client;
            _ = path;
            entered.Set();
            try
            {
                _ = release.Wait(Timeout);
                return true;
            }
            finally
            {
                exited.Set();
            }
        });

        try
        {
            var result = RunOnOwner(() =>
            {
                using var owner = new CancellationTokenSource();
                using var commit = new FolderDialogHistoryCommit(new(store), Guid.NewGuid(), Path.GetFullPath("folder"));
                var pumps = 0;
                var ready = FolderDialogStartupWait.Run(
                    commit.TryTake,
                    () =>
                    {
                        pumps++;
                        CancelWhenEntered(entered, owner);
                    },
                    owner.Token);
                return (ready, pumps, writing: entered.IsSet);
            });
            await Assert.That(result.ready).IsFalse();
            await Assert.That(result.pumps).IsGreaterThan(0);
            await Assert.That(result.writing).IsTrue();
        }
        finally
        {
            release.Set();
            _ = exited.Wait(Timeout);
        }
    }

    /// <summary>Dispatcher shutdown while waiting returns cancellation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShutdownDuringPumpStopsWaiting()
    {
        var result = RunOnOwner(static () => FolderDialogStartupWait.Run(static () => false, Dispatcher.CurrentDispatcher.InvokeShutdown, default));
        await Assert.That(result).IsFalse();
    }

    /// <summary>Errors remain observable even when the dispatcher handles exceptions.</summary>
    /// <param name="readiness">Whether readiness throws after the initial pending check.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackFailurePreservesException(bool readiness)
    {
        var expected = new InvalidOperationException("startup callback failed");
        var observed = RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.UnhandledException += static (_, args) => args.Handled = true;
            var checks = 0;
            try
            {
                _ = FolderDialogStartupWait.Run(
                    () =>
                    {
                        var initialCheck = checks == 0;
                        checks++;
                        return initialCheck ? false : throw expected;
                    },
                    () =>
                    {
                        if (readiness)
                        {
                            return;
                        }

                        throw expected;
                    },
                    default);
                return null;
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        });
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Nested dispatcher frames do not reenter the platform pump and completion stops its timer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedFramesDoNotReenterOrLeaveStartupTimerRunning()
    {
        const int FrameMilliseconds = 40;
        var result = RunOnOwner(static () =>
        {
            var calls = 0;
            var depth = 0;
            var maximumDepth = 0;
            void RunBriefFrame()
            {
                var frame = new DispatcherFrame();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(FrameMilliseconds) };
                timer.Tick += (_, _) => frame.Continue = false;
                timer.Start();
                try
                {
                    Dispatcher.PushFrame(frame);
                }
                finally
                {
                    timer.Stop();
                }
            }

            var ready = FolderDialogStartupWait.Run(
                () => calls > 0,
                () =>
                {
                    calls++;
                    depth++;
                    maximumDepth = Math.Max(maximumDepth, depth);
                    RunBriefFrame();
                    depth--;
                },
                default);
            RunBriefFrame();
            return (ready, calls, maximumDepth);
        });
        await Assert.That(result.ready).IsTrue();
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.maximumDepth).IsEqualTo(1);
    }

    /// <summary>Cancels the owner after the writer has entered its blocking operation.</summary>
    /// <param name="entered">The worker entry signal.</param>
    /// <param name="owner">The owner closure source.</param>
    private static void CancelWhenEntered(ManualResetEventSlim entered, CancellationTokenSource owner)
    {
        if (!entered.IsSet)
        {
            return;
        }

        owner.Cancel();
    }

    /// <summary>Runs a scenario on a dedicated dispatcher thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The operation.</param>
    /// <returns>The result.</returns>
    private static T RunOnOwner<T>(Func<T> scenario)
    {
        Exception? failure = null;
        T result = default!;
        var thread = new Thread(() =>
        {
            try
            {
                result = scenario();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(Timeout))
        {
            throw new TimeoutException("The startup wait did not finish.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
