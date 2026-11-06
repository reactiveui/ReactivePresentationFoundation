// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Platform;

/// <summary>Services managed work while a native validation alert owns its event loop.</summary>
/// <param name="isCurrent">Whether the target alert owns the current native modal loop.</param>
/// <param name="pump">Runs a bounded amount of managed work.</param>
/// <param name="abort">Aborts the current native modal loop.</param>
/// <param name="ownerClosed">Signals that the managed owner has closed.</param>
/// <param name="isStopping">Signals that the dispatcher is shutting down.</param>
internal sealed class FolderDialogModalPump(Func<bool> isCurrent, Action pump, Action abort, CancellationToken ownerClosed, Func<bool>? isStopping = null)
{
    /// <summary>The first failure deferred until the native loop exits.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Prevents timer reentry while managed work runs a nested loop.</summary>
    private bool _running;

    /// <summary>Prevents further work after aborting the alert.</summary>
    private bool _aborted;

    /// <summary>Runs one timer tick without allowing exceptions to cross the native callback.</summary>
    internal void Tick()
    {
        if (_running || _aborted)
        {
            return;
        }

        _running = true;
        try
        {
            if (!isCurrent())
            {
                return;
            }

            if (!ShouldAbort())
            {
                pump();
            }

            if (ShouldAbort() && isCurrent())
            {
                abort();
                _aborted = true;
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
            TryAbortAfterFailure();
        }
        finally
        {
            _running = false;
        }
    }

    /// <summary>Rethrows a callback failure after the native modal loop has exited.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();

    /// <summary>Checks whether the target loop must end.</summary>
    /// <returns>Whether a failure, owner closure, or dispatcher shutdown requires aborting.</returns>
    private bool ShouldAbort() => _failure is not null || ownerClosed.IsCancellationRequested || isStopping?.Invoke() == true;

    /// <summary>Attempts to leave the target modal loop without throwing across the native callback.</summary>
    private void TryAbortAfterFailure()
    {
        try
        {
            if (isCurrent())
            {
                abort();
                _aborted = true;
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }
}
