// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Publishes queue and execution observations outside dispatcher locks.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Stores the optional stable hooks without retaining operation history.</summary>
    private DispatcherHooks? _hooks;

    /// <summary>Records the last dequeue observation of quiescence under the queue gate.</summary>
    private bool _inactive;

    /// <summary>Gets the collection of hooks that provide additional dispatcher event information.</summary>
#nullable disable annotations
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public DispatcherHooks Hooks
#nullable restore annotations
        => LazyInitializer.EnsureInitialized(ref _hooks, static () => new());

    /// <summary>Gets existing hooks without allocating a collection for an unobserved dispatcher.</summary>
    internal DispatcherHooks? ExistingHooks => Volatile.Read(ref _hooks);

    /// <summary>Publishes one accepted operation after all queue mutations have finished.</summary>
    /// <param name="operation">The unpublished operation.</param>
    /// <param name="dueTimestamp">An optional absolute delayed deadline.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <returns>Whether the dispatcher accepted this operation.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Reliability",
        "CA2016",
        Justification = "Shutdown rejection uses public Abort; cancellation already owns its separate registration.")]
    internal bool PostOperation(DispatcherOperation operation, long? dueTimestamp = null, CancellationToken cancellationToken = default)
    {
        var now = dueTimestamp.HasValue ? Timestamp : 0;
        operation.RegisterCancellation(cancellationToken);
        bool accepted;
        var abortedBeforePublication = false;
        lock (_gate)
        {
            accepted = !_shutdownFinished;
            if (accepted)
            {
                var sequence = _sequence++;
                if (dueTimestamp > now)
                {
                    _delayed.Enqueue(operation, (dueTimestamp.Value, sequence));
                }
                else
                {
                    _queue.Enqueue(operation, (-(int)operation.Priority, sequence));
                }

                abortedBeforePublication = operation.PublishHookState();
            }
        }

        if (accepted)
        {
            // An inactive operation cannot run until it is promoted, and the promotion wakes the loop.
            if (operation.Priority != DispatcherPriority.Inactive)
            {
                WakePresentationLoop();
            }

            try
            {
                operation.PublishHooks(abortedBeforePublication);
            }
            catch
            {
                // The operation remains queued, but the posting caller receives no handle.
                _ = operation.CompletionTask.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
                throw;
            }
        }
        else
        {
            _ = operation.Abort();
        }

        return accepted;
    }
}
