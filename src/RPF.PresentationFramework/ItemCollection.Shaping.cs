// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Retains owner shaping independently of current view availability and identity.</summary>
public sealed partial class ItemCollection
{
    /// <summary>Stores the explicitly requested filter while no view exists.</summary>
    private Predicate<object>? _filter;

    /// <summary>Retains the stable owner sorting collection once requested.</summary>
    private SortDescriptionCollection? _sortDescriptions;

    /// <summary>Retains the stable owner grouping collection once requested.</summary>
    private ObservableCollection<GroupDescription>? _groupDescriptions;

    /// <summary>Distinguishes explicit owner sorting from descriptors adopted from an external view.</summary>
    private bool _isSortingSet;

    /// <summary>Distinguishes explicit owner grouping from descriptors adopted from an external view.</summary>
    private bool _isGroupingSet;

    /// <summary>Prevents descriptor mirroring from feeding back into its original publisher.</summary>
    private bool _synchronizingShaping;

    /// <summary>Copies changed descriptors using a stable source snapshot and no feedback writes for equal lists.</summary>
    /// <typeparam name="T">The descriptor type.</typeparam>
    /// <param name="source">The accepted descriptors.</param>
    /// <param name="target">The destination collection.</param>
    private static void CopyDescriptions<T>(IList<T> source, IList<T> target)
    {
        if (ReferenceEquals(source, target))
        {
            return;
        }

        var equal = source.Count == target.Count;
        for (var index = 0; equal && index < source.Count; index++)
        {
            equal = EqualityComparer<T>.Default.Equals(source[index], target[index]);
        }

        if (equal)
        {
            return;
        }

        var snapshot = new T[source.Count];
        source.CopyTo(snapshot, 0);
        target.Clear();
        foreach (var descriptor in snapshot)
        {
            target.Add(descriptor);
        }
    }

    /// <summary>Returns stable owner sorting descriptions without manufacturing a view.</summary>
    /// <returns>The retained descriptor collection.</returns>
    private SortDescriptionCollection GetSortDescriptions()
    {
        if (_sortDescriptions is null)
        {
            _sortDescriptions = [];
            if (StoredCollectionView?.SortDescriptions is { } source)
            {
                CopyDescriptions(source, _sortDescriptions);
            }

            ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OwnerSortChanged;
        }

        return _sortDescriptions;
    }

    /// <summary>Returns stable owner grouping descriptions without manufacturing a view.</summary>
    /// <returns>The retained descriptor collection.</returns>
    private ObservableCollection<GroupDescription> GetGroupDescriptions()
    {
        if (_groupDescriptions is null)
        {
            _groupDescriptions = [];
            if (_isUsingItemsSource && StoredCollectionView?.GroupDescriptions is { } source)
            {
                CopyDescriptions(source, _groupDescriptions);
            }

            _groupDescriptions.CollectionChanged += OwnerGroupChanged;
        }

        return _groupDescriptions;
    }

    /// <summary>Stores a filter even when an applied null source has no underlying view.</summary>
    /// <param name="filter">The requested filter, or null.</param>
    private void SetFilter(Predicate<object>? filter)
    {
        _filter = filter;
        var view = StoredCollectionView;
        if (view is not null)
        {
            view.Filter = filter!;
        }
        else if (!_isUsingItemsSource && Items.Count > 0)
        {
            _ = EnsureLocalView();
        }
    }

    /// <summary>Transfers explicit owner shaping or adopts the incoming view's descriptors.</summary>
    /// <param name="view">The actual incoming view, or null.</param>
    private void ApplyShaping(ICollectionView? view)
    {
        if (view is null)
        {
            return;
        }

        var previous = _synchronizingShaping;
        _synchronizingShaping = true;
        try
        {
            if (view.CanSort && _sortDescriptions is not null)
            {
                if (_isSortingSet)
                {
                    CopyDescriptions(_sortDescriptions, view.SortDescriptions);
                }
                else
                {
                    CopyDescriptions(view.SortDescriptions, _sortDescriptions);
                }
            }

            if (view.CanFilter && _filter is not null)
            {
                view.Filter = _filter;
            }

            ApplyGrouping(view);
            ApplyLiveShaping(view);
        }
        finally
        {
            _synchronizingShaping = previous;
        }
    }

    /// <summary>Transfers grouping only when an actual external view supports it.</summary>
    /// <param name="view">The incoming view.</param>
    private void ApplyGrouping(ICollectionView view)
    {
        if (!_isUsingItemsSource || !view.CanGroup || _groupDescriptions is null)
        {
            return;
        }

        if (_isGroupingSet)
        {
            CopyDescriptions(_groupDescriptions, view.GroupDescriptions);
        }
        else
        {
            CopyDescriptions(view.GroupDescriptions, _groupDescriptions);
        }
    }

    /// <summary>Applies owner sorting edits to an actual view, retaining them otherwise.</summary>
    /// <param name="sender">The stable owner descriptors.</param>
    /// <param name="args">The accepted descriptor change.</param>
    private void OwnerSortChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (_synchronizingShaping)
        {
            return;
        }

        _isSortingSet = true;
        if (StoredCollectionView is not { CanSort: true } view)
        {
            return;
        }

        using var defer = view.DeferRefresh();
        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(_sortDescriptions!, view.SortDescriptions);
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }

    /// <summary>Applies owner grouping edits only to views that support source grouping.</summary>
    /// <param name="sender">The stable owner descriptors.</param>
    /// <param name="args">The accepted descriptor change.</param>
    private void OwnerGroupChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (_synchronizingShaping)
        {
            return;
        }

        _isGroupingSet = true;
        if (!_isUsingItemsSource || StoredCollectionView is not { CanGroup: true } view)
        {
            return;
        }

        using var defer = view.DeferRefresh();
        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(_groupDescriptions!, view.GroupDescriptions);
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }

    /// <summary>Adopts an external sorting edit while preserving owner collection identity.</summary>
    /// <param name="view">The current descriptor publisher.</param>
    private void CopyViewSortDescriptions(ICollectionView view)
    {
        if (_synchronizingShaping || _sortDescriptions is null || !ReferenceEquals(view, StoredCollectionView))
        {
            return;
        }

        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(view.SortDescriptions, _sortDescriptions);
            _isSortingSet = false;
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }

    /// <summary>Adopts an external grouping edit while preserving owner collection identity.</summary>
    /// <param name="view">The current descriptor publisher.</param>
    private void CopyViewGroupDescriptions(ICollectionView view)
    {
        if (_synchronizingShaping || _groupDescriptions is null || !ReferenceEquals(view, StoredCollectionView))
        {
            return;
        }

        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(view.GroupDescriptions, _groupDescriptions);
            _isGroupingSet = false;
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }
}
