// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Retains an active caller callback until it finishes, even during worker shutdown.</summary>
internal static class GtkDialogDrainLoop
{
    /// <summary>The interval between native pump slices in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>Pumps the dispatcher and native work until an admitted callback has returned.</summary>
    /// <param name="completed">A nonthrowing completion check that remains true once finished.</param>
    /// <param name="pump">A bounded native event slice.</param>
    /// <param name="onFailure">Optionally cancels admitted work when caller pumping fails.</param>
    /// <remarks>The worker must retain an outer dispatcher frame until this drain returns.</remarks>
    internal static void Run(Func<bool> completed, Action pump, Action? onFailure = null)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false);
        ExceptionDispatchInfo? failure = null;
        var pumpFailed = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) =>
        {
            if (!completed() && !pumpFailed)
            {
                try
                {
                    pump();
                }
                catch (Exception exception)
                {
                    failure ??= RecordFailure(exception, onFailure);
                    pumpFailed = true;
                }
            }

            if (!completed())
            {
                return;
            }

            frame.Continue = false;
        };
        try
        {
            PumpUntilCompleted(completed, frame, timer, onFailure, ref failure);
        }
        finally
        {
            failure = StopTimer(timer, failure);
        }

        failure?.Throw();
    }

    /// <summary>Retries dispatcher entry while retaining ownership after timer startup failures.</summary>
    /// <param name="completed">The admitted operation's completion check.</param>
    /// <param name="frame">The frame retained until completion.</param>
    /// <param name="timer">The native pump timer.</param>
    /// <param name="onFailure">The cancellation action.</param>
    /// <param name="failure">The first pump failure and subsequent cleanup failures.</param>
    private static void PumpUntilCompleted(
        Func<bool> completed,
        DispatcherFrame frame,
        DispatcherTimer timer,
        Action? onFailure,
        ref ExceptionDispatchInfo? failure)
    {
        while (!completed())
        {
            try
            {
                timer.Start();
                Dispatcher.PushFrame(frame);
            }
            catch (Exception exception)
            {
                failure ??= RecordFailure(exception, onFailure);

                // Start can register the timer before a host clock throws. Remove that
                // partial registration before retrying without releasing admitted work.
                if (!timer.IsEnabled)
                {
                    failure = StopTimer(timer, failure);
                }
            }
        }
    }

    /// <summary>Stops a timer while retaining both the original and cleanup failures.</summary>
    /// <param name="timer">The timer to stop.</param>
    /// <param name="failure">The earlier failure, if any.</param>
    /// <returns>The preserved failure state.</returns>
    private static ExceptionDispatchInfo? StopTimer(DispatcherTimer timer, ExceptionDispatchInfo? failure)
    {
        try
        {
            timer.Stop();
            return failure;
        }
        catch (Exception cleanupFailure)
        {
            var exception = failure is null
                ? cleanupFailure
                : new AggregateException(failure.SourceException, cleanupFailure);
            return ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Cancels admitted work and retains both failures if cancellation itself fails.</summary>
    /// <param name="exception">The original caller failure.</param>
    /// <param name="onFailure">The optional cancellation action.</param>
    /// <returns>The exception to rethrow after cleanup.</returns>
    private static ExceptionDispatchInfo RecordFailure(Exception exception, Action? onFailure)
    {
        try
        {
            onFailure?.Invoke();
            return ExceptionDispatchInfo.Capture(exception);
        }
        catch (Exception cancellationFailure)
        {
            return ExceptionDispatchInfo.Capture(new AggregateException(exception, cancellationFailure));
        }
    }
}
