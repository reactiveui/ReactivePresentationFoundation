// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Admits sorted source additions without reconstructing retained grouped appearance history.</summary>
public partial class ListCollectionView
{
    /// <summary>Preserves published orphan appearances and missing private admissions through a later source addition.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="version">Its source generation.</param>
    /// <returns>Whether this native grouped source addition was handled.</returns>
    private bool TryPublishSortedSourceAdd(NotifyCollectionChangedEventArgs args, long version)
    {
        if (args.Action != NotifyCollectionChangedAction.Add || Comparer is null || Groups is null || args.NewItems?.Count != 1 || IsAddingNew)
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            PrepareSortedReplacementPublication(state, false);
            if (state.IsCurrent())
            {
                PublishSortedSourceAddition(args, state);
            }

            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Completes filter and sort callbacks before accepting a new private native slot.</summary>
    /// <param name="args">The source addition.</param>
    /// <param name="state">Its accepted list and generation guard.</param>
    private void PublishSortedSourceAddition(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state)
    {
        var included = PassesFilter(args.NewItems![0]);
        if (!state.IsCurrent() || !included)
        {
            return;
        }

        var boundary = FindSortedSourceBoundary(state, args.NewItems![0]);
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var currency = new SourceGroupReplacementCurrency(this);
        if (state.Tree is { } tree)
        {
            _liveSortHandles.Add(entry.Identity, tree.Insert(boundary, entry));
        }

        PublishGroupedSourceMoveAdmission(state, entry, boundary, true);
        CompleteGroupedReplacementCurrency(state, currency);
    }
}
