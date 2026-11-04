// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.Platform;

/// <summary>Waits for folder startup work while servicing the owner dispatcher.</summary>
internal static class FolderDialogStartupWait
{
    /// <summary>Interval between readiness checks.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(10);

    /// <summary>Runs the owner-thread pump until startup completes or its owner closes.</summary>
    /// <param name="tryReady">Consumes the startup result when ready.</param>
    /// <param name="pump">Services platform windows and native events on the owner thread.</param>
    /// <param name="ownerClosed">Signals committed owner closure.</param>
    /// <returns>Whether startup completed while the owner and dispatcher remained available.</returns>
    internal static bool Run(Func<bool> tryReady, Action pump, CancellationToken ownerClosed)
    {
        ArgumentNullException.ThrowIfNull(tryReady);
        ArgumentNullException.ThrowIfNull(pump);
        var dispatcher = Dispatcher.CurrentDispatcher;
        if (ownerClosed.IsCancellationRequested || dispatcher.HasShutdownStarted)
        {
            return false;
        }

        if (tryReady())
        {
            return !ownerClosed.IsCancellationRequested && !dispatcher.HasShutdownStarted;
        }

        using var frame = new FolderDialogSheetFrame();
        using var registration = ownerClosed.Register(static state => ((DispatcherFrame)state!).Continue = false, frame.Frame);
        var timer = new DispatcherTimer { Interval = PollInterval };
        var state = new WaitState(frame.Frame, dispatcher, tryReady, pump, ownerClosed);
        timer.Tick += state.Tick;
        try
        {
            frame.Run(timer);
        }
        finally
        {
            timer.Stop();
            timer.Tick -= state.Tick;
        }

        state.ThrowIfFailed();
        return state.Completed && !ownerClosed.IsCancellationRequested && !dispatcher.HasShutdownStarted;
    }

    /// <summary>Owns a wait's reentrancy guard and deferred callback failure.</summary>
    /// <param name="frame">The dispatcher frame to stop.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="tryReady">Consumes a completed startup result.</param>
    /// <param name="pump">Services platform windows and native events.</param>
    /// <param name="ownerClosed">Signals committed owner closure.</param>
    private sealed class WaitState(DispatcherFrame frame, Dispatcher dispatcher, Func<bool> tryReady, Action pump, CancellationToken ownerClosed)
    {
        /// <summary>The first owner-thread callback error.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Whether this timer is already executing.</summary>
        private bool _running;

        /// <summary>Gets whether a startup result was consumed.</summary>
        internal bool Completed { get; private set; }

        /// <summary>Checks the platform and the preflight without reentering the timer.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer event.</param>
        internal void Tick(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (_running || !frame.Continue)
            {
                return;
            }

            _running = true;
            try
            {
                pump();
                if (!ownerClosed.IsCancellationRequested && !dispatcher.HasShutdownStarted && tryReady())
                {
                    Completed = true;
                    frame.Continue = false;
                }
            }
            catch (Exception exception)
            {
                _failure = ExceptionDispatchInfo.Capture(exception);
                frame.Continue = false;
            }
            finally
            {
                _running = false;
            }
        }

        /// <summary>Rethrows the owner-thread callback error after the frame unwinds.</summary>
        internal void ThrowIfFailed() => _failure?.Throw();
    }
}
