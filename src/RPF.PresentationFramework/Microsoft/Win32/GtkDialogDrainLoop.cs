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
    /// <remarks>The worker must retain an outer dispatcher frame until this drain returns.</remarks>
    internal static void Run(Func<bool> completed, Action pump)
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
                    failure ??= ExceptionDispatchInfo.Capture(exception);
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
            if (!completed())
            {
                timer.Start();
                while (!completed())
                {
                    try
                    {
                        Dispatcher.PushFrame(frame);
                    }
                    catch (Exception exception)
                    {
                        failure ??= ExceptionDispatchInfo.Capture(exception);
                    }
                }
            }
        }
        finally
        {
            timer.Stop();
        }

        failure?.Throw();
    }
}
