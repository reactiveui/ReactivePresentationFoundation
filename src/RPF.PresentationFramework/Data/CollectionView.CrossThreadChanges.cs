// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows.Threading;

namespace System.Windows.Data;

#nullable disable annotations
/// <summary>Coordinates registered source changes with owner-thread collection-view publication.</summary>
public partial class CollectionView
{
    /// <summary>Matches the WPF binding engine's cross-thread processing time slice.</summary>
    private const long CrossThreadThreshold = 50_000;

    /// <summary>Uses the owner registry even when a source notification arrives on another thread.</summary>
    private readonly CollectionSynchronizationRegistry _synchronizationRegistry;

    /// <summary>Protects queue ownership only; source access and callbacks never run while held.</summary>
    private readonly object _changeLogLock = new();

    /// <summary>Stores changes arriving after the active replay batch was taken.</summary>
    private List<NotifyCollectionChangedEventArgs> _pendingChanges = [];

    /// <summary>Invalidates both queued and active work after a snapshot or reset.</summary>
    private long _changeGeneration;

    /// <summary>Rejects source snapshots superseded while an application synchronization callback is still running.</summary>
    private long _sourceSnapshotGeneration;

    /// <summary>Counts direct processing and nested owner-thread drains.</summary>
    private int _changeProcessingDepth;

    /// <summary>Reserves one dispatcher post, including while BeginInvoke has not yet returned.</summary>
    private ChangeTicket _changeTicket;

    /// <summary>Stores the policy initialized at construction and updated only for cached views.</summary>
    private volatile bool _allowsCrossThreadChanges;

    /// <summary>Gets whether source callbacks have detached this view.</summary>
    internal bool IsSourceDetached => _detached;

    /// <summary>Gets whether source notifications may arrive from outside the owning dispatcher.</summary>
    protected bool AllowsCrossThreadChanges => _allowsCrossThreadChanges;

    /// <summary>Updates a view already associated with this owner's view cache.</summary>
    /// <param name="value">The current registration's synchronization state.</param>
    internal void SetAllowsCrossThreadChanges(bool value)
    {
        if (_detached || _allowsCrossThreadChanges == value)
        {
            return;
        }

        _allowsCrossThreadChanges = value;
        InvalidateSourceSnapshots();
        OnAllowsCrossThreadChangesChanged();
    }

    /// <summary>Runs live source access using the captured owner's current registration.</summary>
    /// <param name="accessMethod">The source access.</param>
    /// <param name="writeAccess">Whether the source may be modified.</param>
    internal void AccessSourceCollection(Action accessMethod, bool writeAccess)
    {
        if (AllowsCrossThreadChanges)
        {
            ArgumentNullException.ThrowIfNull(_sourceCollection, "c");
        }

        _synchronizationRegistry.AccessCollection(_sourceCollection, accessMethod, writeAccess);
    }

    /// <summary>Begins a snapshot request whose authority spans the entire synchronization callback.</summary>
    /// <returns>The request identity.</returns>
    internal long BeginSourceSnapshot()
    {
        lock (_changeLogLock)
        {
            return ++_sourceSnapshotGeneration;
        }
    }

    /// <summary>Checks that nested callbacks have not installed a newer source snapshot or detached the view.</summary>
    /// <param name="generation">The request identity.</param>
    /// <returns>Whether the snapshot still has installation authority.</returns>
    internal bool IsSourceSnapshotCurrent(long generation)
    {
        lock (_changeLogLock)
        {
            return !_detached && generation == _sourceSnapshotGeneration;
        }
    }

    /// <summary>Allows a derived view to initialize or retire its cross-thread source state.</summary>
    protected virtual void OnAllowsCrossThreadChangesChanged()
    {
    }

    /// <summary>Accepts a source notification and either processes it or posts it to the owner.</summary>
    /// <param name="sender">The source collection.</param>
    /// <param name="args">The source notification.</param>
    protected void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        if (_detached || !_shouldProcessCollectionChanged)
        {
            return;
        }

        if (!AllowsCrossThreadChanges)
        {
            if (!CheckAccess())
            {
                throw new NotSupportedException("This type of CollectionView does not support changes to its SourceCollection from a thread different from the Dispatcher thread.");
            }

            ProcessCollectionChanged(args);
            return;
        }

        if (CheckAccess() && IsExpectedSynchronousSourceChange(args))
        {
            ProcessCollectionChanged(args);
            return;
        }

        PostChange(args);
    }

    /// <summary>Discards notifications superseded by a source snapshot, including active replay tails.</summary>
    protected void ClearPendingChanges()
    {
        ChangeTicket ticket;
        lock (_changeLogLock)
        {
            _changeGeneration++;
            _pendingChanges.Clear();
            ticket = _changeTicket;
            _changeTicket = null;
        }

        _ = ticket?.Operation?.Abort();
    }

    /// <summary>Drains all pending notifications before an owner-thread source write.</summary>
    protected void ProcessPendingChanges()
    {
        ChangeTicket ticket;
        lock (_changeLogLock)
        {
            _changeProcessingDepth++;
            ticket = _changeTicket;
            _changeTicket = null;
        }

        _ = ticket?.Operation?.Abort();
        ChangeBatch batch = null;
        try
        {
            while ((batch = TakeChangeBatch()) is not null)
            {
                ProcessChangeBatch(batch, true);
                ReturnChangeBatch(batch);
            }
        }
        finally
        {
            FinishChangeProcessing(batch);
        }
    }

    /// <summary>Captures authority for a source notification across application callbacks.</summary>
    /// <returns>The queue generation, snapshot generation and synchronization policy.</returns>
    private protected (long Changes, long Snapshots, bool Synchronized) CaptureSourceChangeAuthority()
    {
        lock (_changeLogLock)
        {
            return (_changeGeneration, _sourceSnapshotGeneration, _allowsCrossThreadChanges);
        }
    }

    /// <summary>Checks whether a callback superseded an in-flight source notification.</summary>
    /// <param name="authority">The authority captured before the callback.</param>
    /// <returns>Whether the notification may continue.</returns>
    private protected bool IsSourceChangeAuthorityCurrent((long Changes, long Snapshots, bool Synchronized) authority)
    {
        lock (_changeLogLock)
        {
            return !_detached && authority.Changes == _changeGeneration && authority.Snapshots == _sourceSnapshotGeneration
                && authority.Synchronized == _allowsCrossThreadChanges;
        }
    }

    /// <summary>Identifies an expected owner-thread notification from a scoped source transaction.</summary>
    /// <param name="args">The source notification.</param>
    /// <returns>Whether this exact notification must complete the active source transaction inline.</returns>
    private protected virtual bool IsExpectedSynchronousSourceChange(NotifyCollectionChangedEventArgs args) => false;

    /// <summary>Revokes snapshots captured before a synchronization-policy change.</summary>
    private void InvalidateSourceSnapshots()
    {
        lock (_changeLogLock)
        {
            _sourceSnapshotGeneration++;
        }
    }

    /// <summary>Orders a notification after older changes without calling application code under the queue lock.</summary>
    /// <param name="args">The source notification.</param>
    private void PostChange(NotifyCollectionChangedEventArgs args)
    {
        var processDirectly = false;
        lock (_changeLogLock)
        {
            if (_detached)
            {
                return;
            }

            if (args.Action == NotifyCollectionChangedAction.Reset)
            {
                _pendingChanges.Clear();
            }

            if (_pendingChanges.Count == 0 && CheckAccess())
            {
                _changeProcessingDepth++;
                processDirectly = true;
            }
            else
            {
                _pendingChanges.Add(args);
            }
        }

        if (processDirectly)
        {
            try
            {
                ProcessCollectionChanged(args);
            }
            finally
            {
                FinishChangeProcessing(null);
            }
        }
        else
        {
            EnsureChangeOperation();
        }
    }

    /// <summary>Reserves and posts one ContextIdle operation without holding the queue lock during dispatcher hooks.</summary>
    private void EnsureChangeOperation()
    {
        ChangeTicket ticket;
        lock (_changeLogLock)
        {
            if (_changeProcessingDepth != 0 || _pendingChanges.Count == 0 || _changeTicket is not null)
            {
                return;
            }

            ticket = new();
            _changeTicket = ticket;
        }

        try
        {
            var operation = Dispatcher.Schedule(() => ProcessInvoke(ticket), DispatcherPriority.ContextIdle, Dispatcher.Timestamp, observeFailure: true);
            var retainOperation = false;
            lock (_changeLogLock)
            {
                if (ReferenceEquals(_changeTicket, ticket))
                {
                    ticket.Operation = operation;
                    retainOperation = true;
                }
            }

            if (!retainOperation)
            {
                _ = operation.Abort();
            }
        }
        catch
        {
            lock (_changeLogLock)
            {
                if (ReferenceEquals(_changeTicket, ticket))
                {
                    _changeTicket = null;
                }
            }

            if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
            {
                throw;
            }
        }
    }

    /// <summary>Claims one posted batch and returns its unprocessed tail ahead of newer arrivals.</summary>
    /// <param name="ticket">The reservation belonging to this dispatcher operation.</param>
    private void ProcessInvoke(ChangeTicket ticket)
    {
        lock (_changeLogLock)
        {
            if (!ReferenceEquals(_changeTicket, ticket))
            {
                return;
            }

            _changeTicket = null;
            _changeProcessingDepth++;
        }

        var batch = TakeChangeBatch();
        try
        {
            if (batch is not null)
            {
                ProcessChangeBatch(batch, false);
            }
        }
        finally
        {
            FinishChangeProcessing(batch);
        }
    }

    /// <summary>Detaches pending work without exposing an enclosing replay batch to nested drains.</summary>
    /// <returns>The next active batch, or null.</returns>
    private ChangeBatch TakeChangeBatch()
    {
        lock (_changeLogLock)
        {
            if (_pendingChanges.Count == 0)
            {
                return null;
            }

            var batch = new ChangeBatch(_pendingChanges, _changeGeneration);
            _pendingChanges = [];
            return batch;
        }
    }

    /// <summary>Processes a batch outside the queue lock, checking authority before each callback.</summary>
    /// <param name="batch">The batch to consume.</param>
    /// <param name="processAll">Whether to ignore the dispatcher time slice.</param>
    private void ProcessChangeBatch(ChangeBatch batch, bool processAll)
    {
        var started = Stopwatch.GetTimestamp();
        while (TryTakeChange(batch, out var args))
        {
            ProcessCollectionChanged(args);
            if (!processAll && Stopwatch.GetElapsedTime(started).Ticks > CrossThreadThreshold)
            {
                return;
            }
        }
    }

    /// <summary>Claims one event before calling a derived view, so nested drains cannot replay it.</summary>
    /// <param name="batch">The active batch.</param>
    /// <param name="args">The claimed event, or null.</param>
    /// <returns>Whether an event was claimed.</returns>
    private bool TryTakeChange(ChangeBatch batch, out NotifyCollectionChangedEventArgs args)
    {
        lock (_changeLogLock)
        {
            if (batch.Generation != _changeGeneration || batch.Index >= batch.Changes.Count)
            {
                args = null;
                return false;
            }

            args = batch.Changes[batch.Index];
            batch.Index++;
            return true;
        }
    }

    /// <summary>Prepends surviving batch leftovers before notifications received during replay.</summary>
    /// <param name="batch">The completed or suspended batch.</param>
    private void ReturnChangeBatch(ChangeBatch batch)
    {
        lock (_changeLogLock)
        {
            if (batch is null)
            {
                return;
            }

            if (batch.Generation == _changeGeneration && batch.Index < batch.Changes.Count)
            {
                _pendingChanges.InsertRange(0, batch.Changes.GetRange(batch.Index, batch.Changes.Count - batch.Index));
            }
        }
    }

    /// <summary>Releases processing ownership and schedules surviving work even when a callback failed.</summary>
    /// <param name="batch">The batch whose tail may need to be returned.</param>
    private void FinishChangeProcessing(ChangeBatch batch)
    {
        ReturnChangeBatch(batch);
        lock (_changeLogLock)
        {
            _changeProcessingDepth--;
        }

        EnsureChangeOperation();
    }

    /// <summary>Stores a post reservation independently of when the dispatcher returns its operation.</summary>
    private sealed class ChangeTicket
    {
        /// <summary>Gets or sets the operation after a successful, still-current post.</summary>
        internal DispatcherOperation Operation { get; set; }
    }

    /// <summary>Stores a replay cursor owned by one drain and its snapshot authority.</summary>
    /// <param name="changes">The detached notification log.</param>
    /// <param name="generation">The authority captured when the batch was created.</param>
    private sealed class ChangeBatch(List<NotifyCollectionChangedEventArgs> changes, long generation)
    {
        /// <summary>Gets the detached notification log.</summary>
        internal List<NotifyCollectionChangedEventArgs> Changes { get; } = changes;

        /// <summary>Gets the generation superseded by resets and snapshots.</summary>
        internal long Generation { get; } = generation;

        /// <summary>Gets or sets the first notification not yet claimed.</summary>
        internal int Index { get; set; }
    }
}
#nullable restore annotations
