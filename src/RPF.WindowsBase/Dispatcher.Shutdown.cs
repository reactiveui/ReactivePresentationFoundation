// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Reclaims queued operations without invoking user code under dispatcher locks.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Prevents reentrant shutdown before the started event returns.</summary>
    private bool _startingShutdown;

    /// <summary>Prevents a nested frame in a finished handler from repeating finalization.</summary>
    private bool _finishingShutdown;

    /// <summary>Counts owner-thread operations that must finish before shutdown cleanup.</summary>
    private int _shutdownCompletionDeferrals;

    /// <summary>Retains the initiating context until the outermost frame exits.</summary>
    private ExecutionContext? _shutdownExecutionContext;

    /// <summary>Retains the first lifecycle failure across deferred frame shutdown.</summary>
    private Exception? _shutdownError;

    /// <summary>Gets whether an outer owner-thread operation already retains shutdown completion.</summary>
    internal bool IsShutdownCompletionDeferred
    {
        get
        {
            VerifyAccess();
            return _shutdownCompletionDeferrals != 0;
        }
    }

    /// <summary>Defers final shutdown while an admitted synchronous operation drains its cleanup.</summary>
    internal void DeferShutdownCompletion()
    {
        VerifyAccess();
        if (HasShutdownFinished)
        {
            throw new InvalidOperationException(ShutdownMessage);
        }

        checked
        {
            ++_shutdownCompletionDeferrals;
        }
    }

    /// <summary>Releases a shutdown deferral and completes an already-started shutdown when possible.</summary>
    internal void ReleaseShutdownCompletion()
    {
        VerifyAccess();
        --_shutdownCompletionDeferrals;
        if (_shutdownCompletionDeferrals != 0 || _frameDepth != 0 || !HasShutdownStarted)
        {
            return;
        }

        CompleteShutdown();
    }

    /// <summary>Attempts every captured cancellation outside the queue gate.</summary>
    /// <param name="operations">The captured operations.</param>
    /// <param name="firstError">The earliest shutdown failure.</param>
    /// <returns>The earliest failure after attempting every operation.</returns>
    private static Exception? AbortShutdownOperations(DispatcherOperation[] operations, Exception? firstError)
    {
        foreach (var operation in operations)
        {
            try
            {
                _ = operation.Abort();
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }

        return firstError;
    }

    /// <summary>Stops every captured timer outside the queue gate.</summary>
    /// <param name="timers">The captured timers.</param>
    /// <param name="firstError">The earliest shutdown failure.</param>
    /// <returns>The earliest failure after attempting every timer.</returns>
    private static Exception? StopShutdownTimers(DispatcherTimer[] timers, Exception? firstError)
    {
        foreach (var timer in timers)
        {
            try
            {
                timer.Shutdown();
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }

        return firstError;
    }

    /// <summary>Finishes shutdown in the initiating context after all nested frames unwind.</summary>
    private void CompleteShutdown()
    {
        if (_finishingShutdown)
        {
            return;
        }

        _finishingShutdown = true;
        var context = _shutdownExecutionContext;
        _shutdownExecutionContext = null;
        if (context is null)
        {
            CompleteShutdownCore();
        }
        else
        {
            ExecutionContext.Run(context, static state => ((Dispatcher)state!).CompleteShutdownCore(), this);
        }
    }

    /// <summary>Closes admission atomically before reclaiming callbacks outside the queue gate.</summary>
    private void CompleteShutdownCore()
    {
        var finishedError = RaiseShutdownHandlers(ShutdownFinished);
        var resourceError = RaiseShutdownHandlers(ShutdownResources);
        var firstError = _shutdownError ?? finishedError ?? resourceError;
        _shutdownError = null;
        DispatcherOperation[] operations;
        DispatcherTimer[] timers;
        lock (_gate)
        {
            // The same gate protects admission. No callback can enqueue after this drain.
            _shutdownFinished = true;
            operations = DrainShutdownOperations();
            timers = _timerSnapshot ?? _timers.ToArray();
            _timers.Clear();
            _timerSnapshot = null;
        }

        firstError = AbortShutdownOperations(operations, firstError);
        firstError = StopShutdownTimers(timers, firstError);
        ShutdownStarted = null;
        ShutdownFinished = null;
        ShutdownResources = null;
        if (firstError is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstError).Throw();
    }

    /// <summary>Captures queued callbacks while the queue gate is held, without invoking user code.</summary>
    /// <returns>The ordinary and delayed operations removed from their queues.</returns>
    private DispatcherOperation[] DrainShutdownOperations()
    {
        if (_queue.Count == 0 && _delayed.Count == 0)
        {
            return [];
        }

        var operations = new DispatcherOperation[_queue.Count + _delayed.Count];
        var index = 0;
        while (_queue.TryDequeue(out var operation, out _))
        {
            operations[index] = operation;
            index++;
        }

        while (_delayed.TryDequeue(out var operation, out _))
        {
            operations[index] = operation;
            index++;
        }

        return operations;
    }
}
