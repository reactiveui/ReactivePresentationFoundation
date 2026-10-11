// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Applies grouped item transactions without refreshing unrelated live changes.</summary>
public partial class ListCollectionView
{
    /// <summary>Commits an edited grouped item by removing and re-adding its appearances.</summary>
    /// <param name="item">The edited source item.</param>
    private void CommitGroupedEdit(object item)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var included = PassesFilter(item);
        if (version != _projection.Version || liveVersion != _liveVersion)
        {
            RefreshOrDefer();
            return;
        }

        var backbone = new List<CollectionViewProjection.Entry>(_grouping.Backbone);
        foreach (var entry in new List<CollectionViewProjection.Entry>(_projection.SourceEntries))
        {
            if (!ReferenceEquals(entry.Item, item))
            {
                continue;
            }

            var withoutEntry = new List<CollectionViewProjection.Entry>(backbone);
            if (!CommitGroupedEditOccurrence(entry, withoutEntry, included, version, liveVersion))
            {
                RefreshOrDefer();
                return;
            }

            backbone = withoutEntry;
        }
    }

    /// <summary>Replaces the group appearances of one edited occurrence.</summary>
    /// <param name="entry">The edited source occurrence.</param>
    /// <param name="backbone">The copied accepted order to update.</param>
    /// <param name="included">Whether the edited item passes the current filter.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <returns>Whether the transaction remained current.</returns>
    private bool CommitGroupedEditOccurrence(
        CollectionViewProjection.Entry entry,
        List<CollectionViewProjection.Entry> backbone,
        bool included,
        long version,
        long liveVersion)
    {
        var previouslyIncluded = backbone.Remove(entry);
        if (included && !previouslyIncluded && IsLiveGrouping == true)
        {
            throw new ArgumentOutOfRangeException("index", -1, "Index was out of range. Must be non-negative and less than the size of the collection.");
        }

        if (previouslyIncluded && !ApplyLiveGroupOccurrence(entry, backbone, false, version, liveVersion))
        {
            return false;
        }

        // Without a sort comparer the native grouped edit searches its retained
        // filtered list, where an initially excluded occurrence is still absent.
        // Preserve that placement order even though the committed view accepts it.
        var ordering = !previouslyIncluded && Comparer is null ? new List<CollectionViewProjection.Entry>(backbone) : null;
        return !included || InsertCommittedGroupedOccurrence(entry, backbone, version, liveVersion, ordering);
    }

    /// <summary>Moves a pending special item into its committed group appearances.</summary>
    /// <param name="item">The committed item.</param>
    /// <param name="identity">The pending source occurrence.</param>
    /// <param name="oldPosition">The current position before the transaction ended.</param>
    /// <param name="wasCurrent">Whether the pending item was current.</param>
    private void CommitGroupedNew(object item, long identity, int oldPosition, bool wasCurrent)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var index = FindLiveOccurrence(identity);
        var sourceIndex = FindSourceOccurrence(identity);
        if (index < 0 || sourceIndex == int.MaxValue)
        {
            RefreshOrDefer();
            return;
        }

        var entry = _projection.SourceEntries[sourceIndex];

        if (!RemoveGroupedSpecial(item, index, version, liveVersion))
        {
            RefreshOrDefer();
            return;
        }

        OnPropertyChanged(new(nameof(CanAddNew)));
        var included = PassesFilter(item);
        if (version != _projection.Version || liveVersion != _liveVersion)
        {
            RefreshOrDefer();
            return;
        }

        if (!included)
        {
            return;
        }

        var backbone = new List<CollectionViewProjection.Entry>(_grouping.Backbone);
        if (!InsertCommittedGroupedOccurrence(entry, backbone, version, liveVersion))
        {
            RefreshOrDefer();
            return;
        }

        if (!wasCurrent)
        {
            return;
        }

        RestoreCurrentAfterGroupedNew(oldPosition);
    }

    /// <summary>Inserts a committed occurrence into its sorted group appearances.</summary>
    /// <param name="entry">The source occurrence being committed.</param>
    /// <param name="backbone">The accepted occurrence order to update.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <param name="ordering">The optional preexisting filtered order used for group insertion.</param>
    /// <returns>Whether the insertion remained current.</returns>
    private bool InsertCommittedGroupedOccurrence(
        CollectionViewProjection.Entry entry,
        List<CollectionViewProjection.Entry> backbone,
        long version,
        long liveVersion,
        IReadOnlyList<CollectionViewProjection.Entry>? ordering = null)
    {
        var insertionIndex = FindLiveInsertionIndex(backbone, entry);
        if (version != _projection.Version || liveVersion != _liveVersion)
        {
            return false;
        }

        backbone.Insert(insertionIndex, entry);
        return ApplyLiveGroupOccurrence(entry, backbone, true, version, liveVersion, ordering);
    }
}
