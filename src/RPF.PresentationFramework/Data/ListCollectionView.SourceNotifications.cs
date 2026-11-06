// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Orders source notifications and constructor capability updates.</summary>
public partial class ListCollectionView
{
    /// <summary>Whether the current source notification already published constructor capability.</summary>
    private bool _sourceCapabilityNotified;

    /// <summary>Processes an accepted source notification after its capability callback.</summary>
    /// <param name="args">The source notification.</param>
    private void ProcessSourceChange(NotifyCollectionChangedEventArgs args)
    {
        var retiredReset = args.Action == NotifyCollectionChangedAction.Reset ? _pendingSourceAppearance : null;
        var retainResetAppearance = Groups is not null && !_pendingSourceAppearanceRemoved;
        var pendingMutation = CapturePendingSourceMutation(args);
        var cancellation = _liveGroupCancellation;
        var isGroupedCancellation = IsExpectedGroupedCancellation(cancellation, args);
        var synchronizedCancellation = _synchronizedNewCancellation;
        var isSynchronizedCancellation = IsExpectedSynchronousSourceChange(args);
        if (!TryPrepareSourceChange(args))
        {
            return;
        }

        var version = _projection.Version;
        if (!SyncLiveObserversAfterSourceChange(version))
        {
            return;
        }

        if (TryCompleteGroupedCancellation(cancellation, isGroupedCancellation, version))
        {
            return;
        }

        if (isSynchronizedCancellation && ReferenceEquals(synchronizedCancellation, _synchronizedNewCancellation))
        {
            CompleteSynchronizedNewCancellation(synchronizedCancellation, version);
            return;
        }

        if (_awaitingNewItem && args.Action == NotifyCollectionChangedAction.Add)
        {
            _newItemIdentity = ResolveAddedIdentity(args);
            _awaitingNewItem = false;
        }

        CompleteAcceptedPendingSourceChange(args, version, pendingMutation, retiredReset, retainResetAppearance);
    }

    /// <summary>Publishes constructor capability before a synchronized shadow changes.</summary>
    /// <param name="action">The source change.</param>
    /// <returns>Whether the source state still belongs to this notification.</returns>
    private bool NotifySynchronizedConstructorChange(NotifyCollectionChangedAction action)
    {
        if (!AllowsCrossThreadChanges || _isItemConstructorValid ||
            action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace or NotifyCollectionChangedAction.Reset))
        {
            return true;
        }

        var authority = CaptureSourceChangeAuthority();
        _sourceCapabilityNotified = true;
        OnPropertyChanged(new(nameof(CanAddNew)));
        return IsSourceChangeAuthorityCurrent(authority);
    }
}
