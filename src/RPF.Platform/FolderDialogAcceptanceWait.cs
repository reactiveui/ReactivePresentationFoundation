// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.Platform;

/// <summary>Waits for detached validation while discarding stale results and failures.</summary>
internal static class FolderDialogAcceptanceWait
{
    /// <summary>Waits until validation completes, becomes stale, or the owner stops.</summary>
    /// <param name="probe">The detached validation operation.</param>
    /// <param name="isCurrent">Checks owner-thread state against the captured input.</param>
    /// <param name="pump">Pumps the owner and native events.</param>
    /// <param name="ownerClosed">The committed owner closure token.</param>
    /// <param name="stale">Whether input changed before delivery.</param>
    /// <param name="valid">Whether validation succeeded.</param>
    /// <param name="names">The resolved paths.</param>
    /// <returns>Whether the wait completed before closure or shutdown.</returns>
    internal static bool Run(
        FolderDialogAcceptanceProbe probe,
        Func<bool> isCurrent,
        Action pump,
        CancellationToken ownerClosed,
        out bool stale,
        out bool valid,
        out string[] names)
    {
        var state = new WaitState(probe, isCurrent);
        var completed = FolderDialogStartupWait.Run(state.Ready, pump, ownerClosed);
        stale = false;
        valid = false;
        names = [];
        if (!completed)
        {
            return false;
        }

        var current = !state.Stale && isCurrent();
        if (ownerClosed.IsCancellationRequested || Dispatcher.CurrentDispatcher.HasShutdownStarted)
        {
            return false;
        }

        stale = !current;
        if (stale)
        {
            return true;
        }

        state.ThrowIfFailed();
        valid = state.Valid;
        names = state.Names;
        return true;
    }

    /// <summary>Captures worker outcomes until their owner confirms the snapshot is current.</summary>
    /// <param name="probe">The worker operation.</param>
    /// <param name="isCurrent">The owner-thread state check.</param>
    private sealed class WaitState(FolderDialogAcceptanceProbe probe, Func<bool> isCurrent)
    {
        /// <summary>The deferred worker failure.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Gets whether the input was invalidated.</summary>
        internal bool Stale { get; private set; }

        /// <summary>Gets whether the result was valid.</summary>
        internal bool Valid { get; private set; }

        /// <summary>Gets the resolved paths.</summary>
        internal string[] Names { get; private set; } = [];

        /// <summary>Checks for invalidation before consuming a worker result.</summary>
        /// <returns>Whether the wait should finish.</returns>
        internal bool Ready()
        {
            if (!isCurrent())
            {
                Stale = true;
                return true;
            }

            try
            {
                var completed = probe.TryTake(out var valid, out var names);
                Valid = valid;
                Names = names;
                return completed;
            }
            catch (Exception exception)
            {
                _failure = ExceptionDispatchInfo.Capture(exception);
                return true;
            }
        }

        /// <summary>Rethrows a current worker failure on the owner thread.</summary>
        internal void ThrowIfFailed() => _failure?.Throw();
    }
}
