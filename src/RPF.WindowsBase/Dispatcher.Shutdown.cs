// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Reclaims queued operations without invoking user code under dispatcher locks.</summary>
public sealed partial class Dispatcher
{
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
