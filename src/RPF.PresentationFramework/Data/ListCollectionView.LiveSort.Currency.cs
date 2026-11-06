// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Preserves native item-currency requests after silent live-list rebuilds.</summary>
public partial class ListCollectionView
{
    /// <summary>Gets whether numeric currency lies within the current decorated view.</summary>
    private bool IsListCurrencyInView => CurrentPosition >= 0 && CurrentPosition < Count;

    /// <inheritdoc/>
    public override bool MoveCurrentTo(object? item)
    {
        VerifyAccess();
        _ = Count;
        if (ItemsEqual(CurrentItem, item) || ItemsEqual(NewItemPlaceholder, item))
        {
            var isCurrentInView = CurrentPosition >= 0 && CurrentPosition < Count;
            if (item is not null || isCurrentInView)
            {
                return isCurrentInView;
            }
        }

        var isNewItem = IsAddingNew && ItemsEqual(item, CurrentAddItem);
        var index = isNewItem || PassesFilter(item) ? IndexOf(item) : -1;
        return MoveCurrentToPosition(index);
    }

    /// <inheritdoc/>
    public override bool MoveCurrentToPosition(int position)
    {
        VerifyAccess();
        var count = Count;
        ArgumentOutOfRangeException.ThrowIfLessThan(position, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, count);
        if (position == CurrentPosition && IsCurrentInSync)
        {
            return IsListCurrencyInView;
        }

        var proposed = position >= 0 && position < count ? GetItemAt(position) : null;
        if (ReferenceEquals(proposed, NewItemPlaceholder) || !OKToChangeCurrent())
        {
            return IsListCurrencyInView;
        }

        CompleteListCurrencyMove(proposed, position);
        return IsListCurrencyInView;
    }

    /// <summary>Publishes native CurrentChanged before currency property notifications.</summary>
    /// <param name="item">The accepted current item.</param>
    /// <param name="position">The accepted numeric current position.</param>
    private void CompleteListCurrencyMove(object? item, int position)
    {
        var oldBefore = IsCurrentBeforeFirst;
        var oldAfter = IsCurrentAfterLast;
        SetCurrent(item, position, Count);
        OnCurrentChanged();
        if (oldAfter != IsCurrentAfterLast)
        {
            OnPropertyChanged(new(nameof(IsCurrentAfterLast)));
        }

        if (oldBefore != IsCurrentBeforeFirst)
        {
            OnPropertyChanged(new(nameof(IsCurrentBeforeFirst)));
        }

        OnPropertyChanged(new(nameof(CurrentPosition)));
        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Captures currency before the noncancelable refresh event invalidates its numeric position.</summary>
    /// <returns>The delayed native currency search.</returns>
    private Func<int> CreateRefreshCurrencyResolver()
    {
        var item = CurrentItem;
        var before = IsCurrentBeforeFirst;
        var after = IsCurrentAfterLast;
        return () => FindRefreshCurrencyOccurrence(item, before, after);
    }

    /// <summary>Restores Refresh currency to the first equal current item in the newly built local list.</summary>
    /// <param name="item">The current item before refresh.</param>
    /// <param name="before">Whether currency was before the old list.</param>
    /// <param name="after">Whether currency was after the old list.</param>
    /// <returns>The first matching item rank, the retained sentinel, or the first ordinary item.</returns>
    private int FindRefreshCurrencyOccurrence(object? item, bool before, bool after) =>
        FindRefreshCurrencyOccurrence(item, before, after, out _);

    /// <summary>Finds refresh currency and records whether the original item matched.</summary>
    /// <param name="item">The prior current item.</param>
    /// <param name="before">Whether currency was before the old list.</param>
    /// <param name="after">Whether currency was after the old list.</param>
    /// <param name="matched">Whether an equal occurrence was found.</param>
    /// <returns>The resolved position.</returns>
    private int FindRefreshCurrencyOccurrence(object? item, bool before, bool after, out bool matched)
    {
        matched = false;
        if (before)
        {
            return -1;
        }

        if (after)
        {
            return _viewEntries.Count;
        }

        for (var index = 0; index < _viewEntries.Count; index++)
        {
            var equal = ItemsEqual(_viewEntries[index].Item, item);
            if (equal)
            {
                matched = true;
                return index;
            }
        }

        var first = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
        return first < _viewEntries.Count && !ReferenceEquals(_viewEntries[first].Item, NewItemPlaceholder) ? first : -1;
    }

    /// <summary>Retains a stale current item while applying the native numeric move adjustment.</summary>
    /// <param name="oldEntries">The accepted decorated order before the move.</param>
    /// <param name="newEntries">The accepted decorated order after the move.</param>
    /// <param name="change">The complete move notification.</param>
    /// <param name="version">The accepted source generation.</param>
    private void PublishSortedMoveEntries(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        NotifyCollectionChangedEventArgs change,
        long version)
    {
        var oldPosition = CurrentPosition;
        var oldItem = CurrentItem;
        var newPosition = FindSortedMoveCurrencyPosition(change.OldStartingIndex, change.NewStartingIndex);
        var newItem = oldPosition == change.OldStartingIndex ? newEntries[newPosition].Item : oldItem;
        SetCurrent(newItem, newPosition, newEntries.Count);
        PublishEntries(oldEntries, newEntries, change, preserveCurrency: true);
        if (version != _projection.Version || !ReferenceEquals(CurrentItem, newItem) || CurrentPosition != newPosition)
        {
            return;
        }

        if (oldPosition != newPosition)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (version != _projection.Version || ReferenceEquals(oldItem, CurrentItem))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Adjusts the numeric current position without resolving a possibly stale item.</summary>
    /// <param name="oldIndex">The moved occurrence's original rank.</param>
    /// <param name="newIndex">Its final rank after removal.</param>
    /// <returns>The native adjusted current position.</returns>
    private int FindSortedMoveCurrencyPosition(int oldIndex, int newIndex)
    {
        var position = CurrentPosition;
        if (position == oldIndex)
        {
            return newIndex;
        }

        if (oldIndex < position && position <= newIndex)
        {
            return position - 1;
        }

        return newIndex <= position && position < oldIndex ? position + 1 : position;
    }
}
