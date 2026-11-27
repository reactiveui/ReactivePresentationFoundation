// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridColumnCollection.cs.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.Windows.Controls;

/// <summary>Stores the columns of a <see cref="DataGrid"/>, keeps their owner in sync and keeps their display indices a permutation of the positions.</summary>
internal sealed class DataGridColumnCollection : ObservableCollection<DataGridColumn>
{
    /// <summary>Stores the grid that owns the columns.</summary>
    private readonly DataGrid _owner;

    /// <summary>Stores whether the display indices of several columns are being changed, which must not move the others again.</summary>
    private bool _isUpdatingDisplayIndex;

    /// <summary>Initializes a new instance of the <see cref="DataGridColumnCollection"/> class.</summary>
    /// <param name="owner">The grid that owns the columns.</param>
    internal DataGridColumnCollection(DataGrid owner) => _owner = owner;

    /// <summary>Checks that a display index is valid for a column of this collection.</summary>
    /// <param name="column">The column.</param>
    /// <param name="displayIndex">The display index.</param>
    /// <param name="isAdding">True when the column is about to be added, so that its index may be one more than the last position.</param>
    /// <exception cref="ArgumentOutOfRangeException">The display index is less than zero or too high.</exception>
    internal void ValidateDisplayIndex(DataGridColumn column, int displayIndex, bool isAdding)
    {
        if (displayIndex == -1 || (displayIndex >= 0 && (isAdding ? displayIndex <= Count : displayIndex < Count)))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(displayIndex), displayIndex, $"The display index of the column '{column.Header}' must be at least 0 and less than the number of columns.");
    }

    /// <summary>Moves the columns between the old and the new display index of a column, as WPF does when a column is given another display index.</summary>
    /// <param name="column">The column whose display index changed.</param>
    /// <param name="oldIndex">The previous display index.</param>
    /// <param name="newIndex">The new display index.</param>
    internal void OnColumnDisplayIndexChanged(DataGridColumn column, int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || newIndex < 0 || oldIndex == newIndex)
        {
            return;
        }

        _owner.NotifyColumnDisplayIndexChanged(column);
        if (_isUpdatingDisplayIndex)
        {
            return;
        }

        _isUpdatingDisplayIndex = true;
        try
        {
            ShiftColumns(column, oldIndex, newIndex);
        }
        finally
        {
            _isUpdatingDisplayIndex = false;
        }

        _owner.RefreshColumns();
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, DataGridColumn item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateDisplayIndex(item, item.DisplayIndex, true);
        Attach(item);
        base.InsertItem(index, item);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, DataGridColumn item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var old = this[index];
        if (!ReferenceEquals(old, item))
        {
            ValidateDisplayIndex(item, item.DisplayIndex, false);
            Attach(item);
            if (item.DisplayIndex < 0)
            {
                item.DisplayIndex = old.DisplayIndex;
            }

            old.Owner = null;
            ClearDisplayIndex(old);
        }

        base.SetItem(index, item);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        var removed = this[index];
        removed.Owner = null;
        ClearDisplayIndex(removed);
        base.RemoveItem(index);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        for (var i = 0; i < Count; i++)
        {
            this[i].Owner = null;
            ClearDisplayIndex(this[i]);
        }

        base.ClearItems();
    }

    /// <inheritdoc/>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);
        if (e.Action != NotifyCollectionChangedAction.Move)
        {
            NormalizeDisplayIndices(e.NewItems);
        }

        _owner.ColumnsChanged(e);
    }

    /// <summary>Gives a column that left the collection the default display index again.</summary>
    /// <param name="column">The column.</param>
    private static void ClearDisplayIndex(DataGridColumn column)
    {
        column.ClearValue(DataGridColumn.DisplayIndexProperty);
    }

    /// <summary>Compares two columns by their key, then new before old, then position.</summary>
    /// <param name="x">The position of the first column.</param>
    /// <param name="y">The position of the second column.</param>
    /// <param name="keys">The display index key of each column.</param>
    /// <param name="fresh">Whether each column was just added.</param>
    /// <returns>A negative number when the first column comes first.</returns>
    private static int Compare(int x, int y, int[] keys, bool[] fresh)
    {
        if (keys[x] != keys[y])
        {
            return keys[x].CompareTo(keys[y]);
        }

        if (fresh[x] == fresh[y])
        {
            return x.CompareTo(y);
        }

        return fresh[x] ? -1 : 1;
    }

    /// <summary>Determines whether a list contains an item by reference.</summary>
    /// <param name="list">The list.</param>
    /// <param name="item">The item.</param>
    /// <returns>True when the list contains the item.</returns>
    private static bool ContainsReference(IList list, object item)
    {
        foreach (var candidate in list)
        {
            if (ReferenceEquals(candidate, item))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gives the columns between two display indices their new display index after one column moved from one to the other.</summary>
    /// <param name="moved">The column that moved.</param>
    /// <param name="oldIndex">The previous display index of the moved column.</param>
    /// <param name="newIndex">The new display index of the moved column.</param>
    private void ShiftColumns(DataGridColumn moved, int oldIndex, int newIndex)
    {
        var low = Math.Min(oldIndex, newIndex);
        var high = Math.Max(oldIndex, newIndex);
        var delta = newIndex < oldIndex ? 1 : -1;
        var affected = new List<DataGridColumn>();
        foreach (var other in this)
        {
            if (!ReferenceEquals(other, moved) && other.DisplayIndex >= low && other.DisplayIndex <= high)
            {
                affected.Add(other);
            }
        }

        affected.Sort(static (x, y) => x.DisplayIndex.CompareTo(y.DisplayIndex));
        foreach (var other in affected)
        {
            other.DisplayIndex += delta;
        }
    }

    /// <summary>Gives every column the display index of its place: a column without one takes its position, and a new column goes in front of an old one with the same index.</summary>
    /// <param name="newItems">The columns that were added, or null.</param>
    private void NormalizeDisplayIndices(IList? newItems)
    {
        var count = Count;
        var keys = new int[count];
        var fresh = new bool[count];
        var order = new int[count];
        for (var i = 0; i < count; i++)
        {
            keys[i] = this[i].DisplayIndex >= 0 ? this[i].DisplayIndex : i;
            fresh[i] = newItems is not null && ContainsReference(newItems, this[i]);
            order[i] = i;
        }

        for (var i = 1; i < count; i++)
        {
            var value = order[i];
            var j = i - 1;
            while (j >= 0 && Compare(order[j], value, keys, fresh) > 0)
            {
                order[j + 1] = order[j];
                j--;
            }

            order[j + 1] = value;
        }

        var previous = _isUpdatingDisplayIndex;
        _isUpdatingDisplayIndex = true;
        try
        {
            for (var position = 0; position < count; position++)
            {
                var column = this[order[position]];
                if (column.DisplayIndex != position)
                {
                    column.DisplayIndex = position;
                }
            }
        }
        finally
        {
            _isUpdatingDisplayIndex = previous;
        }
    }

    /// <summary>Makes a grid the owner of a column.</summary>
    /// <param name="column">The column.</param>
    private void Attach(DataGridColumn column)
    {
        if (column.Owner is not null && !ReferenceEquals(column.Owner, _owner))
        {
            throw new InvalidOperationException("The column already belongs to another DataGrid.");
        }

        column.Owner = _owner;
    }
}
