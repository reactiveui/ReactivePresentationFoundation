// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace System.Windows.Data;

/// <summary>Owns the native sort topology independently of grouped appearances and special items.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains the accepted occurrence blocks across incremental changes.</summary>
    private CollectionViewLiveSortTree<CollectionViewProjection.Entry>? _liveSortTree;

    /// <summary>Resolves a source occurrence to its current native rank handle.</summary>
    private Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> _liveSortHandles = [];

    /// <summary>Gets whether sorted shaping uses the native live occurrence list.</summary>
    private bool UsesLiveSortTree => _liveModes != LiveModes.None && Comparer is not null;

    /// <summary>Gets the leading special-item offset outside the native sort list.</summary>
    private int LiveSortOffset
    {
        get
        {
            if (Groups is not null || NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
            {
                return 0;
            }

            return 1 + (PendingSourceAppearanceEnabled ? 1 : 0);
        }
    }

    /// <summary>Copies native order without copying or reconstructing its blocks.</summary>
    /// <param name="tree">The accepted occurrence tree.</param>
    /// <returns>The current accepted order.</returns>
    private static List<CollectionViewProjection.Entry> SnapshotLiveSortTree(CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree)
    {
        var entries = new List<CollectionViewProjection.Entry>(tree.Count);
        for (var index = 0; index < tree.Count; index++)
        {
            entries.Add(tree[index].Value);
        }

        return entries;
    }

    /// <summary>Checks the source and shaping generations before installing proposed native state.</summary>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live property generation.</param>
    /// <param name="configurationVersion">The shaping configuration generation.</param>
    /// <returns>Whether the proposal retains authority.</returns>
    private bool IsProjectionProposalCurrent(long version, long liveVersion, long configurationVersion) =>
        IsSourceVersionCurrent(version) && liveVersion == _liveVersion && configurationVersion == _liveConfigurationVersion;

    /// <summary>Sorts accepted source occurrences with the selected local-list implementation.</summary>
    /// <param name="projected">The filtered source order.</param>
    /// <param name="preserveLiveSort">Whether existing native blocks remain attached.</param>
    /// <param name="editedItem">The item committed by the current edit transaction.</param>
    /// <returns>The accepted sort order.</returns>
    private List<CollectionViewProjection.Entry> CreateSortedProjection(List<CollectionViewProjection.Entry> projected, bool preserveLiveSort, object? editedItem)
    {
        if (UsesLiveSortTree)
        {
            return CreateLiveSortProjection(projected, preserveLiveSort, editedItem);
        }

        if (Comparer is null)
        {
            return projected;
        }

        projected.Sort((left, right) => Compare(left.Item, right.Item));
        return projected;
    }

    /// <summary>Searches the retained native list when the caller is inserting a new accepted occurrence.</summary>
    /// <param name="entries">The accepted insertion order.</param>
    /// <param name="entry">The new accepted occurrence.</param>
    /// <returns>The decorated native boundary, or null for a temporary grouping order.</returns>
    private int? FindLiveTreeInsertionIndex(List<CollectionViewProjection.Entry> entries, CollectionViewProjection.Entry entry)
    {
        if (_liveSortTree is not { } tree || _liveSortHandles.ContainsKey(entry.Identity))
        {
            return null;
        }

        var rank = 0;
        var offset = LiveSortOffset;
        foreach (var candidate in entries)
        {
            if (!IsLiveSortable(candidate))
            {
                continue;
            }

            if (rank >= tree.Count || tree[rank].Value.Identity != candidate.Identity)
            {
                return null;
            }

            rank++;
        }

        if (rank != tree.Count)
        {
            return null;
        }

        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var interruption = new OperationCanceledException();
        bool IsCurrent() => version == _projection.Version && liveVersion == _liveVersion && ReferenceEquals(tree, _liveSortTree);
        try
        {
            return offset + tree.FindInsertionIndex(entry, (left, right) =>
            {
                if (!IsCurrent())
                {
                    throw interruption;
                }

                var comparison = Compare(left.Item, right.Item);
                return IsCurrent() ? comparison : throw interruption;
            });
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, interruption))
        {
            // The caller checks its source/live generation before accepting this boundary.
            return 0;
        }
    }

    /// <summary>Builds or incrementally updates the native accepted occurrence order.</summary>
    /// <param name="accepted">Accepted source occurrences in source order.</param>
    /// <param name="preserve">Whether the current block history is retained.</param>
    /// <param name="editedItem">The committed edit whose occurrences must be repositioned.</param>
    /// <returns>The native accepted order.</returns>
    private List<CollectionViewProjection.Entry> CreateLiveSortProjection(
        List<CollectionViewProjection.Entry> accepted,
        bool preserve,
        object? editedItem)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var configurationVersion = _liveConfigurationVersion;
        var originalTree = _liveSortTree;
        var tree = preserve ? _liveSortTree : null;
        var handles = tree is null
            ? new Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence>()
            : _liveSortHandles;
        var initializing = tree is null;
        tree ??= new();
        var interruption = new OperationCanceledException();
        bool IsCurrent() => version == _projection.Version && liveVersion == _liveVersion
            && configurationVersion == _liveConfigurationVersion && !IsSourceDetached && ReferenceEquals(originalTree, _liveSortTree);
        int CompareEntries(CollectionViewProjection.Entry left, CollectionViewProjection.Entry right)
        {
            if (!IsCurrent())
            {
                throw interruption;
            }

            var result = Compare(left.Item, right.Item);
            return IsCurrent() ? result : throw interruption;
        }

        try
        {
            if (initializing)
            {
                foreach (var entry in accepted)
                {
                    handles.Add(entry.Identity, tree.Append(entry));
                }

                tree.Sort(CompareEntries);
            }
            else
            {
                ReconcileLiveSortMembership(tree, handles, accepted, editedItem, CompareEntries);
            }
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, interruption))
        {
            return accepted;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, interruption))
        {
            return accepted;
        }

        if (!IsCurrent())
        {
            return accepted;
        }

        _liveSortTree = tree;
        _liveSortHandles = handles;
        _liveSortHasReplacements &= !initializing;
        return SnapshotLiveSortTree(tree);
    }

    /// <summary>Reconciles a published filter or grouped transaction boundary with the retained tree.</summary>
    /// <param name="entries">The unique accepted backbone, or decorated ungrouped order.</param>
    private void AcceptLiveSortMembership(IReadOnlyList<CollectionViewProjection.Entry> entries)
    {
        if (_liveSortTree is not { } tree)
        {
            return;
        }

        var retained = new HashSet<long>();
        foreach (var entry in entries)
        {
            if (IsLiveSortable(entry))
            {
                _ = retained.Add(entry.Identity);
            }
        }

        for (var index = tree.Count - 1; index >= 0; index--)
        {
            if (!retained.Contains(tree[index].Value.Identity))
            {
                var removed = tree.RemoveAt(index);
                _ = _liveSortHandles.Remove(removed.Value.Identity);
            }
        }

        retained.Clear();
        var rank = 0;
        foreach (var entry in entries)
        {
            if (!IsLiveSortable(entry) || !retained.Add(entry.Identity))
            {
                continue;
            }

            ref var handle = ref CollectionsMarshal.GetValueRefOrAddDefault(_liveSortHandles, entry.Identity, out var exists);
            if (!exists)
            {
                handle = tree.Insert(rank, entry);
            }

            rank++;
        }
    }
}
