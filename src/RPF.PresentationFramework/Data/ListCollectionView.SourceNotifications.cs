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

    /// <summary>Checks for matching single-item source and projection replacements.</summary>
    /// <param name="sourceChange">The source notification.</param>
    /// <param name="projectionChange">The projection notification.</param>
    /// <returns>Whether both notifications replace a single item.</returns>
    private static bool IsSingleReplacement(NotifyCollectionChangedEventArgs sourceChange, NotifyCollectionChangedEventArgs? projectionChange) =>
        sourceChange.Action == NotifyCollectionChangedAction.Replace && projectionChange?.Action == NotifyCollectionChangedAction.Replace
        && sourceChange.OldItems?.Count == 1 && sourceChange.NewItems?.Count == 1;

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
    /// <returns>Whether the view remains attached after the callback.</returns>
    private bool NotifySynchronizedConstructorChange(NotifyCollectionChangedAction action)
    {
        if (!AllowsCrossThreadChanges || _isItemConstructorValid ||
            action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace or NotifyCollectionChangedAction.Reset))
        {
            return true;
        }

        _sourceCapabilityNotified = true;
        OnPropertyChanged(new(nameof(CanAddNew)));
        return !IsSourceDetached;
    }

    /// <summary>Retains the source event's replacement payload after a reentrant shadow refresh.</summary>
    /// <param name="sourceChange">The accepted source notification.</param>
    /// <param name="projectionChange">The occurrence projection change.</param>
    /// <returns>The notification with its original source payload when its view position is unchanged.</returns>
    private NotifyCollectionChangedEventArgs? PreserveUnshapedReplacementPayload(NotifyCollectionChangedEventArgs sourceChange, NotifyCollectionChangedEventArgs? projectionChange) =>
        HasUnshapedSynchronizedSource() && IsSingleReplacement(sourceChange, projectionChange)
            ? new(NotifyCollectionChangedAction.Replace, sourceChange.NewItems![0], sourceChange.OldItems![0], projectionChange!.NewStartingIndex)
            : projectionChange;

    /// <summary>Checks whether projection positions directly represent the synchronized shadow.</summary>
    /// <returns>Whether the view is unshaped and has no pending decorations.</returns>
    private bool HasUnshapedSynchronizedSource() => AllowsCrossThreadChanges && Groups is null && Filter is null && Comparer is null
        && !IsAddingNew && NewItemPlaceholderPosition == NewItemPlaceholderPosition.None;
}
