// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Streams native unshaped grouped refresh callbacks against the current mutable root.</summary>
public partial class ListCollectionView
{
    /// <summary>Gets the declared hidden-root population independently of actual leaf enumeration.</summary>
    private int StreamingGroupCount => _grouping.StreamingItemCount + LiveDecorationCount;

    /// <summary>Reads native declared counts while supporting base construction before grouping exists.</summary>
    /// <param name="count">The accepted base item count.</param>
    /// <returns>The native callback-visible count.</returns>
    private int ResolveListCount(int count)
    {
        if (_grouping?.HasStreamingHierarchy == true)
        {
            return StreamingGroupCount;
        }

        return _grouping?.IsLiveReadActive == true ? InternalCount : count;
    }

    /// <summary>Reads emptiness from the active native hierarchy's declared population.</summary>
    /// <param name="empty">The accepted base emptiness.</param>
    /// <returns>The callback-visible emptiness.</returns>
    private bool ResolveListIsEmpty(bool empty)
    {
        if (_grouping?.HasStreamingHierarchy == true)
        {
            return StreamingGroupCount == 0;
        }

        return _grouping?.IsLiveReadActive == true ? InternalCount == 0 : empty;
    }

    /// <summary>Selects the native streaming cohort while preserving independent sorted and live projection paths.</summary>
    /// <returns>Whether synchronous grouped refresh was handled.</returns>
    private bool TryRefreshStreamingGroups()
    {
        if (Comparer is not null || Filter is not null || _liveModes != LiveModes.None || GroupBySelector is not null
            || GroupDescriptions.Count != 1 || GroupDescriptions[0].GroupNames.Count != 0 || GroupDescriptions[0].CustomSort is not null
            || GroupDescriptions[0].ShouldSerializeSortDescriptions() || NewItemPlaceholderPosition != NewItemPlaceholderPosition.None)
        {
            return false;
        }

        RunSynchronousRefresh(RefreshStreamingGroups);
        return true;
    }

    /// <summary>Clears and loads groups in native callback order while nested frames use the same root.</summary>
    private void RefreshStreamingGroups()
    {
        var currency = new SourceGroupReplacementCurrency(this);
        OnCurrentChanging();
        try
        {
            _grouping.BeginStreamingRefresh(SynchronizeStreamingGroupEntries);
            if (!TryReadSourceSnapshot(out var source))
            {
                return;
            }

            _projection.Reset(source);
            _grouping.SetStreamingBackbone(_projection.SourceEntries);
            var count = _projection.SourceEntries.Count;
            for (var index = 0; index < count; index++)
            {
                _grouping.LoadStreamingEntry(_projection.SourceEntries[index], Culture, SynchronizeStreamingGroupEntries);
            }

            FinishStreamingRefresh(currency);
        }
        finally
        {
            _grouping.EndStreamingRefresh();
        }
    }

    /// <summary>Installs actual root slots while native count metadata may be temporarily different.</summary>
    private void SynchronizeStreamingGroupEntries()
    {
        _viewEntries = _grouping.GetStreamingEntries();
        AddTransactionEntries(_viewEntries);
        _viewItems = CollectionViewProjectionChange.CreateItemList(_viewEntries);
        SetProjectionSilently(_viewItems);
    }

    /// <summary>Restores current-item equality only after loading has completed, then publishes native Reset ordering.</summary>
    /// <param name="currency">The frame's original currency.</param>
    private void FinishStreamingRefresh(SourceGroupReplacementCurrency currency)
    {
        var position = FindRefreshCurrencyOccurrence(currency.Item, currency.Before, currency.After);
        SetCurrent(position >= 0 && position < _viewEntries.Count ? _viewEntries[position].Item : null, position, StreamingGroupCount);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        OnPropertyChanged(new(nameof(Count)));
        OnCurrentChanged();
        var state = new SortedSourceMoveState(this, _projection.Version);
        var final = new SourceGroupReplacementCurrency(this);
        PublishGroupedReplacementCurrencyChanges(state, currency, final);
    }

    /// <summary>Publishes a source addition immediately against the callback-visible partial grouping root.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <returns>Whether the active streaming frame handled the notification.</returns>
    private bool TryPublishStreamingSourceChange(NotifyCollectionChangedEventArgs args)
    {
        if (!_grouping.IsStreamingRefresh || args.Action != NotifyCollectionChangedAction.Add || args.NewItems?.Count != 1)
        {
            return false;
        }

        var currency = new SourceGroupReplacementCurrency(this);
        _grouping.SetStreamingBackbone(_projection.SourceEntries);
        if (!_isItemConstructorValid)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
        }

        var entry = _projection.SourceEntries[args.NewStartingIndex];
        _grouping.LoadStreamingEntry(
            entry,
            Culture,
            SynchronizeStreamingGroupEntries,
            (oldCount, index) => PublishLiveGroupChange(entry.Item, true, new() { OldCount = oldCount, Index = index }));
        var state = new SortedSourceMoveState(this, _projection.Version);
        CompleteGroupedReplacementCurrency(state, currency);
        return true;
    }
}
