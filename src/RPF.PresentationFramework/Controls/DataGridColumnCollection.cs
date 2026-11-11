// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.Windows.Controls;

/// <summary>Stores the columns of a <see cref="DataGrid"/> and keeps their owner in sync.</summary>
internal sealed class DataGridColumnCollection : ObservableCollection<DataGridColumn>
{
    /// <summary>Stores the grid that owns the columns.</summary>
    private readonly DataGrid _owner;

    /// <summary>Initializes a new instance of the <see cref="DataGridColumnCollection"/> class.</summary>
    /// <param name="owner">The grid that owns the columns.</param>
    internal DataGridColumnCollection(DataGrid owner) => _owner = owner;

    /// <inheritdoc/>
    protected override void InsertItem(int index, DataGridColumn item)
    {
        ArgumentNullException.ThrowIfNull(item);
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
            Attach(item);
            old.Owner = null;
        }

        base.SetItem(index, item);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        this[index].Owner = null;
        base.RemoveItem(index);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        for (var i = 0; i < Count; i++)
        {
            this[i].Owner = null;
        }

        base.ClearItems();
    }

    /// <inheritdoc/>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);
        for (var i = 0; i < Count; i++)
        {
            if (this[i].DisplayIndex < 0)
            {
                this[i].DisplayIndex = i;
            }
        }

        _owner.ColumnsChanged(e);
    }

    /// <summary>Claims a column for the grid.</summary>
    /// <param name="column">The column to attach.</param>
    private void Attach(DataGridColumn column)
    {
        if (column.Owner is not null && !ReferenceEquals(column.Owner, _owner))
        {
            throw new InvalidOperationException("The column already belongs to another DataGrid.");
        }

        column.Owner = _owner;
    }
}
