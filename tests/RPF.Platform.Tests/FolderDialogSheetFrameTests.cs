// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Exercises the dispatcher lifetime used by a native folder sheet.</summary>
public sealed class FolderDialogSheetFrameTests
{
    /// <summary>Bounds isolated dispatcher-thread tests.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>An exit request leaves the sheet active until native completion.</summary>
    /// <param name="accepted">The eventual native response.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExitRequestDoesNotCancelSheet(bool accepted)
    {
        var observed = RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var outer = new DispatcherFrame();
            var active = false;
            var completed = false;
            var result = false;
            var hides = 0;
            _ = dispatcher.BeginInvoke(() =>
            {
                using var sheet = new FolderDialogSheetFrame();
                var completion = new FolderDialogCompletion(() => sheet.Frame.Continue = false);
                _ = dispatcher.BeginInvoke(() =>
                {
                    Dispatcher.ExitAllFrames();
                    active = sheet.Frame.Continue && !outer.Continue;
                });
                _ = dispatcher.BeginInvoke(() => completion.Complete(accepted));
                var timer = new DispatcherTimer { Interval = ThreadTimeout };
                sheet.Run(timer);
                timer.Stop();
                completed = completion.Completed;
                result = completion.Finish(() => hides++);
            });
            Dispatcher.PushFrame(outer);
            return (active, completed, result, hides);
        });

        await Assert.That(observed.active).IsTrue();
        await Assert.That(observed.completed).IsTrue();
        await Assert.That(observed.result).IsEqualTo(accepted);
        await Assert.That(observed.hides).IsEqualTo(1);
    }

    /// <summary>Dispatcher shutdown terminates the sheet frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownStopsSheet()
    {
        var stopped = RunOnOwner(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            using var sheet = new FolderDialogSheetFrame();
            _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
            var timer = new DispatcherTimer { Interval = ThreadTimeout };
            sheet.Run(timer);
            timer.Stop();
            return !sheet.Frame.Continue && dispatcher.HasShutdownFinished;
        });

        await Assert.That(stopped).IsTrue();
    }

    /// <summary>Owner cancellation stops the frame even without a native completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerCancellationStopsSheet()
    {
        var stopped = RunOnOwner(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            using var sheet = new FolderDialogSheetFrame();
            using var cancellation = new CancellationTokenSource();
            using var registration = cancellation.Token.Register(static state => ((DispatcherFrame)state!).Continue = false, sheet.Frame);
            _ = dispatcher.BeginInvoke(cancellation.Cancel);
            var timer = new DispatcherTimer { Interval = ThreadTimeout };
            sheet.Run(timer);
            timer.Stop();
            return !sheet.Frame.Continue && cancellation.IsCancellationRequested;
        });

        await Assert.That(stopped).IsTrue();
    }

    /// <summary>A sheet frame created after shutdown is already stopped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlreadyStoppedDispatcherStopsSheet()
    {
        var stopped = RunOnOwner(static () =>
        {
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            using var sheet = new FolderDialogSheetFrame();
            var timer = new DispatcherTimer { Interval = ThreadTimeout };
            sheet.Run(timer);
            return !sheet.Frame.Continue && !timer.IsEnabled;
        });

        await Assert.That(stopped).IsTrue();
    }

    /// <summary>Synchronous completion does not start the timer or enter the dispatcher frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SynchronousCompletionSkipsPump()
    {
        var observed = RunOnOwner(static () =>
        {
            using var sheet = new FolderDialogSheetFrame();
            var completion = new FolderDialogCompletion(() => sheet.Frame.Continue = false);
            var timer = new DispatcherTimer { Interval = ThreadTimeout };
            completion.Complete(true);
            sheet.Run(timer);
            return (completion.Completed, timer.IsEnabled);
        });

        await Assert.That(observed.Completed).IsTrue();
        await Assert.That(observed.IsEnabled).IsFalse();
    }

    /// <summary>Disposing a completed sheet removes its shutdown observer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalDetachesShutdownObserver()
    {
        var detached = RunOnOwner(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var sheet = new FolderDialogSheetFrame();
            sheet.Dispose();
            dispatcher.InvokeShutdown();
            return sheet.Frame.Continue;
        });

        await Assert.That(detached).IsTrue();
    }

    /// <summary>Runs a scenario on an isolated dispatcher owner thread.</summary>
    /// <typeparam name="T">The value produced by the scenario.</typeparam>
    /// <param name="scenario">The scenario to execute.</param>
    /// <returns>The scenario result.</returns>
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
        if (!thread.Join(ThreadTimeout))
        {
            throw new TimeoutException("The sheet frame test did not finish.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
