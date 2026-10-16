// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Changes owned queue priorities without stale entries or callbacks under its queue scope.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Changes only an operation that still belongs to an owned pending queue.</summary>
    /// <param name="operation">The queued operation.</param>
    /// <param name="priority">The already-validated priority.</param>
    internal void SetOperationPriority(DispatcherOperation operation, DispatcherPriority priority)
    {
#if NET9_0_OR_GREATER
        lock (_gate)
        {
            if (!CanChangePriority(operation, priority))
            {
                return;
            }

            if (_queue.Remove(operation, out _, out var ready, ReferenceEqualityComparer.Instance))
            {
                RequeueReadyPriority(operation, priority, ready);
            }
            else if (_delayed.Remove(operation, out _, out var delayed, ReferenceEqualityComparer.Instance))
            {
                RequeueDelayedPriority(operation, priority, delayed);
            }
        }
#else
        SetPriorityWithPool(operation, priority);
#endif
    }

    /// <summary>Tests the portable no-op policy while queue ownership is held.</summary>
    /// <param name="operation">The operation to change.</param>
    /// <param name="priority">The requested priority.</param>
    /// <returns>Whether queue membership should be searched.</returns>
    private bool CanChangePriority(DispatcherOperation operation, DispatcherPriority priority) =>
        !_shutdownStarted && operation.Status == DispatcherOperationStatus.Pending && operation.Priority != priority;

    /// <summary>Rekeys a removed ready entry or restores its original tuple after cancellation wins.</summary>
    /// <param name="operation">The exact removed identity.</param>
    /// <param name="priority">The requested priority.</param>
    /// <param name="original">The original queue key.</param>
    private void RequeueReadyPriority(DispatcherOperation operation, DispatcherPriority priority, (int Priority, long Sequence) original)
    {
        if (!operation.TryBeginPriorityChange())
        {
            _queue.Enqueue(operation, original);
            return;
        }

        try
        {
            // Exact removal left a spare slot. This built-in tuple comparer cannot call application code.
            _queue.Enqueue(operation, (-(int)priority, original.Sequence));
            operation.SetPriorityCore(priority);
        }
        finally
        {
            operation.EndPriorityChange();
        }
    }

    /// <summary>Preserves a removed delayed deadline and restores its tuple if cancellation won.</summary>
    /// <param name="operation">The exact removed identity.</param>
    /// <param name="priority">The requested priority.</param>
    /// <param name="original">The original due key.</param>
    private void RequeueDelayedPriority(DispatcherOperation operation, DispatcherPriority priority, (long Due, long Sequence) original)
    {
        if (!operation.TryBeginPriorityChange())
        {
            _delayed.Enqueue(operation, original);
            return;
        }

        try
        {
            // The reserved region never rents, reads a clock, acquires an event gate or invokes a callback.
            _delayed.Enqueue(operation, original);
            operation.SetPriorityCore(priority);
        }
        finally
        {
            operation.EndPriorityChange();
        }
    }

#if !NET9_0_OR_GREATER
    /// <summary>Rents and returns outside this helper's newly acquired queue scopes.</summary>
    /// <param name="operation">The operation to change.</param>
    /// <param name="priority">The requested priority.</param>
    private void SetPriorityWithPool(DispatcherOperation operation, DispatcherPriority priority)
    {
        while (true)
        {
            int required;
            lock (_gate)
            {
                required = Math.Max(_queue.Count, _delayed.Count);
                if (!CanChangePriority(operation, priority) || required == 0)
                {
                    return;
                }
            }

            // An older custom TimeProvider callout can still own an enclosing queue scope.
            // This helper never rents or returns with its own queue scope or a partial heap.
            var buffer = System.Buffers.ArrayPool<(DispatcherOperation Element, long First, long Sequence)>.Shared.Rent(required);
            try
            {
                lock (_gate)
                {
                    if (!CanChangePriority(operation, priority))
                    {
                        return;
                    }

                    if (Math.Max(_queue.Count, _delayed.Count) > buffer.Length)
                    {
                        continue;
                    }

                    SetPriorityWithBuffer(operation, priority, buffer);
                    return;
                }
            }
            finally
            {
                // Diagnostic listeners may reenter here; all heap/priority writes are already complete.
                System.Buffers.ArrayPool<(DispatcherOperation Element, long First, long Sequence)>.Shared.Return(buffer, clearArray: true);
            }
        }
    }

    /// <summary>Restores nonmatching entries before reinserting and publishing the sole target.</summary>
    /// <param name="operation">The exact operation identity.</param>
    /// <param name="priority">The accepted priority.</param>
    /// <param name="buffer">The rental covering both queue counts.</param>
    private void SetPriorityWithBuffer(
        DispatcherOperation operation,
        DispatcherPriority priority,
        (DispatcherOperation Element, long First, long Sequence)[] buffer)
    {
        if (RemoveReadyIdentity(operation, buffer, out var ready))
        {
            RequeueReadyPriority(operation, priority, ready);
        }
        else if (RemoveDelayedIdentity(operation, buffer, out var delayed))
        {
            RequeueDelayedPriority(operation, priority, delayed);
        }
    }

    /// <summary>Removes one ready identity and restores every earlier tuple, without user equality.</summary>
    /// <param name="target">The identity to remove.</param>
    /// <param name="buffer">The adequate temporary entry storage.</param>
    /// <param name="priority">The exact original queue key.</param>
    /// <returns>Whether this queue contained the target.</returns>
    private bool RemoveReadyIdentity(
        DispatcherOperation target,
        (DispatcherOperation Element, long First, long Sequence)[] buffer,
        out (int Priority, long Sequence) priority)
    {
        var count = 0;
        try
        {
            while (_queue.TryDequeue(out var operation, out var key))
            {
                if (ReferenceEquals(operation, target))
                {
                    priority = key;
                    return true;
                }

                buffer[count] = (operation, key.Priority, key.Sequence);
                count++;
            }

            priority = default;
            return false;
        }
        finally
        {
            for (var index = 0; index < count; index++)
            {
                var entry = buffer[index];
                _queue.Enqueue(entry.Element, ((int)entry.First, entry.Sequence));
            }
        }
    }

    /// <summary>Removes one delayed identity while retaining every original deadline and sequence.</summary>
    /// <param name="target">The identity to remove.</param>
    /// <param name="buffer">The adequate temporary entry storage.</param>
    /// <param name="priority">The exact original due key.</param>
    /// <returns>Whether this queue contained the target.</returns>
    private bool RemoveDelayedIdentity(
        DispatcherOperation target,
        (DispatcherOperation Element, long First, long Sequence)[] buffer,
        out (long Due, long Sequence) priority)
    {
        var count = 0;
        try
        {
            while (_delayed.TryDequeue(out var operation, out var key))
            {
                if (ReferenceEquals(operation, target))
                {
                    priority = key;
                    return true;
                }

                buffer[count] = (operation, key.Due, key.Sequence);
                count++;
            }

            priority = default;
            return false;
        }
        finally
        {
            for (var index = 0; index < count; index++)
            {
                var entry = buffer[index];
                _delayed.Enqueue(entry.Element, (entry.First, entry.Sequence));
            }
        }
    }
#endif
}
