// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Data;

#nullable disable annotations
/// <summary>Maintains the synchronized owner-thread source shadow for list projections.</summary>
public partial class ListCollectionView
{
    /// <summary>Bounds source changes recursively requested by filter, comparison or grouping callbacks.</summary>
    private const int MaximumSourceProjectionPasses = 32;

    /// <summary>Stores the owner-thread list updated from queued source notifications.</summary>
    private ArrayList _shadowCollection;

    /// <summary>Updates the shadow list before projection callbacks can observe the corresponding source change.</summary>
    /// <param name="args">The positioned source change.</param>
    internal void AdjustShadowCopy(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Add)
        {
            _shadowCollection.InsertRange(args.NewStartingIndex, args.NewItems!);
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Remove)
        {
            _shadowCollection.RemoveRange(args.OldStartingIndex, args.OldItems!.Count);
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Replace)
        {
            _shadowCollection.RemoveRange(args.OldStartingIndex, args.OldItems!.Count);
            _shadowCollection.InsertRange(args.NewStartingIndex, args.NewItems!);
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Move)
        {
            var moved = new ArrayList(_shadowCollection.GetRange(args.OldStartingIndex, args.OldItems!.Count));
            _shadowCollection.RemoveRange(args.OldStartingIndex, args.OldItems!.Count);
            _shadowCollection.InsertRange(args.NewStartingIndex, moved);
            return;
        }

        throw new NotSupportedException("The source change cannot be applied to the shadow collection.");
    }

    /// <inheritdoc/>
    protected override void OnAllowsCrossThreadChangesChanged()
    {
        if (!TryReadSourceSnapshot(out var source))
        {
            if (!AllowsCrossThreadChanges)
            {
                _shadowCollection = null;
            }

            return;
        }

        _projection.Reset(source);
        ReconcileAddTransactionAfterSourceChange(new(NotifyCollectionChangedAction.Reset));
        RebuildProjection(null);
    }

    /// <summary>Applies positioned changes to the shadow and stable occurrence snapshot in that order.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the source change was applied without a fresh live snapshot.</returns>
    private bool TryApplySourceChange(NotifyCollectionChangedEventArgs args)
    {
        if (!CollectionViewProjection.CanApply(args, _projection.SourceEntries.Count))
        {
            return false;
        }

        if (AllowsCrossThreadChanges)
        {
            if (_shadowCollection is null || !CollectionViewProjection.CanApply(args, _shadowCollection.Count))
            {
                return false;
            }

            AdjustShadowCopy(args);
        }

        return _projection.TryApply(args);
    }

    /// <summary>Installs an authoritative snapshot while the caller owns registered source access.</summary>
    /// <param name="source">The complete source snapshot.</param>
    private void ReplaceSourceSnapshot(List<object> source)
    {
        ClearPendingChanges();
        _shadowCollection = AllowsCrossThreadChanges ? new(source) : null;
        _projection.Reset(source);
    }

    /// <summary>Rejects an outer proposal after callbacks detached the view or installed newer source occurrences.</summary>
    /// <param name="version">The source version used by the proposal.</param>
    /// <returns>Whether the proposal can still be published.</returns>
    private bool IsSourceVersionCurrent(long version) => !IsSourceDetached && version == _projection.Version;
}
#nullable restore annotations
